namespace LeAccess.Accessibility.Controls;

/// <summary>Which pad input acts as the modifier of the settings menu chord (reference/controls-bindings.md).</summary>
internal static class MenuChordRule
{
    /// <summary>The pad's own mod button when it is down. Otherwise L3, kept as a loose modifier for DualSense L3+L1,
    /// but only while no command is bound to L3 (a bound L3 is a chord input, never the modifier). None when neither.
    /// The caller clears the returned input from the frame, so L3 is never both modifier and chord input.</summary>
    internal static PadInput Modifier(PadInput own, bool ownDown, bool leftStickDown, CommandTable table)
    {
        if (ownDown) return own;
        return leftStickDown && !Bound(table, PadInput.LeftStickPress) ? PadInput.LeftStickPress : PadInput.None;
    }

    private static bool Bound(CommandTable table, PadInput input)
    {
        foreach (var binding in table.Bindings)
            if (binding.Pad.Input == input) return true;
        return false;
    }
}
