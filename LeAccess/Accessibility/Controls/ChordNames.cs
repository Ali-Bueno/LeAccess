using System.Text;
using LeAccess.Accessibility.Announcements;
using LeAccess.I18n;

namespace LeAccess.Accessibility.Controls;

internal enum PadFamily { PlayStation, Xbox }

// Binding names for speech: a pad's own button labels, and keys with their modifiers.
internal static class ChordNames
{
    internal static string Pad(PadInput input, PadFamily family)
    {
        bool xbox = family == PadFamily.Xbox;
        return input switch
        {
            PadInput.FaceSouth => xbox ? "A" : Button("cross"),
            PadInput.FaceEast => xbox ? "B" : Button("circle"),
            PadInput.FaceWest => xbox ? "X" : Button("square"),
            PadInput.FaceNorth => xbox ? "Y" : Button("triangle"),
            PadInput.LeftShoulder => xbox ? Button("left_shoulder") : "L1",
            PadInput.RightShoulder => xbox ? Button("right_shoulder") : "R1",
            PadInput.LeftTrigger => xbox ? Button("left_trigger") : "L2",
            PadInput.RightTrigger => xbox ? Button("right_trigger") : "R2",
            PadInput.Back => Button(xbox ? "view" : "create"),
            PadInput.Start => Button(xbox ? "menu" : "options"),
            PadInput.LeftStickPress => xbox ? Button("left_stick_button") : "L3",
            PadInput.RightStickPress => xbox ? Button("right_stick_button") : "R3",
            PadInput.DPadUp => Button("d_pad_up"),
            PadInput.DPadDown => Button("d_pad_down"),
            PadInput.DPadLeft => Button("d_pad_left"),
            PadInput.DPadRight => Button("d_pad_right"),
            PadInput.RightStickUp => Button("right_stick_up"),
            PadInput.RightStickDown => Button("right_stick_down"),
            PadInput.RightStickLeft => Button("right_stick_left"),
            PadInput.RightStickRight => Button("right_stick_right"),
            _ => ModText.Get("controls.unbound")
        };
    }

    private static string Button(string id) => ModText.Get("input.button." + id);

    // Ctrl + Shift + Alt, then the key: "Ctrl + B", "Ctrl + Numpad 5".
    internal static string Key(KeyChord chord)
    {
        if (chord.Key is null) return ModText.Get("controls.unbound");
        var text = new StringBuilder();
        if ((chord.Mods & KeyMods.Ctrl) != 0) text.Append(ModText.Get("controls.key.ctrl")).Append(" + ");
        if ((chord.Mods & KeyMods.Shift) != 0) text.Append(ModText.Get("controls.key.shift")).Append(" + ");
        if ((chord.Mods & KeyMods.Alt) != 0) text.Append(ModText.Get("controls.key.alt")).Append(" + ");
        return text.Append(KeyName(chord.Key)).ToString();
    }

    // Unity key names read as words: Keypad5 is Numpad 5, LeftArrow is Left Arrow, Alpha1 is 1.
    private static string KeyName(string key)
    {
        if (key.StartsWith("Keypad") && key.Length > "Keypad".Length)
            return ModText.Format("controls.key.numpad", Words(key["Keypad".Length..]));
        if (key.StartsWith("Alpha") && key.Length == "Alpha".Length + 1 && char.IsDigit(key[^1])) return key[^1].ToString();
        return ButtonNames.Localize(Words(key));
    }

    private static string Words(string name)
    {
        var text = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && char.IsLower(name[i - 1])) text.Append(' ');
            text.Append(name[i]);
        }
        return text.ToString();
    }
}
