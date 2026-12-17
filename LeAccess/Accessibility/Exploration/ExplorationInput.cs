using System;
using BepInEx.Configuration;
using LeAccess.Accessibility.Controls;
using Rewired;
using UnityEngine;
using static LeAccess.Accessibility.Navigation.NavigationObjectLifetime;

namespace LeAccess.Accessibility.Exploration;

// One command per frame from the mod button (Create, or L3 on other pads) plus a bound pad input, or from the keyboard.
// The bindings are the live ModBindings set. While the modifier is held in gameplay the game bindings of every button
// and both triggers are switched off, so a face button does not also cast or interact; each is restored once its
// button is up.
internal static class ExplorationInput
{
    private readonly struct Suppressed
    {
        internal readonly ActionElementMap Element;
        internal readonly Joystick Joystick;
        internal readonly int ButtonId;
        internal readonly bool IsAxis;
        internal Suppressed(ActionElementMap element, Joystick joystick, int buttonId, bool isAxis)
        { Element = element; Joystick = joystick; ButtonId = buttonId; IsAxis = isAxis; }
    }

    private struct Reading
    {
        internal bool Modifier, LeftStickPad;
        internal PadFrame Frame;
        internal string Signature;
    }

    // A trigger still pulled this far keeps its binding off after the mod button is up.
    private const float TriggerHeld = 0.2f;

    private static ConfigEntry<bool> _scanner;
    private static ConfigEntry<bool> _modifierMenu;
    private static ConfigEntry<bool> _leftStickOnOtherPads;
    private static readonly BindingSuppression<Suppressed> Ledger = new();
    private static bool _previousModifier, _active, _minionLogged;
    private static string _suppressionSignature;
    // Each pad's own element behind the template's L2 and R2 (-1 when unknown), by joystick id; logged when it changes.
    private static readonly System.Collections.Generic.Dictionary<(int, PadInput), int> TriggerElements = new();
    private static string _controllerFailure, _suppressionFailure, _keyboardFailure;

    internal static ModCommand Command { get; private set; }
    // The command whose bound trigger fired on a pad that cannot hold that trigger's game binding back.
    internal static ModCommand Unguarded { get; private set; }
    internal static bool MenuHeld { get; private set; }
    internal static bool MenuOpenedThisFrame { get; private set; }

    internal static void Initialize(ConfigFile config)
    {
        _scanner = config.Bind("Exploration", "ControllerScanner", true,
            "Read the controller right stick as scanner commands while the mod button is held during gameplay (by default up/down change category, left/right change entry). Without the mod button the right stick stays with the game (minion commands).");
        _modifierMenu = config.Bind("Exploration", "ModifierMenu", true,
            "Hold the controller Create/Share button (L3 on other pads, see LeftStickOnOtherPads) to use the controller commands: the scanner, the beacon, route tracing and the status readouts. Each command's button is set in [Controller bindings], or in the mod menu under Controls. The game button bindings are paused while the mod button is held.");
        _leftStickOnOtherPads = config.Bind("Exploration", "LeftStickOnOtherPads", true,
            "On pads other than DualSense/DualShock 4, whose Back/View button opens the game's controller menu, L3 is the mod button instead of Create. The game's L3 overlay map is switched off on those pads during gameplay only; menus keep L3 (item comparison, forge).");
        ModBindings.UseModifierOption(_leftStickOnOtherPads);
        _previousModifier = _active = false;
        _controllerFailure = _suppressionFailure = _keyboardFailure = null;
        TriggerElements.Clear();
    }

