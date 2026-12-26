using System;
using System.Collections.Generic;
using DMM;
using LE.Data;
using LE.UI.Minimap;
using LeAccess.Accessibility.MapSections;
using LeAccess.Accessibility.Utils;
using LeAccess.I18n;
using UnityEngine;
using UnityEngine.SceneManagement;
using static LeAccess.Accessibility.Navigation.NavigationObjectLifetime;

namespace LeAccess.Accessibility.Navigation.Guidance;

internal static class GuidanceTargetReader
{
    private static readonly List<SetMapIconColourFromObjectiveCondition> SceneMarkers = new();
    private static long? _markerSession;
    internal static string LastFailure { get; private set; }

    // The exploration scanner passes requireMinimapVisible=false: a hidden minimap must not hide markers the game shows.
    internal static bool TryRead(MapSectionWorldSnapshot world, List<GuidanceTarget> targets, bool includeExits = false,
        bool requireMinimapVisible = true)
    {
        targets.Clear();
        LastFailure = null;
        try
        {
            EncounterGuidanceTargets.Collect(world, targets);
            if (targets.Count > 0) return true;
            var manager = MinimapIconManager.Instance;
            if (requireMinimapVisible && (!IsAlive(manager) || !manager.isActiveAndEnabled ||
                !IsAlive(manager.minimap) || !manager.minimap.isActiveAndEnabled)) return false;
            var icons = IsAlive(manager) ? manager.icons : null;
            bool hasIcons = icons is not null && !icons.WasCollected;
            if (requireMinimapVisible && !hasIcons) return false;
            var seen = new HashSet<int>();
            for (int i = 0; hasIcons && i < icons.Count; i++)
            {
                try
                {
                    var entry = icons[i];
                    if (entry is null || entry.WasCollected) continue;
                    var icon = entry.icon;
                    if (!Available(icon, world) || !Finite(icon.transform.position) ||
                        requireMinimapVisible && !GuidanceMarkerVisibility.IsVisible(entry.ui, manager)) continue;
                    if (TryQuest(icon, world, out var questTarget))
                    {
                        if (seen.Add(questTarget.Id)) targets.Add(questTarget);
                    }
                    else if (TryExit(icon, world, out var exitTarget) && seen.Add(exitTarget.Id))
                        targets.Add(exitTarget);
                }
                catch (Exception ex) { LastFailure ??= ex.GetType().Name + ": " + ex.Message; }
            }
            if (!requireMinimapVisible && world.IsFixedLayout)
            {
                try { AddSceneMarkers(world, targets, seen); }
                catch (Exception ex) { LastFailure ??= ex.GetType().Name + ": " + ex.Message; }
            }
            if (!includeExits && targets.Exists(target => target.Kind != GuidanceTargetKind.Exit))
                targets.RemoveAll(target => target.Kind == GuidanceTargetKind.Exit);
            return targets.Count > 0 || hasIcons && LastFailure is null;
        }
        catch (Exception ex)
        {
            LastFailure = ex.GetType().Name + ": " + ex.Message;
            targets.RemoveAll(target => target.Kind != GuidanceTargetKind.EncounterReturn);
            return targets.Count > 0;
        }
    }

