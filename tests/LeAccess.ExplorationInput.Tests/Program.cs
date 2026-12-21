using LeAccess.Accessibility.Controls;
using LeAccess.Accessibility.Exploration;

int checks = 0;
void Check(bool condition, string label) { checks++; if (!condition) throw new Exception(label); }
void Is(FlickDirection expected, float x, float y, float px, float py, string label) =>
    Check(StickFlick.Detect(x, y, px, py) == expected, $"{label}: expected {expected}, got {StickFlick.Detect(x, y, px, py)}");

Is(FlickDirection.Up, 0, 1, 0, 0, "up");
Is(FlickDirection.Down, 0, -1, 0, 0, "down");
Is(FlickDirection.Left, -1, 0, 0, 0, "left");
Is(FlickDirection.Right, 1, 0, 0, 0, "right");
Is(FlickDirection.Up, 0, 0.5f, 0, 0, "threshold is inclusive");
Is(FlickDirection.None, 0, 0.49f, 0, 0, "below threshold");
Is(FlickDirection.None, 0.2f, -0.3f, 0, 0, "drift");
Is(FlickDirection.Right, 0.9f, 0.6f, 0, 0, "horizontal dominant");
Is(FlickDirection.Down, 0.6f, -0.9f, 0, 0, "vertical dominant down");
Is(FlickDirection.Up, 0.7f, 0.7f, 0, 0, "exact diagonal prefers vertical");
Is(FlickDirection.None, 0, 1, 0, 1, "held stick does not repeat");
Is(FlickDirection.None, 1, 0, 0, 1, "rotating a held stick needs neutral");
Is(FlickDirection.None, 0, 1, 0.5f, 0, "previous at threshold is not neutral");
Is(FlickDirection.Up, 0, 1, 0.49f, 0.49f, "previous just under threshold is neutral");
Is(FlickDirection.None, float.NaN, 1, 0, 0, "NaN rejected");
Is(FlickDirection.None, 0, 1, 0, float.PositiveInfinity, "infinity rejected");

// One command per flick: simulate a frame sequence of one push, hold, release, second push.
var frames = new (float x, float y)[] { (0, 0), (0.3f, 0.1f), (0, 0.9f), (0, 1), (0.1f, 0.8f), (0, 0.2f), (0, 0), (-1, 0.1f), (-1, 0) };
float px = 0, py = 0; var fired = new List<FlickDirection>();
foreach (var (x, y) in frames)
{
    var command = StickFlick.Detect(x, y, px, py);
    if (command != FlickDirection.None) fired.Add(command);
    px = x; py = y;
}
Check(fired.Count == 2 && fired[0] == FlickDirection.Up && fired[1] == FlickDirection.Left,
    "A held push yields one command and the next flick another");

// Create stays the mod button on PlayStation pads; other pads use L3 unless the option is off.
Check(ModifierChoice.For(true, true) == ModifierButton.Back, "DualSense/DualShock keep Create with the option on");
Check(ModifierChoice.For(true, false) == ModifierButton.Back, "DualSense/DualShock keep Create with the option off");
Check(ModifierChoice.For(false, true) == ModifierButton.LeftStick, "Other pads use L3");
Check(ModifierChoice.For(false, false) == ModifierButton.Back, "Other pads fall back to Back/View with the option off");

// Suppression ledger with fakes.
var enabled = new Dictionary<string, bool> { ["a"] = true, ["b"] = true, ["c"] = true, ["d"] = false };
var held = new HashSet<string>();
var enableLog = new List<string>();
void Enable(string id) { enabled[id] = true; enableLog.Add(id); }
var ledger = new BindingSuppression<string>();
foreach (var id in new[] { "a", "b", "c" }) { enabled[id] = false; ledger.Record(id); }
Check(ledger.Count == 3, "Ledger remembers each disabled binding");
held.Add("b");
int restored = ledger.ReleaseWhenUp(held.Contains, Enable);
Check(restored == 2 && ledger.Count == 1 && enabled["a"] && enabled["c"] && !enabled["b"], "Only released bindings are re-enabled");
Check(!enabled["d"] && !enableLog.Contains("d"), "A binding the mod did not disable is never enabled");
Check(ledger.ReleaseWhenUp(held.Contains, Enable) == 0 && !enabled["b"], "A still-held binding stays disabled");
held.Clear();
Check(ledger.ReleaseWhenUp(held.Contains, Enable) == 1 && enabled["b"] && ledger.Count == 0, "Binding restores once its button is up");
Check(enableLog.Count(x => x == "b") == 1 && ledger.ReleaseWhenUp(held.Contains, Enable) == 0, "Nothing is restored twice");