    internal static void Update(bool gameplay)
    {
        Command = ModCommand.None;
        Unguarded = ModCommand.None;
        MenuHeld = false;
        MenuOpenedThisFrame = false;
        if (_scanner is null) return;
        try
        {
            var reading = ReadControllers(_scanner.Value, _modifierMenu.Value, _leftStickOnOtherPads.Value);
            bool wentDown = reading.Modifier && !_previousModifier;
            _previousModifier = reading.Modifier;
            if (!gameplay)
            {
                RestoreAll("left gameplay");
                LeftStickModifier.Release();
                _active = false;
                return;
            }
            if (reading.LeftStickPad) LeftStickModifier.Hold(CurrentPlayer(), reading.Signature);
            else LeftStickModifier.Release();
            if (!reading.Modifier) { _active = false; _minionLogged = false; }
            else if (wentDown)
            {
                _active = true;
                MenuOpenedThisFrame = true;
                Suppress(reading.Signature);
            }
            if (_active && reading.Signature != _suppressionSignature)
            {
                // The joystick set changed under us: give everything back; the next press starts afresh.
                RestoreAll("controllers changed");
                _active = false;
            }
            if (!_active && Ledger.Count > 0) ReleaseWhenButtonsUp();
            MenuHeld = _active;
            if (_active) BlockMinionCommand();

            var command = KeyboardCommand();
            if (command == ModCommand.None && ModBindings.Set is { } bindings)
            {
                var resolution = bindings.Current.ResolvePad(reading.Frame, _active);
                command = resolution.Command;
                Unguarded = resolution.Unguarded;
            }
            Command = command;
        }
        catch (Exception ex)
        {
            Command = ModCommand.None;
            Unguarded = ModCommand.None;
            MenuHeld = false;
            MenuOpenedThisFrame = false;
            _active = false;
            ReportFailure("Exploration input", ex, ref _controllerFailure);
            RestoreAll("input error");
            LeftStickModifier.Release();
        }
    }

    internal static void Cleanup()
    {
        Command = ModCommand.None;
        Unguarded = ModCommand.None;
        MenuHeld = false;
        MenuOpenedThisFrame = false;
        _active = false;
        RestoreAll("cleanup");
        LeftStickModifier.Release();
        TriggerElements.Clear();
    }

    private static Reading ReadControllers(bool stick, bool modifier, bool leftStickOnOtherPads)
    {
        var reading = new Reading { Signature = "" };
        if (!stick && !modifier) return reading;
        var player = CurrentPlayer();
        var joysticks = player?.controllers?.Joysticks;
        if (joysticks is null || joysticks.WasCollected) return reading;
        var collection = joysticks.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
        if (collection is null || collection.WasCollected) return reading;
        for (int index = 0; index < collection.Count; index++)
        {
            var joystick = joysticks[index];
            if (joystick is null || joystick.WasCollected) continue;
            reading.Signature += $"{joystick.id};";
            var template = joystick.GetTemplate<IGamepadTemplate>();
            if (template is null || template.WasCollected) continue;
            if (modifier)
            {
                var own = PadTemplateReader.Modifier(joystick, leftStickOnOtherPads);
                if (own == PadInput.LeftStickPress) reading.LeftStickPad = true;
                if (PadTemplateReader.Down(template, own)) reading.Modifier = true;
                var frame = new PadFrame();
                PadTemplateReader.Pressed(template, ref frame, stick);
                // The pad's own mod button never counts as a command press.
                frame.Clear(own);
                foreach (var trigger in Triggers)
                    if (frame.Has(trigger) && TriggerElement(joystick, trigger, refresh: false) < 0) frame.Demote(trigger);
                reading.Frame.Merge(frame);
            }
        }
        return reading;
    }

    private static readonly PadInput[] Triggers = { PadInput.LeftTrigger, PadInput.RightTrigger };

    private static Player CurrentPlayer()
    {
        var manager = EpochInputManager.instance;
        var player = IsAlive(manager) ? manager.rewiredPlayer : null;
        return player is null || player.WasCollected ? null : player;
    }

    private static void Suppress(string signature)
    {
        try
        {
            var player = CurrentPlayer();
            var joysticks = player?.controllers?.Joysticks;
            var collection = joysticks?.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
            if (collection is null) return;
            _suppressionSignature = signature;
            int before = Ledger.Count;
            for (int index = 0; index < collection.Count; index++)
            {
                var joystick = joysticks[index];
                if (joystick is null || joystick.WasCollected) continue;
                int leftTrigger = TriggerElement(joystick, PadInput.LeftTrigger, refresh: true);
                int rightTrigger = TriggerElement(joystick, PadInput.RightTrigger, refresh: true);
                var maps = player.controllers.maps.GetMaps(ControllerType.Joystick, joystick.id);
                int mapCount = maps.TryCast<Il2CppSystem.Collections.Generic.ICollection<ControllerMap>>()?.Count ?? 0;
                for (int m = 0; m < mapCount; m++)
                {
                    var map = maps[m];
                    if (map is null || map.WasCollected) continue;
                    var elements = map.AllMaps;
                    int elementCount = elements.TryCast<Il2CppSystem.Collections.Generic.ICollection<ActionElementMap>>()?.Count ?? 0;
                    for (int e = 0; e < elementCount; e++)
                    {
                        var element = elements[e];
                        if (element is null || element.WasCollected || !element.enabled) continue;
                        // The triggers are axes in the pad's own map; their abilities must not fire under the chord.
                        bool axis = element.elementType == ControllerElementType.Axis &&
                            (element.elementIdentifierId == leftTrigger || element.elementIdentifierId == rightTrigger);
                        if (element.elementType != ControllerElementType.Button && !axis) continue;
                        element.enabled = false;
                        Ledger.Record(new Suppressed(element, joystick, element.elementIdentifierId, axis));
                    }
                }
            }
            Plugin.Log.LogInfo($"[Exploration input] game button bindings paused: {Ledger.Count - before}");
        }
        catch (Exception ex)
        {
            ReportFailure("Exploration suppression", ex, ref _suppressionFailure);
            RestoreAll("suppression error");
            _active = false;
        }
    }

