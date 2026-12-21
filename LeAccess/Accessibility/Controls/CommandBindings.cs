using System;
using System.Collections.Generic;

namespace LeAccess.Accessibility.Controls;

// Pure binding table for the mod's commands: no Unity or Rewired types so it can be unit tested.
// See reference/controls-bindings.md.

// Pad inputs named by position, not by vendor label.
internal enum PadInput
{
    None, FaceSouth, FaceEast, FaceWest, FaceNorth, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger,
    Back, Start, LeftStickPress, RightStickPress, DPadUp, DPadDown, DPadLeft, DPadRight,
    RightStickUp, RightStickDown, RightStickLeft, RightStickRight
}

[Flags]
internal enum KeyMods { None = 0, Ctrl = 1, Shift = 2, Alt = 4 }

// Every command the mod binds to a button or key. The order of the Bindable list names the pages' order.
internal enum ModCommand
{
    None, ModMenu, Vitals, Lock, Gold, RepeatEntry, TraceLock, Minions, Status,
    CategoryPrevious, CategoryNext, EntryPrevious, EntryNext
}

internal readonly record struct PadChord(PadInput Input);

// Key is a Unity KeyCode name such as "Keypad8"; null means unbound. The held modifiers must match exactly.
internal readonly record struct KeyChord(string Key, KeyMods Mods)
{
    internal bool Matches(KeyMods held) => held == Mods;
}

internal readonly record struct CommandBinding(ModCommand Command, PadChord Pad, KeyChord Key);

// The inputs that fired this frame, as bits by PadInput. Unguarded holds inputs whose game binding cannot be held
// back (a trigger whose element is unknown).
internal struct PadFrame
{
    internal ulong Pressed, Unguarded;

    internal void Press(PadInput input) { if (input != PadInput.None) Pressed |= 1UL << (int)input; }
    internal void PressUnguarded(PadInput input) { if (input != PadInput.None) Unguarded |= 1UL << (int)input; }
    internal bool Has(PadInput input) => input != PadInput.None && (Pressed & (1UL << (int)input)) != 0;
    internal bool HasUnguarded(PadInput input) => input != PadInput.None && (Unguarded & (1UL << (int)input)) != 0;
    internal void Clear(PadInput input) { if (input != PadInput.None) { Pressed &= ~(1UL << (int)input); Unguarded &= ~(1UL << (int)input); } }
    // A press whose game binding cannot be held back.
    internal void Demote(PadInput input)
    {
        if (!Has(input)) return;
        Clear(input);
        PressUnguarded(input);
    }
    internal void Merge(PadFrame other) { Pressed |= other.Pressed; Unguarded |= other.Unguarded; }
}

// Command is the command a guarded press gave; Unguarded is the command whose bound input fired only unguarded
// (Command is then None).
internal readonly record struct PadResolution(ModCommand Command, ModCommand Unguarded);

// Table order is precedence: the first binding whose chord fired wins.
internal sealed class CommandTable
{
    private static readonly KeyMods Ctrl = KeyMods.Ctrl;

    internal static readonly CommandTable Default = new(new[]
    {
        new CommandBinding(ModCommand.ModMenu, new PadChord(PadInput.LeftShoulder), new KeyChord("F1", Ctrl)),
        new CommandBinding(ModCommand.Vitals, new PadChord(PadInput.FaceWest), new KeyChord("R", KeyMods.None)),
        new CommandBinding(ModCommand.Lock, new PadChord(PadInput.FaceSouth), new KeyChord("B", Ctrl)),
        new CommandBinding(ModCommand.Gold, new PadChord(PadInput.FaceNorth), new KeyChord("G", Ctrl)),
        new CommandBinding(ModCommand.RepeatEntry, new PadChord(PadInput.FaceEast), new KeyChord("Keypad5", Ctrl)),
        new CommandBinding(ModCommand.TraceLock, new PadChord(PadInput.RightTrigger), new KeyChord("Keypad0", Ctrl)),
        new CommandBinding(ModCommand.Minions, new PadChord(PadInput.RightShoulder), new KeyChord("M", Ctrl)),
        new CommandBinding(ModCommand.Status, new PadChord(PadInput.None), new KeyChord("L", Ctrl)),
        new CommandBinding(ModCommand.CategoryPrevious, new PadChord(PadInput.RightStickUp), new KeyChord("Keypad8", Ctrl)),
        new CommandBinding(ModCommand.CategoryNext, new PadChord(PadInput.RightStickDown), new KeyChord("Keypad2", Ctrl)),
        new CommandBinding(ModCommand.EntryPrevious, new PadChord(PadInput.RightStickLeft), new KeyChord("Keypad4", Ctrl)),
        new CommandBinding(ModCommand.EntryNext, new PadChord(PadInput.RightStickRight), new KeyChord("Keypad6", Ctrl)),
    });

    internal IReadOnlyList<CommandBinding> Bindings { get; }

    internal CommandTable(IReadOnlyList<CommandBinding> bindings) => Bindings = bindings;

    // The command's row; an unbound row when the table has none.
    internal CommandBinding For(ModCommand command)
    {
        foreach (var binding in Bindings)
            if (binding.Command == command) return binding;
        return new CommandBinding(command, default, default);
    }

    // keyDownAt(i) says whether binding i's key went down this frame; it is asked only for bound keys whose
    // modifiers match.
    internal ModCommand ResolveKeyboard(Func<int, bool> keyDownAt, KeyMods held)
    {
        for (int i = 0; i < Bindings.Count; i++)
        {
            var key = Bindings[i].Key;
            if (key.Key is null || !key.Matches(held)) continue;
            if (keyDownAt(i)) return Bindings[i].Command;
        }
        return ModCommand.None;
    }

    // Pad chords need the layer (the mod button) active.
    internal PadResolution ResolvePad(PadFrame pad, bool layerActive)
    {
        if (!layerActive) return default;
        foreach (var binding in Bindings)
        {
            if (pad.Has(binding.Pad.Input)) return new PadResolution(binding.Command, ModCommand.None);
            if (pad.HasUnguarded(binding.Pad.Input)) return new PadResolution(ModCommand.None, binding.Command);
        }
        return default;
    }
}