foreach (var id in new[] { "a", "b" }) { enabled[id] = false; ledger.Record(id); }
held.Add("a"); held.Add("b");
Check(ledger.RestoreAll(Enable) == 2 && enabled["a"] && enabled["b"] && ledger.Count == 0, "RestoreAll ignores held hardware and empties the ledger");
Check(ledger.RestoreAll(Enable) == 0, "RestoreAll on an empty ledger is a no-op");

ledger.Record("a"); ledger.Record("b"); enabled["a"] = enabled["b"] = false;
int calls = 0;
ledger.RestoreAll(id => { calls++; if (id == "a") throw new InvalidOperationException("collected"); Enable(id); });
Check(calls == 2 && enabled["b"] && ledger.Count == 0, "A failing restore cannot strand the others");
ledger.Record("a"); ledger.Record("b"); enabled["a"] = enabled["b"] = false; held.Clear();
ledger.ReleaseWhenUp(id => id == "a" ? throw new Exception("stale") : false, Enable);
Check(ledger.Count == 0 && enabled["a"] && enabled["b"], "A button state read that throws is treated as released");

// The command table.
var table = CommandTable.Default;
var rows = new (ModCommand cmd, PadInput pad, string key, KeyMods mods)[]
{
    (ModCommand.ModMenu, PadInput.LeftShoulder, "F1", KeyMods.Ctrl),
    (ModCommand.Vitals, PadInput.FaceWest, "R", KeyMods.None),
    (ModCommand.Lock, PadInput.FaceSouth, "B", KeyMods.Ctrl),
    (ModCommand.Gold, PadInput.FaceNorth, "G", KeyMods.Ctrl),
    (ModCommand.RepeatEntry, PadInput.FaceEast, "Keypad5", KeyMods.Ctrl),
    (ModCommand.TraceLock, PadInput.RightTrigger, "Keypad0", KeyMods.Ctrl),
    (ModCommand.Minions, PadInput.RightShoulder, "M", KeyMods.Ctrl),
    (ModCommand.Status, PadInput.None, "L", KeyMods.Ctrl),
    (ModCommand.CategoryPrevious, PadInput.RightStickUp, "Keypad8", KeyMods.Ctrl),
    (ModCommand.CategoryNext, PadInput.RightStickDown, "Keypad2", KeyMods.Ctrl),
    (ModCommand.EntryPrevious, PadInput.RightStickLeft, "Keypad4", KeyMods.Ctrl),
    (ModCommand.EntryNext, PadInput.RightStickRight, "Keypad6", KeyMods.Ctrl),
};
Check(table.Bindings.Count == rows.Length, "Default has exactly the expected rows");
for (int i = 0; i < rows.Length; i++)
{
    var b = table.Bindings[i]; var r = rows[i];
    Check(b.Command == r.cmd && b.Pad == new PadChord(r.pad) && b.Key == new KeyChord(r.key, r.mods), $"Default row {i} ({r.cmd}) matches");
}
Check(table.Bindings[0].Command == ModCommand.ModMenu, "the menu chord comes first");
Check(table.For(ModCommand.Vitals).Key == new KeyChord("R", KeyMods.None), "Vitals is a bare R on the keyboard");
Check(table.For(ModCommand.None).Pad.Input == PadInput.None && table.For(ModCommand.None).Key.Key == null, "an unknown command is unbound");
Check(table.Bindings.Select(b => b.Command).Distinct().Count() == table.Bindings.Count, "no command is bound twice");
Check(table.Bindings.Where(b => b.Pad.Input != PadInput.None).Select(b => b.Pad).Distinct().Count()
    == table.Bindings.Count(b => b.Pad.Input != PadInput.None), "no duplicate pad chord");
Check(table.Bindings.Where(b => b.Key.Key != null).Select(b => b.Key).Distinct().Count()
    == table.Bindings.Count(b => b.Key.Key != null), "no duplicate key chord");
Check(ModCommands.Bindable.Length == 12 && ModCommands.Bindable.OrderBy(c => c).SequenceEqual(table.Bindings.Select(b => b.Command).OrderBy(c => c)),
    "every command is bindable once");