    // A10's Council Chambers marker lives under an initially inactive transition. Cache only the
    // authored owners, then recheck their local quest state on every scanner refresh.
    private static void AddSceneMarkers(MapSectionWorldSnapshot world, List<GuidanceTarget> targets, HashSet<int> seen)
    {
        if (_markerSession != world.Session)
        {
            SceneMarkers.Clear();
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || (int)scene.handle != world.SceneHandle) return;
            var roots = scene.GetRootGameObjects();
            if (roots is null || roots.WasCollected || roots.Length == 0) return;
            foreach (var root in roots)
            {
                if (!IsAlive(root)) continue;
                foreach (var owner in root.GetComponentsInChildren<SetMapIconColourFromObjectiveCondition>(true))
                    if (IsAlive(owner)) SceneMarkers.Add(owner);
            }
            _markerSession = world.Session;
        }
        foreach (var owner in SceneMarkers)
        {
            try
            {
                if (!IsAlive(owner) || !Owned(owner, world) || seen.Contains(owner.GetInstanceID())) continue;
                var icon = owner.icon;
                if (!IsAlive(icon) || !Owned(icon, world) || !icon.transform.IsChildOf(owner.transform) ||
                    !Finite(icon.transform.position)) continue;
                if (TryQuest(owner, icon, world, out var target) && seen.Add(target.Id)) targets.Add(target);
            }
            catch (Exception ex) { LastFailure ??= ex.GetType().Name + ": " + ex.Message; }
        }
    }

    private static bool TryQuest(DMMapIcon icon, MapSectionWorldSnapshot world, out GuidanceTarget target)
    {
        target = default;
        var owners = icon.GetComponentsInParent<SetMapIconColourFromObjectiveCondition>(true);
        foreach (var owner in owners)
        {
            if (!IsAlive(owner) || !Owned(owner, world) || !SameIcon(owner.icon, icon) && !SameIcon(owner.arrowIcon, icon))
                continue;
            if (TryQuest(owner, icon, world, out target)) return true;
        }
        return false;
    }

    private static bool TryQuest(SetMapIconColourFromObjectiveCondition owner, DMMapIcon icon,
        MapSectionWorldSnapshot world, out GuidanceTarget target)
    {
        target = default;
        var condition = owner.objectiveCondition;
        if (!IsAlive(condition) || !Owned(condition, world)) return false;
        var objective = condition.objective;
        if (!IsAlive(objective)) return false;
        var quest = objective.quest;
        var step = objective.questStep;
        if (!IsAlive(quest) || !quest.playerVisible || !IsAlive(step) || !IsAlive(step.quest) ||
            step.quest.Pointer != quest.Pointer) return false;
        var list = quest.getLocalStatefulQuestList();
        if (list is null || list.WasCollected || !list.UIIsQuestTracked(quest) ||
            list.getObjectiveState(objective) != QuestState.Active) return false;
        var state = list.getStatefulQuest(quest);
        if (state is null || state.WasCollected || !IsAlive(state.quest) || state.quest.Pointer != quest.Pointer ||
            state.getState() != QuestState.Active || state.trackStatus == SavedQuest.TrackStatus.FORCE_UNTRACKED)
            return false;
        var localization = global::Localization.Quests;
        string title = quest.displayName, text = objective.activeText;
        if (localization is not null && !localization.WasCollected)
        {
            title = localization.GetQuestName(quest.id, title);
            text = localization.GetObjectiveActive(quest.id, step.id, objective.id, text);
        }
        title = TextUtils.CleanText(title);
        text = TextUtils.CleanText(text);
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(text)) return false;
        // The native circle and direction arrow share one owner. Its center is a marker, not a completion trigger.
        target = new GuidanceTarget(owner.GetInstanceID(), ModText.Format("guidance.quest_marker", title, text),
            icon.transform.position, 0, GuidanceTargetKind.Quest)
        {
            Priority = state.trackStatus == SavedQuest.TrackStatus.FORCE_TRACKED ? 0 : quest.mainLineQuest ? 1 : 2
        };
        return true;
    }

    private static bool TryExit(DMMapIcon icon, MapSectionWorldSnapshot world, out GuidanceTarget target)
    {
        target = default;
        var mapOwner = icon.GetComponentInParent<DMMapWorldIcon>(true);
        if (!Available(mapOwner, world) || !SameIcon(mapOwner.MmIcon, icon) || mapOwner.awaitingDestruction) return false;
        var listener = mapOwner.GetComponentInParent<WorldObjectClickListener>(true);
        if (!Available(listener, world)) return false;
        var tag = listener.hoverTagOnMouseOver;
        if (!IsAlive(tag)) tag = listener.GetComponent<HoverTagOnMouseOver>();
        if (!IsAlive(tag) || !Owned(tag, world) || tag.gameObject.Pointer != listener.gameObject.Pointer) return false;
        TransitionOrGateInteraction interaction;
        if (tag.hoverTargetType == HoverTagOnMouseOver.HoverTargetType.ZONE_TRANSITION)
            interaction = tag.sceneInteraction;
        else if (tag.hoverTargetType == HoverTagOnMouseOver.HoverTargetType.DUNGEON_TRANSITION)
            interaction = tag.dungeonTransitionInteraction;
        else return false;
        if (!IsAlive(interaction) || !Owned(interaction, world) || string.IsNullOrWhiteSpace(interaction.sceneName) ||
            !SceneList.TryGetNonDefaultSceneDetails(interaction.sceneName, out var details) ||
            details is null || details.WasCollected) return false;
        string name = TextUtils.CleanText(details.LocalizedName);
        float range = listener.interactionRange;
        Vector3 position = listener.transform.position;
        if (string.IsNullOrWhiteSpace(name) || !float.IsFinite(range) || range <= 0 || !Finite(position) ||
            !listener.CanInteract()) return false;
        target = new GuidanceTarget(listener.GetInstanceID(), ModText.Format("guidance.exit_to", name), position, range, GuidanceTargetKind.Exit)
        { Priority = 3 };
        return true;
    }

    private static bool SameIcon(BaseDMMapIcon owned, DMMapIcon actual) => IsAlive(owned) && owned.Pointer == actual.Pointer;
    private static bool Available(Behaviour component, MapSectionWorldSnapshot world) =>
        IsAlive(component) && component.isActiveAndEnabled && Owned(component, world);
    private static bool Owned(Component component, MapSectionWorldSnapshot world) =>
        IsAlive(component.gameObject) && (int)component.gameObject.scene.handle == world.SceneHandle;
    private static bool Finite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
}
