using System;
using System.Collections.Generic;

namespace LeAccess.Accessibility.Controls;

internal enum BindingDevice { Pad, Keyboard }

// Where binding text lives (the config file in the game, a dictionary in tests). Read gives the stored text, null
// when there is none.
internal interface IBindingStore
{
    string Read(ModCommand command, BindingDevice device);
    void Write(ModCommand command, BindingDevice device, string text);
}

internal enum BindingOutcome { Changed, Unchanged, Refused }

// Displaced is the command that lost the chord to this assignment (None when nobody did).
internal readonly record struct BindingResult(BindingOutcome Outcome, ModCommand Displaced);

// The live bindings: the default table with the stored overrides applied. Bad or clashing stored text is resolved in
// memory only and never written back. See reference/controls-bindings.md.
internal sealed class BindingSet
{
    private readonly IBindingStore _store;
    private readonly CommandTable _defaults;
    private readonly Action<string> _log;
    private readonly HashSet<string> _logged = new();

    internal BindingSet(IBindingStore store, CommandTable defaults, Action<string> log)
    {
        _store = store;
        _defaults = defaults;
        _log = log ?? (_ => { });
        Current = defaults;
    }

    internal CommandTable Current { get; private set; }

    // Pad inputs that cannot be bound (PadCapture.IsExcluded under the current settings); read at each resolve.
    internal Func<PadInput, bool> PadExcluded { get; set; } = input => PadCapture.IsExcluded(input, true);

    // Changes whenever Current is replaced, so readers of derived data (parsed key codes) know to parse again.
    internal int Version { get; private set; }

    internal void Load() => Replace(Resolve(true));

    internal void Note(string message) => _log(message);

    // The stored text, "default" when nothing is stored.
    internal string Stored(ModCommand command, BindingDevice device)
    {
        string text = _store.Read(command, device)?.Trim();
        return string.IsNullOrEmpty(text) ? BindingText.Default : text;
    }

    // token is "default", "none" or a chord. A captured chord is written as given; the previous holder of the chord
    // on this device is set to none and returned.
    internal BindingResult Assign(ModCommand command, BindingDevice device, string token)
    {
        var row = _defaults.For(command);
        token = token?.Trim();
        if (string.IsNullOrEmpty(token) || !Has(command)) return Refuse($"unusable binding for {command}: '{token}'");
        var effective = Resolve(false);

        string written;
        PadInput pad = PadInput.None;
        KeyChord key = default;
        if (token.Equals(BindingText.Default, StringComparison.OrdinalIgnoreCase))
        {
            written = BindingText.Default;
            pad = row.Pad.Input;
            key = row.Key;
        }
        else if (device == BindingDevice.Pad ? BindingText.TryParsePad(token, out pad) && !PadExcluded(pad) : BindingText.TryParseKey(token, out key))
            written = device == BindingDevice.Pad ? BindingText.FormatPad(pad) : BindingText.FormatKey(key);
        else return Refuse($"unusable {device} binding for {command}: '{token}'");

        bool none = device == BindingDevice.Pad ? pad == PadInput.None : key.Key is null;
        if (device == BindingDevice.Keyboard && command == ModCommand.ModMenu && none)
            return Refuse("the keyboard shortcut of the settings menu cannot be cleared");

        var displaced = ModCommand.None;
        if (!none)
            foreach (var other in effective.Bindings)
            {
                if (other.Command == command || !Same(device, other, pad, key)) continue;
                displaced = other.Command;
                break;
            }
        if (displaced == ModCommand.ModMenu && device == BindingDevice.Keyboard)
            return Refuse("the keyboard shortcut of the settings menu cannot be taken by another command");

        if (displaced == ModCommand.None && Stored(command, device).Equals(written, StringComparison.OrdinalIgnoreCase))
            return new BindingResult(BindingOutcome.Unchanged, ModCommand.None);
        if (displaced != ModCommand.None) _store.Write(displaced, device, BindingText.None);
        _store.Write(command, device, written);
        Replace(Resolve(false));
        return new BindingResult(BindingOutcome.Changed, displaced);
    }

    private BindingResult Refuse(string reason)
    {
        _log($"[Controls] {reason}");
        return new BindingResult(BindingOutcome.Refused, ModCommand.None);
    }

    private bool Has(ModCommand command)
    {
        foreach (var binding in _defaults.Bindings)
            if (binding.Command == command) return true;
        return false;
    }

    private void Replace(CommandTable table)
    {
        Current = table;
        Version++;
    }

    private static bool Same(BindingDevice device, CommandBinding binding, PadInput pad, KeyChord key) =>
        device == BindingDevice.Pad ? binding.Pad.Input == pad
            : binding.Key.Key is not null && Chord(binding.Key) == Chord(key);

    private static string Chord(KeyChord key) => BindingText.FormatKey(key).ToLowerInvariant();

    private readonly record struct Slot(PadInput Pad, KeyChord Key, bool Explicit);