Check(ModCommands.Bindable[0] == ModCommand.ModMenu && ModCommands.Id(ModCommand.CategoryPrevious) == "category_previous" && ModCommands.Id(ModCommand.ModMenu) == "mod_menu",
    "ids are snake_case");

PadFrame Frame(params PadInput[] pressed) { var f = new PadFrame(); foreach (var p in pressed) f.Press(p); return f; }
ModCommand Pad(PadFrame f, bool layer = true) => table.ResolvePad(f, layer).Command;
foreach (var r in rows.Where(r => r.pad != PadInput.None))
    Check(Pad(Frame(r.pad)) == r.cmd, $"{r.pad} gives {r.cmd}");
Check(Pad(Frame()) == ModCommand.None, "no input, no command");
Check(Pad(Frame(PadInput.Back, PadInput.LeftTrigger)) == ModCommand.None, "unbound inputs give nothing");

// Precedence follows the table: the menu chord first, then Vitals > Lock > Gold > Repeat > TraceLock > Minions > flick.
var chain = new[] { PadInput.LeftShoulder, PadInput.FaceWest, PadInput.FaceSouth, PadInput.FaceNorth, PadInput.FaceEast, PadInput.RightTrigger };
var chainCommands = new[] { ModCommand.ModMenu, ModCommand.Vitals, ModCommand.Lock, ModCommand.Gold, ModCommand.RepeatEntry, ModCommand.TraceLock };
for (int i = 0; i < chain.Length; i++)
    Check(Pad(Frame(chain.Skip(i).Append(PadInput.RightShoulder).Append(PadInput.RightStickUp).ToArray())) == chainCommands[i],
        $"{chainCommands[i]} beats everything after it");
foreach (var trigger in new[] { PadInput.RightTrigger, PadInput.LeftTrigger })
{
    var custom = new CommandTable(new[] { new CommandBinding(ModCommand.Lock, new PadChord(trigger), default) });
    var unguarded = new PadFrame(); unguarded.PressUnguarded(trigger);
    Check(custom.ResolvePad(unguarded, true) == new PadResolution(ModCommand.None, ModCommand.Lock), $"an unguarded {trigger} fills Unguarded and no command");
    Check(custom.ResolvePad(unguarded, false) == default, $"an unguarded {trigger} is dropped while the layer is inactive");
    var guarded = Frame(trigger);
    Check(custom.ResolvePad(guarded, true) == new PadResolution(ModCommand.Lock, ModCommand.None), $"a guarded {trigger} gives the command");
    var demoted = Frame(trigger); demoted.Demote(trigger);
    Check(!demoted.Has(trigger) && demoted.HasUnguarded(trigger), "Demote moves a press to the unguarded set");
}
var unguardedR2 = new PadFrame(); unguardedR2.PressUnguarded(PadInput.RightTrigger);
Check(table.ResolvePad(unguardedR2, true) == new PadResolution(ModCommand.None, ModCommand.TraceLock), "the default R2 binding reports the trace lock as unguarded");
var withButton = unguardedR2; withButton.Press(PadInput.FaceSouth);
Check(table.ResolvePad(withButton, true).Command == ModCommand.Lock, "an earlier row's guarded press beats a later unguarded one");
var cleared = Frame(PadInput.Back, PadInput.FaceSouth); cleared.Clear(PadInput.Back);
Check(!cleared.Has(PadInput.Back) && cleared.Has(PadInput.FaceSouth), "Clear removes one input");
Check(Pad(Frame(PadInput.RightShoulder, PadInput.RightStickDown)) == ModCommand.Minions, "Minions beats a flick");
Check(Pad(Frame(PadInput.RightStickUp, PadInput.RightStickLeft)) == ModCommand.CategoryPrevious, "a flick resolves in table order");

// The layer gates every pad chord, the keyboard needs no layer.
foreach (var r in rows.Where(r => r.pad != PadInput.None))
    Check(Pad(Frame(r.pad), false) == ModCommand.None, $"{r.pad} is dropped while the layer is inactive");

// Keyboard: exact modifiers, table order.
ModCommand Key(string name, KeyMods held) =>
    table.ResolveKeyboard(i => table.Bindings[i].Key.Key == name, held);
