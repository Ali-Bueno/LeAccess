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
var rows = new (ExplorationCommand cmd, PadInput pad, string key, KeyMods mods, ExplorationCommand unguarded)[]
{
    (ExplorationCommand.Vitals, PadInput.FaceWest, null, KeyMods.None, ExplorationCommand.None),
    (ExplorationCommand.Lock, PadInput.FaceSouth, "B", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.Gold, PadInput.FaceNorth, "G", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.RepeatEntry, PadInput.FaceEast, "Keypad5", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.TraceLock, PadInput.RightTrigger, "Keypad0", KeyMods.Ctrl, ExplorationCommand.TraceLockUnavailable),
    (ExplorationCommand.Minions, PadInput.RightShoulder, "M", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.Status, PadInput.None, "L", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.CategoryPrevious, PadInput.RightStickUp, "Keypad8", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.CategoryNext, PadInput.RightStickDown, "Keypad2", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.EntryPrevious, PadInput.RightStickLeft, "Keypad4", KeyMods.Ctrl, ExplorationCommand.None),
    (ExplorationCommand.EntryNext, PadInput.RightStickRight, "Keypad6", KeyMods.Ctrl, ExplorationCommand.None),
};
Check(table.Bindings.Count == rows.Length, "Default has exactly the expected rows");
for (int i = 0; i < rows.Length; i++)
{
    var b = table.Bindings[i]; var r = rows[i];
    Check(b.Command == r.cmd && b.Pad == new PadChord(r.pad) && b.Key == new KeyChord(r.key, r.mods) && b.Unguarded == r.unguarded,
        $"Default row {i} ({r.cmd}) matches");
}
Check(table.Bindings.Select(b => b.Command).Distinct().Count() == table.Bindings.Count, "no command is bound twice");
Check(table.Bindings.Where(b => b.Pad.Input != PadInput.None).Select(b => b.Pad).Distinct().Count()
    == table.Bindings.Count(b => b.Pad.Input != PadInput.None), "no duplicate pad chord");
Check(table.Bindings.Where(b => b.Key.Key != null).Select(b => b.Key).Distinct().Count()
    == table.Bindings.Count(b => b.Key.Key != null), "no duplicate key chord");

PadFrame Frame(params PadInput[] pressed) { var f = new PadFrame(); foreach (var p in pressed) f.Press(p); return f; }
ExplorationCommand Pad(PadFrame f, bool layer = true) => table.ResolvePad(f, layer);
foreach (var r in rows.Where(r => r.pad != PadInput.None))
    Check(Pad(Frame(r.pad)) == r.cmd, $"{r.pad} gives {r.cmd}");
Check(Pad(Frame()) == ExplorationCommand.None, "no input, no command");
Check(Pad(Frame(PadInput.Back, PadInput.LeftTrigger)) == ExplorationCommand.None, "unbound inputs give nothing");

// Precedence: Vitals > Lock > Gold > Repeat > TraceLock > TraceLockUnavailable > Minions > flick.
var chain = new[] { PadInput.FaceWest, PadInput.FaceSouth, PadInput.FaceNorth, PadInput.FaceEast, PadInput.RightTrigger };
var chainCommands = new[] { ExplorationCommand.Vitals, ExplorationCommand.Lock, ExplorationCommand.Gold, ExplorationCommand.RepeatEntry, ExplorationCommand.TraceLock };
for (int i = 0; i < chain.Length; i++)
    Check(Pad(Frame(chain.Skip(i).Append(PadInput.RightShoulder).Append(PadInput.RightStickUp).ToArray())) == chainCommands[i],
        $"{chainCommands[i]} beats everything after it");
var unguarded = new PadFrame(); unguarded.PressUnguarded(PadInput.RightTrigger);
Check(Pad(unguarded) == ExplorationCommand.TraceLockUnavailable, "an unguarded R2 says the trace lock is unavailable");
var unguardedWithMinion = unguarded; unguardedWithMinion.Press(PadInput.RightShoulder); unguardedWithMinion.Press(PadInput.RightStickUp);
Check(Pad(unguardedWithMinion) == ExplorationCommand.TraceLockUnavailable, "unavailable beats Minions and a flick");
var guardedAndUnguarded = unguarded; guardedAndUnguarded.Press(PadInput.RightTrigger);
Check(Pad(guardedAndUnguarded) == ExplorationCommand.TraceLock, "a guarded R2 beats an unguarded one");
foreach (var (button, command) in new[] { (PadInput.FaceWest, ExplorationCommand.Vitals), (PadInput.FaceSouth, ExplorationCommand.Lock),
    (PadInput.FaceNorth, ExplorationCommand.Gold), (PadInput.FaceEast, ExplorationCommand.RepeatEntry) })
{
    var withButton = unguarded; withButton.Press(button);
    Check(Pad(withButton) == command, $"{button} beats an unguarded R2");
}
Check(Pad(Frame(PadInput.RightShoulder, PadInput.RightStickDown)) == ExplorationCommand.Minions, "Minions beats a flick");
Check(Pad(Frame(PadInput.RightStickUp, PadInput.RightStickLeft)) == ExplorationCommand.CategoryPrevious, "a flick resolves in table order");

// The layer gates every pad chord, the keyboard needs no layer.
foreach (var r in rows.Where(r => r.pad != PadInput.None))
    Check(Pad(Frame(r.pad), false) == ExplorationCommand.None, $"{r.pad} is dropped while the layer is inactive");
Check(Pad(unguarded, false) == ExplorationCommand.None, "an unguarded R2 is dropped while the layer is inactive");

// Keyboard: exact modifiers, table order.
ExplorationCommand Key(string name, KeyMods held) =>
    table.ResolveKeyboard(i => table.Bindings[i].Key.Key == name, held);
foreach (var r in rows.Where(r => r.key != null))
    Check(Key(r.key, KeyMods.Ctrl) == r.cmd, $"Ctrl+{r.key} gives {r.cmd}");
Check(Key("B", KeyMods.Ctrl | KeyMods.Shift) == ExplorationCommand.None, "Ctrl+Shift+B gives nothing");
Check(Key("B", KeyMods.Ctrl | KeyMods.Alt) == ExplorationCommand.None, "Ctrl+Alt+B gives nothing");
Check(Key("B", KeyMods.None) == ExplorationCommand.None, "a bare B gives nothing");
Check(Key("B", KeyMods.Shift) == ExplorationCommand.None, "Shift+B gives nothing");
Check(Key("Q", KeyMods.Ctrl) == ExplorationCommand.None, "an unbound key gives nothing");
Check(table.ResolveKeyboard(_ => true, KeyMods.Ctrl) == ExplorationCommand.Lock, "same-frame ties resolve in table order, skipping the unbound row");
Check(table.ResolveKeyboard(_ => true, KeyMods.None) == ExplorationCommand.None, "no modifiers, no keyboard command");
Check(new KeyChord("B", KeyMods.Ctrl).Matches(KeyMods.Ctrl) && !new KeyChord("B", KeyMods.Ctrl).Matches(KeyMods.Ctrl | KeyMods.Shift), "KeyChord matches exactly");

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

Console.WriteLine($"Exploration input tests passed: {checks} checks.");
