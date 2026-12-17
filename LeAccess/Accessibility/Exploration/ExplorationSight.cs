namespace LeAccess.Accessibility.Exploration;

// What a sighted player sees on screen is listed without first walking close to it.
internal static class ExplorationSight
{
    // Landmarks (shrines, portals, exits, the stash), loot and breakable props; NPCs, chests and objects keep the seen-range rule.
    internal static bool ListsOnScreen(ExplorationCategory category) => category is ExplorationCategory.Shrine or
        ExplorationCategory.Portal or ExplorationCategory.Exit or ExplorationCategory.Stash or ExplorationCategory.Item or
        ExplorationCategory.Breakable;

    // A place flagged by its role (the Nemesis, event objects) is listed on screen whatever its category.
    internal static bool ListsOnScreen(ExplorationCategory category, bool flagged) => flagged || ListsOnScreen(category);

    // Loot within its world sound's range is listed too, walls or not: what can be heard can be found.
    internal static bool InSoundRange(float distance, float soundRange) =>
        soundRange > 0 && float.IsFinite(distance) && distance <= soundRange;
}