foreach (var r in rows.Where(r => r.key != null))
    Check(Key(r.key, r.mods) == r.cmd, $"{BindingText.FormatKey(new KeyChord(r.key, r.mods))} gives {r.cmd}");
Check(Key("B", KeyMods.Ctrl | KeyMods.Shift) == ModCommand.None, "Ctrl+Shift+B gives nothing");
Check(Key("B", KeyMods.Ctrl | KeyMods.Alt) == ModCommand.None, "Ctrl+Alt+B gives nothing");
Check(Key("B", KeyMods.None) == ModCommand.None, "a bare B gives nothing");
Check(Key("B", KeyMods.Shift) == ModCommand.None, "Shift+B gives nothing");
Check(Key("R", KeyMods.Ctrl) == ModCommand.None && Key("R", KeyMods.Shift) == ModCommand.None, "Vitals needs a bare R");
Check(Key("F1", KeyMods.Ctrl | KeyMods.Shift) == ModCommand.None, "the menu key is exact like every chord");
Check(Key("Q", KeyMods.Ctrl) == ModCommand.None, "an unbound key gives nothing");
Check(table.ResolveKeyboard(_ => true, KeyMods.Ctrl) == ModCommand.ModMenu, "same-frame ties resolve in table order");
Check(table.ResolveKeyboard(_ => true, KeyMods.None) == ModCommand.Vitals, "no modifiers gives the bare-key command");
Check(new KeyChord("B", KeyMods.Ctrl).Matches(KeyMods.Ctrl) && !new KeyChord("B", KeyMods.Ctrl).Matches(KeyMods.Ctrl | KeyMods.Shift), "KeyChord matches exactly");

// BindingText.
foreach (PadInput input in Enum.GetValues(typeof(PadInput)))
{
    Check(BindingText.TryParsePad(BindingText.FormatPad(input), out var parsed) && parsed == input, $"{input} round-trips");
    Check(BindingText.TryParsePad(BindingText.FormatPad(input).ToUpperInvariant(), out parsed) && parsed == input, $"{input} parses case-insensitively");
}
Check(BindingText.FormatPad(PadInput.None) == "none" && BindingText.FormatPad(PadInput.RightStickUp) == "RightStickUp", "pad names are the position names");
foreach (var junk in new[] { "", " ", null, "Cross", "FaceSouth+FaceEast", "12", "default" })
    Check(!BindingText.TryParsePad(junk, out _), $"pad junk '{junk}' is rejected");
foreach (var chord in rows.Where(r => r.key != null).Select(r => new KeyChord(r.key, r.mods))
    .Concat(new[] { new KeyChord("Keypad5", KeyMods.Ctrl | KeyMods.Shift), new KeyChord("F12", KeyMods.Ctrl | KeyMods.Shift | KeyMods.Alt),
        new KeyChord("LeftArrow", KeyMods.Alt), new KeyChord(null, KeyMods.None) }))
    Check(BindingText.TryParseKey(BindingText.FormatKey(chord), out var back) && back == chord, $"{BindingText.FormatKey(chord)} round-trips");
Check(BindingText.FormatKey(new KeyChord("Keypad5", KeyMods.Alt | KeyMods.Ctrl | KeyMods.Shift)) == "Ctrl+Shift+Alt+Keypad5", "modifier order is Ctrl, Shift, Alt");
Check(BindingText.FormatKey(new KeyChord("Keypad5", KeyMods.Ctrl | KeyMods.Shift)) == "Ctrl+Shift+Keypad5", "Ctrl+Shift+Keypad5");
Check(BindingText.TryParseKey("ctrl+shift+keypad5", out var lower) && lower == new KeyChord("Keypad5", KeyMods.Ctrl | KeyMods.Shift), "key parsing is case-insensitive");
Check(BindingText.TryParseKey("b", out lower) && lower == new KeyChord("B", KeyMods.None), "a letter is upper-cased");
Check(BindingText.TryParseKey("NONE", out lower) && lower.Key == null, "none parses to an unbound chord");
foreach (var junk in new[] { "", "  ", null, "Ctrl+", "+B", "Ctrl+Ctrl+B", "Ctrl", "Foo+B", "B C", "Ctrl++B", "B-" })
    Check(!BindingText.TryParseKey(junk, out _), $"key junk '{junk}' is rejected");

