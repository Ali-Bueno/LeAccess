using System;
using System.Collections.Generic;

namespace LeAccess.Accessibility.Exploration;

// Pure binding table for the exploration commands: no Unity or Rewired types so it can be unit tested.
// See reference/exploration-mode.md.

// Pad inputs named by position, not by vendor label.
internal enum PadInput
{
    None, FaceSouth, FaceEast, FaceWest, FaceNorth, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger,
    Back, Start, LeftStickPress, RightStickPress, DPadUp, DPadDown, DPadLeft, DPadRight,
    RightStickUp, RightStickDown, RightStickLeft, RightStickRight
}

[Flags]
internal enum KeyMods { None = 0, Ctrl = 1, Shift = 2, Alt = 4 }

internal readonly record struct PadChord(PadInput Input);

// Key is a Unity KeyCode name such as "Keypad8"; null means unbound. The held modifiers must match exactly.
internal readonly record struct KeyChord(string Key, KeyMods Mods)
{
    internal bool Matches(KeyMods held) => held == Mods;
}

// Unguarded is the command a pad's unguarded press of the same input gives (R2 on a pad whose trigger binding
// cannot be held back).
internal readonly record struct CommandBinding(ExplorationCommand Command, PadChord Pad, KeyChord Key,
    ExplorationCommand Unguarded = ExplorationCommand.None);

// The inputs that fired this frame, as bits by PadInput.
internal struct PadFrame
{
    internal ulong Pressed, Unguarded;

    internal void Press(PadInput input) { if (input != PadInput.None) Pressed |= 1UL << (int)input; }
    internal void PressUnguarded(PadInput input) { if (input != PadInput.None) Unguarded |= 1UL << (int)input; }
    internal bool Has(PadInput input) => input != PadInput.None && (Pressed & (1UL << (int)input)) != 0;
    internal bool HasUnguarded(PadInput input) => input != PadInput.None && (Unguarded & (1UL << (int)input)) != 0;
}

// Table order is precedence: the first binding whose chord fired wins.
internal sealed class CommandTable
{
    private static readonly KeyMods Ctrl = KeyMods.Ctrl;

    internal static readonly CommandTable Default = new(new[]
    {
        // Vitals.ReportKey owns the vitals key until stage 2.
        new CommandBinding(ExplorationCommand.Vitals, new PadChord(PadInput.FaceWest), new KeyChord(null, KeyMods.None)),
        new CommandBinding(ExplorationCommand.Lock, new PadChord(PadInput.FaceSouth), new KeyChord("B", Ctrl)),
        new CommandBinding(ExplorationCommand.Gold, new PadChord(PadInput.FaceNorth), new KeyChord("G", Ctrl)),
        new CommandBinding(ExplorationCommand.RepeatEntry, new PadChord(PadInput.FaceEast), new KeyChord("Keypad5", Ctrl)),
        new CommandBinding(ExplorationCommand.TraceLock, new PadChord(PadInput.RightTrigger), new KeyChord("Keypad0", Ctrl),
            ExplorationCommand.TraceLockUnavailable),
        new CommandBinding(ExplorationCommand.Minions, new PadChord(PadInput.RightShoulder), new KeyChord("M", Ctrl)),
        new CommandBinding(ExplorationCommand.Status, new PadChord(PadInput.None), new KeyChord("L", Ctrl)),
        new CommandBinding(ExplorationCommand.CategoryPrevious, new PadChord(PadInput.RightStickUp), new KeyChord("Keypad8", Ctrl)),
        new CommandBinding(ExplorationCommand.CategoryNext, new PadChord(PadInput.RightStickDown), new KeyChord("Keypad2", Ctrl)),
        new CommandBinding(ExplorationCommand.EntryPrevious, new PadChord(PadInput.RightStickLeft), new KeyChord("Keypad4", Ctrl)),
        new CommandBinding(ExplorationCommand.EntryNext, new PadChord(PadInput.RightStickRight), new KeyChord("Keypad6", Ctrl)),
    });

    internal IReadOnlyList<CommandBinding> Bindings { get; }

    internal CommandTable(IReadOnlyList<CommandBinding> bindings) => Bindings = bindings;

    // keyDownAt(i) says whether binding i's key went down this frame; it is asked only for bound keys whose
    // modifiers match.
    internal ExplorationCommand ResolveKeyboard(Func<int, bool> keyDownAt, KeyMods held)
    {
        for (int i = 0; i < Bindings.Count; i++)
        {
            var key = Bindings[i].Key;
            if (key.Key is null || !key.Matches(held)) continue;
            if (keyDownAt(i)) return Bindings[i].Command;
        }
        return ExplorationCommand.None;
    }

    // Pad chords need the layer (the mod button) active.
    internal ExplorationCommand ResolvePad(PadFrame pad, bool layerActive)
    {
        if (!layerActive) return ExplorationCommand.None;
        foreach (var binding in Bindings)
        {
            if (pad.Has(binding.Pad.Input)) return binding.Command;
            if (binding.Unguarded != ExplorationCommand.None && pad.HasUnguarded(binding.Pad.Input)) return binding.Unguarded;
        }
        return ExplorationCommand.None;
    }
}
