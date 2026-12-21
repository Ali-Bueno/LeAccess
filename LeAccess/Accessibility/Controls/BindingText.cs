using System;
using System.Collections.Generic;
using System.Text;

namespace LeAccess.Accessibility.Controls;

// The config grammar of a binding: "default", "none", a pad position name or a key chord such as Ctrl+Shift+Keypad5.
internal static class BindingText
{
    internal const string Default = "default";
    internal const string None = "none";

    private static readonly Dictionary<string, PadInput> PadNames = BuildPadNames();

    private static Dictionary<string, PadInput> BuildPadNames()
    {
        var names = new Dictionary<string, PadInput>(StringComparer.OrdinalIgnoreCase);
        foreach (PadInput input in Enum.GetValues(typeof(PadInput)))
            if (input != PadInput.None) names[input.ToString()] = input;
        return names;
    }

    internal static string FormatPad(PadInput input) => input == PadInput.None ? None : input.ToString();

    // "none" parses to PadInput.None; anything but a position name is rejected.
    internal static bool TryParsePad(string text, out PadInput input)
    {
        input = PadInput.None;
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return false;
        if (text.Equals(None, StringComparison.OrdinalIgnoreCase)) return true;
        return PadNames.TryGetValue(text, out input);
    }

    internal static string FormatKey(KeyChord chord)
    {
        if (chord.Key is null) return None;
        var text = new StringBuilder();
        if ((chord.Mods & KeyMods.Ctrl) != 0) text.Append("Ctrl+");
        if ((chord.Mods & KeyMods.Shift) != 0) text.Append("Shift+");
        if ((chord.Mods & KeyMods.Alt) != 0) text.Append("Alt+");
        return text.Append(chord.Key).ToString();
    }

    // "none" parses to an unbound chord. The key is a Unity KeyCode name; it is not checked against the enum here.
    internal static bool TryParseKey(string text, out KeyChord chord)
    {
        chord = default;
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) return false;
        if (text.Equals(None, StringComparison.OrdinalIgnoreCase)) return true;
        var parts = text.Split('+');
        var mods = KeyMods.None;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            var mod = Modifier(parts[i].Trim());
            if (mod == KeyMods.None || (mods & mod) != 0) return false;
            mods |= mod;
        }
        string key = parts[^1].Trim();
        if (key.Length == 0 || Modifier(key) != KeyMods.None) return false;
        foreach (char character in key)
            if (!char.IsLetterOrDigit(character) && character != '_') return false;
        chord = new KeyChord(char.ToUpperInvariant(key[0]) + key[1..], mods);
        return true;
    }

    private static KeyMods Modifier(string name) => name.ToLowerInvariant() switch
    {
        "ctrl" or "control" => KeyMods.Ctrl,
        "shift" => KeyMods.Shift,
        "alt" => KeyMods.Alt,
        _ => KeyMods.None
    };
}