// BindingSet.
(BindingSet set, MemoryStore store, List<string> log) NewSet()
{
    var store = new MemoryStore(); var log = new List<string>();
    var set = new BindingSet(store, CommandTable.Default, log.Add);
    set.Load();
    return (set, store, log);
}
PadInput PadOf(BindingSet set, ModCommand c) => set.Current.For(c).Pad.Input;
KeyChord KeyOf(BindingSet set, ModCommand c) => set.Current.For(c).Key;
{
    var (set, store, log) = NewSet();
    Check(set.Version == 1, "Load counts as a version");
    Check(PadOf(set, ModCommand.Lock) == PadInput.FaceSouth && KeyOf(set, ModCommand.Lock) == new KeyChord("B", KeyMods.Ctrl), "an empty store gives the defaults");
    var result = set.Assign(ModCommand.Lock, BindingDevice.Pad, "FaceEast");
    Check(result.Outcome == BindingOutcome.Changed && result.Displaced == ModCommand.RepeatEntry, "taking another command's button reports it displaced");
    Check(PadOf(set, ModCommand.Lock) == PadInput.FaceEast && PadOf(set, ModCommand.RepeatEntry) == PadInput.None, "the chord moves; the old holder is unbound");
    Check(store.Values[(ModCommand.RepeatEntry, BindingDevice.Pad)] == "none" && store.Values[(ModCommand.Lock, BindingDevice.Pad)] == "FaceEast", "the displaced command stores none, the capture an explicit position");
    Check(set.Version == 2, "Assign bumps the version");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "FaceEast").Outcome == BindingOutcome.Unchanged && set.Version == 2, "the same chord again is unchanged");
    result = set.Assign(ModCommand.Lock, BindingDevice.Pad, "default");
    Check(result.Outcome == BindingOutcome.Changed && result.Displaced == ModCommand.None && PadOf(set, ModCommand.Lock) == PadInput.FaceSouth, "default restores the table chord");
    Check(store.Values[(ModCommand.Lock, BindingDevice.Pad)] == "default", "default is stored as the word");
    result = set.Assign(ModCommand.Gold, BindingDevice.Pad, "none");
    Check(result.Outcome == BindingOutcome.Changed && PadOf(set, ModCommand.Gold) == PadInput.None, "none clears");
    result = set.Assign(ModCommand.Gold, BindingDevice.Keyboard, "ctrl+shift+keypad9");
    Check(KeyOf(set, ModCommand.Gold) == new KeyChord("Keypad9", KeyMods.Ctrl | KeyMods.Shift) && store.Values[(ModCommand.Gold, BindingDevice.Keyboard)] == "Ctrl+Shift+Keypad9", "a key chord is stored canonically");
    result = set.Assign(ModCommand.Lock, BindingDevice.Keyboard, "Ctrl+G");
    Check(result.Displaced == ModCommand.Gold || KeyOf(set, ModCommand.Gold).Key == "Keypad9", "Gold had moved off Ctrl+G, so nobody is displaced");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Keyboard, "Ctrl+Keypad9").Outcome == BindingOutcome.Changed, "a free chord binds");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "Nonsense").Outcome == BindingOutcome.Refused, "a junk chord is refused");
    Check(set.Assign(ModCommand.None, BindingDevice.Pad, "FaceEast").Outcome == BindingOutcome.Refused, "no command, no binding");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "Back").Outcome == BindingOutcome.Refused, "Back is never bindable");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "LeftStickPress").Outcome == BindingOutcome.Refused, "L3 is not bindable while it is another pad's mod button");
    set.PadExcluded = input => PadCapture.IsExcluded(input, false);
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "LeftStickPress").Outcome == BindingOutcome.Changed, "L3 is bindable once that option is off");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Pad, "Back").Outcome == BindingOutcome.Refused, "Back stays excluded");
}
{
    // The way into the menu from the keyboard.
    var (set, store, _) = NewSet();
    Check(set.Assign(ModCommand.ModMenu, BindingDevice.Keyboard, "none").Outcome == BindingOutcome.Refused, "the keyboard menu shortcut cannot be cleared");
    Check(set.Assign(ModCommand.Lock, BindingDevice.Keyboard, "Ctrl+F1").Outcome == BindingOutcome.Refused && KeyOf(set, ModCommand.ModMenu).Key == "F1", "another command cannot take it");
    Check(set.Assign(ModCommand.ModMenu, BindingDevice.Keyboard, "Ctrl+F2").Outcome == BindingOutcome.Changed && KeyOf(set, ModCommand.ModMenu).Key == "F2", "it can change");
    Check(set.Assign(ModCommand.ModMenu, BindingDevice.Pad, "none").Outcome == BindingOutcome.Changed && PadOf(set, ModCommand.ModMenu) == PadInput.None, "the pad shortcut can be none");
    Check(set.Assign(ModCommand.ModMenu, BindingDevice.Keyboard, "default").Outcome == BindingOutcome.Changed && KeyOf(set, ModCommand.ModMenu).Key == "F1", "and back to default");
    var result = set.Assign(ModCommand.Lock, BindingDevice.Keyboard, "Ctrl+G");
    Check(result.Displaced == ModCommand.Gold && KeyOf(set, ModCommand.Gold).Key == null, "keyboard chords displace too");
}
{
    // Load: hand-edited values.
    var store = new MemoryStore(); var log = new List<string>();
    store.Values[(ModCommand.ModMenu, BindingDevice.Keyboard)] = "none";
    store.Values[(ModCommand.Lock, BindingDevice.Pad)] = "garbage";
    store.Values[(ModCommand.Gold, BindingDevice.Pad)] = "FaceSouth";
    store.Values[(ModCommand.Minions, BindingDevice.Pad)] = "Back";
    store.Values[(ModCommand.Status, BindingDevice.Keyboard)] = "Ctrl+B";
    store.Values[(ModCommand.Vitals, BindingDevice.Pad)] = "RightStickUp";
    var set = new BindingSet(store, CommandTable.Default, log.Add);
    set.Load(); set.Load();
    Check(KeyOf(set, ModCommand.ModMenu) == new KeyChord("F1", KeyMods.Ctrl), "a keyboard menu shortcut of none loads as the default");
    Check(PadOf(set, ModCommand.Gold) == PadInput.FaceSouth && PadOf(set, ModCommand.Lock) == PadInput.None, "an explicit chord beats a default-derived one, and the loser is unbound");
    Check(PadOf(set, ModCommand.Minions) == PadInput.None, "a stored excluded input loads as unbound");
    Check(KeyOf(set, ModCommand.Status) == new KeyChord("B", KeyMods.Ctrl) && KeyOf(set, ModCommand.Lock).Key == null, "an explicit key beats the default holder");
    Check(PadOf(set, ModCommand.Vitals) == PadInput.RightStickUp && PadOf(set, ModCommand.CategoryPrevious) == PadInput.None, "explicit beats default-derived in either order");
    Check(store.Values[(ModCommand.Lock, BindingDevice.Pad)] == "garbage" && store.Values[(ModCommand.ModMenu, BindingDevice.Keyboard)] == "none", "load never writes back");
    Check(log.Count(line => line.Contains("garbage")) == 1, "a bad value is logged once across loads");
    Check(set.Version == 2, "each Load bumps the version");
    // Explicit pair clashes: table order decides.
    var tie = new MemoryStore();
    tie.Values[(ModCommand.Gold, BindingDevice.Pad)] = "FaceEast"; tie.Values[(ModCommand.Lock, BindingDevice.Pad)] = "FaceEast";
    var tieSet = new BindingSet(tie, CommandTable.Default, _ => { }); tieSet.Load();
    Check(PadOf(tieSet, ModCommand.Lock) == PadInput.FaceEast && PadOf(tieSet, ModCommand.Gold) == PadInput.None, "two explicit holders: the first in table order keeps it");
}
{
    // Migration.
    var (set, store, _) = NewSet();
    LegacyBindings.Migrate(set, "R", true, "F1", true);
    Check(store.Values.Count == 0, "all-default legacy values change nothing");
    LegacyBindings.Migrate(set, "X", false, "F5", false);
    Check(KeyOf(set, ModCommand.Vitals) == new KeyChord("X", KeyMods.None) && PadOf(set, ModCommand.Vitals) == PadInput.None, "ReportKey and ReportWithControllerView carry over");
    Check(KeyOf(set, ModCommand.ModMenu) == new KeyChord("F5", KeyMods.Ctrl) && PadOf(set, ModCommand.ModMenu) == PadInput.None, "OpenKey and ControllerShortcut carry over");
    var (none, _, noneLog) = NewSet();
    LegacyBindings.Migrate(none, "None", true, "None", true);
    Check(KeyOf(none, ModCommand.Vitals).Key == null, "a ReportKey of None unbinds the vitals key");
    Check(KeyOf(none, ModCommand.ModMenu) == new KeyChord("F1", KeyMods.Ctrl) && noneLog.Any(l => l.Contains("cannot be cleared")), "an OpenKey of None keeps the default and says why");
    var (kept, keptStore, _) = NewSet();
    keptStore.Values[(ModCommand.Vitals, BindingDevice.Keyboard)] = "Ctrl+V";
    keptStore.Values[(ModCommand.Vitals, BindingDevice.Pad)] = "FaceEast";
    keptStore.Values[(ModCommand.ModMenu, BindingDevice.Keyboard)] = "Ctrl+F9";
    keptStore.Values[(ModCommand.ModMenu, BindingDevice.Pad)] = "RightShoulder";
    kept.Load();
    LegacyBindings.Migrate(kept, "X", false, "F5", false);
    Check(keptStore.Values[(ModCommand.Vitals, BindingDevice.Keyboard)] == "Ctrl+V" && keptStore.Values[(ModCommand.Vitals, BindingDevice.Pad)] == "FaceEast" &&
        keptStore.Values[(ModCommand.ModMenu, BindingDevice.Keyboard)] == "Ctrl+F9" && keptStore.Values[(ModCommand.ModMenu, BindingDevice.Pad)] == "RightShoulder",
        "a value the player already set is never overwritten");
}

