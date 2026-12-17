namespace LeAccess.Accessibility.Exploration;

// Which breakable props the scanner lists and what it calls them.
internal static class BreakableSelection
{
    internal const string Prefix = "breakable:";

    // The prop guidance is locked on, from its scanner key; null when the lock is on something else.
    internal static int? LockedId(string key) =>
        key != null && key.StartsWith(Prefix, System.StringComparison.Ordinal) &&
        int.TryParse(key.Substring(Prefix.Length), System.Globalization.NumberStyles.AllowLeadingSign,
            System.Globalization.CultureInfo.InvariantCulture, out int id) ? id : null;

    // A broken or unloaded prop drops out; a standing one is listed when seen, or while guidance is locked on it.
    internal static bool Listed(bool standing, bool seen, bool locked = false) => standing && (seen || locked);

    // The game's own name when it has one, else the generic label.
    internal static string Name(string gameName, string generic) =>
        string.IsNullOrWhiteSpace(gameName) ? generic : gameName.Trim();
}