    private CommandTable Resolve(bool log)
    {
        var rows = _defaults.Bindings;
        var pads = new Slot[rows.Count];
        var keys = new Slot[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            pads[i] = ReadPad(rows[i], log);
            keys[i] = ReadKey(rows[i], log);
            // The way into the menu from the keyboard always exists.
            if (rows[i].Command == ModCommand.ModMenu && keys[i].Key.Key is null)
            {
                keys[i] = new Slot(PadInput.None, rows[i].Key, false);
                if (log) Once($"the keyboard shortcut of the settings menu cannot be none; using {BindingText.FormatKey(rows[i].Key)}");
            }
        }
        for (int i = 0; i < rows.Count; i++)
        {
            if (pads[i].Pad == PadInput.None) continue;
            int winner = Winner(rows.Count, j => pads[j].Pad == pads[i].Pad, j => pads[j].Explicit, _ => false);
            if (winner == i) continue;
            if (log) Once($"{rows[i].Command} and {rows[winner].Command} are both bound to {BindingText.FormatPad(pads[i].Pad)} on the controller; {rows[i].Command} is unbound");
            pads[i] = new Slot(PadInput.None, default, false);
        }
        var chords = new string[rows.Count];
        for (int i = 0; i < rows.Count; i++) chords[i] = keys[i].Key.Key is null ? null : Chord(keys[i].Key);
        for (int i = 0; i < rows.Count; i++)
        {
            if (chords[i] is null) continue;
            int winner = Winner(rows.Count, j => chords[j] == chords[i], j => keys[j].Explicit,
                j => rows[j].Command == ModCommand.ModMenu);
            if (winner == i) continue;
            if (log) Once($"{rows[i].Command} and {rows[winner].Command} are both bound to {BindingText.FormatKey(keys[i].Key)} on the keyboard; {rows[i].Command} is unbound");
            keys[i] = new Slot(PadInput.None, new KeyChord(null, KeyMods.None), false);
            chords[i] = null;
        }
        var resolved = new CommandBinding[rows.Count];
        for (int i = 0; i < rows.Count; i++)
            resolved[i] = new CommandBinding(rows[i].Command, new PadChord(pads[i].Pad), keys[i].Key);
        return new CommandTable(resolved);
    }

    // The row that keeps a chord several rows hold: a pinned row first, then an explicit one, then the first in table order.
    private static int Winner(int count, Func<int, bool> holds, Func<int, bool> isExplicit, Func<int, bool> pinned)
    {
        int first = -1, explicitRow = -1;
        for (int j = 0; j < count; j++)
        {
            if (!holds(j)) continue;
            if (pinned(j)) return j;
            if (first < 0) first = j;
            if (explicitRow < 0 && isExplicit(j)) explicitRow = j;
        }
        return explicitRow >= 0 ? explicitRow : first;
    }

    private Slot ReadPad(CommandBinding row, bool log)
    {
        string text = Stored(row.Command, BindingDevice.Pad);
        if (text.Equals(BindingText.Default, StringComparison.OrdinalIgnoreCase)) return new Slot(row.Pad.Input, default, false);
        if (BindingText.TryParsePad(text, out var input) && PadExcluded(input))
        {
            if (log) Once($"{BindingText.FormatPad(input)} is the mod button on some pads and cannot be bound; {row.Command} is unbound on the controller");
            return new Slot(PadInput.None, default, true);
        }
        if (BindingText.TryParsePad(text, out input)) return new Slot(input, default, true);
        if (log) Once($"unreadable controller binding for {row.Command}: '{text}'; using the default");
        return new Slot(row.Pad.Input, default, false);
    }

    private Slot ReadKey(CommandBinding row, bool log)
    {
        string text = Stored(row.Command, BindingDevice.Keyboard);
        if (text.Equals(BindingText.Default, StringComparison.OrdinalIgnoreCase)) return new Slot(PadInput.None, row.Key, false);
        if (BindingText.TryParseKey(text, out var chord)) return new Slot(PadInput.None, chord, true);
        if (log) Once($"unreadable keyboard binding for {row.Command}: '{text}'; using the default");
        return new Slot(PadInput.None, row.Key, false);
    }

    private void Once(string message)
    {
        if (_logged.Add(message)) _log($"[Controls] {message}");
    }
}

// Carries the options the first release of this system replaced into the new entries.
internal static class LegacyBindings
{
    // The old keys are Unity KeyCode names, "None" for disabled. A value moves only into an entry still at default,
    // so a binding the player already set is never overwritten.
    internal static void Migrate(BindingSet set, string reportKey, bool reportOnPad, string openKey, bool menuOnPad)
    {
        if (!IsNameOf(reportKey, "R") && set.Stored(ModCommand.Vitals, BindingDevice.Keyboard) == BindingText.Default &&
            !string.IsNullOrWhiteSpace(reportKey))
            set.Assign(ModCommand.Vitals, BindingDevice.Keyboard, IsNameOf(reportKey, "None") ? BindingText.None : reportKey);
        if (!IsNameOf(openKey, "F1") && !string.IsNullOrWhiteSpace(openKey) &&
            set.Stored(ModCommand.ModMenu, BindingDevice.Keyboard) == BindingText.Default)
        {
            if (IsNameOf(openKey, "None"))
                set.Note("[Controls] the old settings-menu key was None; the keyboard shortcut stays Ctrl+F1, which cannot be cleared");
            else set.Assign(ModCommand.ModMenu, BindingDevice.Keyboard, "Ctrl+" + openKey.Trim());
        }
        if (!reportOnPad && set.Stored(ModCommand.Vitals, BindingDevice.Pad) == BindingText.Default)
            set.Assign(ModCommand.Vitals, BindingDevice.Pad, BindingText.None);
        if (!menuOnPad && set.Stored(ModCommand.ModMenu, BindingDevice.Pad) == BindingText.Default)
            set.Assign(ModCommand.ModMenu, BindingDevice.Pad, BindingText.None);
    }

    private static bool IsNameOf(string text, string name) => string.Equals(text?.Trim(), name, StringComparison.OrdinalIgnoreCase);
}