// PadCapture.
foreach (bool leftStick in new[] { true, false })
{
    Check(PadCapture.Decide(Frame(), leftStick) == (CaptureStep.Wait, PadInput.None), "nothing pressed waits");
    Check(PadCapture.Decide(Frame(PadInput.Back), leftStick).Step == CaptureStep.Cancel, "Back (Create) always cancels");
    Check(PadCapture.Decide(Frame(PadInput.Back, PadInput.FaceSouth), leftStick).Step == CaptureStep.Cancel, "a mod button beats a bindable press");
    foreach (var input in new[] { PadInput.FaceSouth, PadInput.FaceEast, PadInput.FaceWest, PadInput.FaceNorth, PadInput.LeftShoulder, PadInput.RightShoulder,
        PadInput.LeftTrigger, PadInput.RightTrigger, PadInput.DPadUp, PadInput.DPadDown, PadInput.DPadLeft, PadInput.DPadRight, PadInput.RightStickUp,
        PadInput.RightStickDown, PadInput.RightStickLeft, PadInput.RightStickRight, PadInput.RightStickPress, PadInput.Start })
        Check(PadCapture.Decide(Frame(input), leftStick) == (CaptureStep.Bind, input), $"{input} binds");
}
Check(PadCapture.Decide(Frame(PadInput.LeftStickPress), true).Step == CaptureStep.Cancel, "L3 cancels while it is the other pads' mod button");
Check(PadCapture.Decide(Frame(PadInput.LeftStickPress), false) == (CaptureStep.Bind, PadInput.LeftStickPress), "L3 binds once that option is off");
Check(PadCapture.IsExcluded(PadInput.Back, false) && PadCapture.IsExcluded(PadInput.Back, true) && PadCapture.IsExcluded(PadInput.LeftStickPress, true) && !PadCapture.IsExcluded(PadInput.LeftStickPress, false), "excluded inputs by setting");
var order = new[] { PadInput.FaceSouth, PadInput.FaceEast, PadInput.FaceWest, PadInput.FaceNorth, PadInput.LeftShoulder, PadInput.RightShoulder, PadInput.LeftTrigger, PadInput.RightTrigger,
    PadInput.DPadUp, PadInput.DPadDown, PadInput.DPadLeft, PadInput.DPadRight, PadInput.RightStickUp, PadInput.RightStickDown, PadInput.RightStickLeft, PadInput.RightStickRight,
    PadInput.RightStickPress, PadInput.LeftStickPress, PadInput.Start };