    // The pad's own element behind a trigger: looked up afresh when the mod button goes down (refresh), else the last
    // lookup for the pad. Logged per pad when it changes; a pad with none gets a warning, as that trigger cannot be held
    // back there.
    private static int TriggerElement(Joystick joystick, PadInput trigger, bool refresh)
    {
        var key = (joystick.id, trigger);
        if (!refresh && TriggerElements.TryGetValue(key, out int known)) return known;
        int element = LookUpTrigger(joystick, trigger, out string reason);
        if (TriggerElements.TryGetValue(key, out int previous) && previous == element) return element;
        TriggerElements[key] = element;
        if (element >= 0)
            Plugin.Log.LogInfo($"[Exploration input] {trigger} element pad={joystick.id} element={element}");
        else
            Plugin.Log.LogWarning($"[Exploration input] {trigger} unavailable on pad={joystick.id}: {reason}; its ability cannot be held back, so a command bound to it does nothing under the mod button there");
        return element;
    }

    private static int LookUpTrigger(Joystick joystick, PadInput trigger, out string reason)
    {
        reason = null;
        try { return PadTemplateReader.TriggerElement(joystick.GetTemplate<IGamepadTemplate>(), trigger, out reason); }
        catch (Exception ex)
        {
            ReportFailure("Exploration trigger lookup", ex, ref _suppressionFailure);
            reason = $"lookup failed: {ex.GetType().Name}";
            return -1;
        }
    }

    // The game fires a minion command when the right stick leaves rest; keeping its flag down gives the stick to the scanner.
    private static void BlockMinionCommand()
    {
        var manager = EpochInputManager.instance;
        if (!IsAlive(manager)) return;
        if (manager.canControllerMinionCommand && !_minionLogged)
            Plugin.Log.LogInfo("[Exploration input] game minion command held back while Create is down");
        _minionLogged = manager.canControllerMinionCommand || _minionLogged;
        manager.canControllerMinionCommand = false;
    }

    private static void ReleaseWhenButtonsUp()
    {
        Ledger.ReleaseWhenUp(item => !item.Joystick.WasCollected && (item.IsAxis
                ? Math.Abs(item.Joystick.GetAxisById(item.ButtonId)) > TriggerHeld
                : item.Joystick.GetButtonById(item.ButtonId)),
            item => item.Element.enabled = true);
        if (Ledger.Count == 0) Plugin.Log.LogInfo("[Exploration input] game button bindings restored");
    }

    private static void RestoreAll(string reason)
    {
        if (Ledger.Count == 0) return;
        int count = Ledger.RestoreAll(item => item.Element.enabled = true);
        Plugin.Log.LogInfo($"[Exploration input] game button bindings restored ({reason}): {count}");
    }

    private static ModCommand KeyboardCommand()
    {
        try { return ModBindings.KeyboardCommand(); }
        catch (Exception ex) { ReportFailure("Exploration keyboard", ex, ref _keyboardFailure); }
        return ModCommand.None;
    }

    private static void ReportFailure(string source, Exception exception, ref string previous)
    {
        string failure = $"{exception.GetType().Name}: {exception.Message}";
        if (previous == failure) return;
        previous = failure;
        Plugin.Log.LogWarning($"{source} unavailable: {failure}");
    }
}
