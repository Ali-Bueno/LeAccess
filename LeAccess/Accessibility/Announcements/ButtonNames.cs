using System.Text;
using LeAccess.I18n;

namespace LeAccess.Accessibility.Announcements;

// The names the game gives device buttons, in the speech language.
internal static class ButtonNames
{
    // The game supplies English device identifiers (icons on screen); catalogs name them per language.
    internal static string Localize(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return name;
        var key = new StringBuilder("input.button.");
        int prefix = key.Length;
        bool separator = false;
        foreach (char character in name.Trim().ToLowerInvariant())
        {
            if (!char.IsLetterOrDigit(character)) { separator = true; continue; }
            if (separator && key.Length > prefix) key.Append('_');
            key.Append(character);
            separator = false;
        }
        return key.Length == prefix ? name : ModText.GetOrDefault(key.ToString(), name);
    }
}