for (int i = 0; i < order.Length; i++)
    Check(PadCapture.Decide(Frame(order.Skip(i).ToArray()), false) == (CaptureStep.Bind, order[i]), $"{order[i]} wins over everything after it");

// R2: the trace lock.
const GuidanceMode B = GuidanceMode.Beacon, T = GuidanceMode.Trace;
Check(TraceGuide.Decide(null, null, B) == TraceAction.Empty, "R2 with nothing selected and no lock is empty");
Check(TraceGuide.Decide(null, "a", T) == TraceAction.Empty && TraceGuide.Decide(null, "a", B) == TraceAction.Empty, "R2 with nothing selected is empty even when locked");
Check(TraceGuide.Decide("a", null, B) == TraceAction.Start, "R2 on an entry with no lock starts");
Check(TraceGuide.Decide("a", "b", B) == TraceAction.Retarget && TraceGuide.Decide("a", "b", T) == TraceAction.Retarget, "R2 on another entry retargets in either mode");
Check(TraceGuide.Decide("a", "a", B) == TraceAction.SwitchToTrace, "R2 on the beacon-mode lock switches to trace");
Check(TraceGuide.Decide("a", "a", T) == TraceAction.Cancel, "R2 on the trace-mode lock cancels");
// Circle: the stretch while trace speech is active, else the entry.
Check(TraceGuide.Repeat(false, T, true) == RepeatChoice.Entry, "Circle without a lock repeats the entry");
Check(TraceGuide.Repeat(true, T, false) == RepeatChoice.Stretch, "Circle in trace mode repeats the stretch");
Check(TraceGuide.Repeat(true, B, true) == RepeatChoice.Stretch, "Circle in beacon mode with TraceBeaconGuidance repeats the stretch");
Check(TraceGuide.Repeat(true, B, false) == RepeatChoice.Entry, "Circle in beacon mode without tracing repeats the entry");

// The menu chord's modifier: own mod button first, loose L3 only while nothing is bound to L3.
{
    var defaults = CommandTable.Default;
    Check(MenuChordRule.Modifier(PadInput.Back, true, false, defaults) == PadInput.Back, "own mod button is the modifier");
    Check(MenuChordRule.Modifier(PadInput.Back, false, true, defaults) == PadInput.LeftStickPress, "loose L3 is the modifier with default bindings (DualSense L3+L1)");
    Check(MenuChordRule.Modifier(PadInput.Back, false, false, defaults) == PadInput.None, "no modifier when nothing is down");
    var onL3 = new MemoryStore();
    onL3.Values[(ModCommand.ModMenu, BindingDevice.Pad)] = "LeftStickPress";
    var bound = new BindingSet(onL3, CommandTable.Default, _ => { });
    bound.PadExcluded = input => PadCapture.IsExcluded(input, false);
    bound.Load();
    Check(bound.Current.For(ModCommand.ModMenu).Pad.Input == PadInput.LeftStickPress, "L3 binds when the option is off");
    Check(MenuChordRule.Modifier(PadInput.Back, false, true, bound.Current) == PadInput.None, "a lone L3 is not a modifier while L3 is bound");
    var frame = new PadFrame();
    var modifier = MenuChordRule.Modifier(PadInput.Back, false, true, bound.Current);
    Check(modifier == PadInput.None && bound.Current.ResolvePad(frame, false).Command == ModCommand.None, "a lone L3 click does not open the menu");
    Check(MenuChordRule.Modifier(PadInput.Back, true, true, bound.Current) == PadInput.Back, "Create held with L3 bound: Create stays the modifier");
    // Turning the option on after the fact: re-loading drops the L3 binding from the live table.
    bound.PadExcluded = input => PadCapture.IsExcluded(input, true);
    bound.Load();
    Check(bound.Current.For(ModCommand.ModMenu).Pad.Input == PadInput.None, "turning the option on unbinds L3 at once");
    Check(MenuChordRule.Modifier(PadInput.LeftStickPress, true, true, bound.Current) == PadInput.LeftStickPress, "own L3 modifier with the option on");
    // Turning it back off restores the stored binding.
    bound.PadExcluded = input => PadCapture.IsExcluded(input, false);
    bound.Load();
    Check(bound.Current.For(ModCommand.ModMenu).Pad.Input == PadInput.LeftStickPress, "turning the option off restores the stored L3 binding");
}

Console.WriteLine($"Exploration input tests passed: {checks} checks.");

sealed class MemoryStore : IBindingStore
{
    internal readonly Dictionary<(ModCommand, BindingDevice), string> Values = new();
    public string Read(ModCommand command, BindingDevice device) => Values.GetValueOrDefault((command, device));
    public void Write(ModCommand command, BindingDevice device, string text) => Values[(command, device)] = text;
}
