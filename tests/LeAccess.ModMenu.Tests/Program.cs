using System.Text.Json;
using System.Text.RegularExpressions;
using LeAccess.Accessibility.Controls;
using LeAccess.Accessibility.ModMenu;
using LeAccess.I18n;

int checks = 0;
void Check(bool condition, string label) { checks++; if (!condition) throw new Exception(label); }
void Equal<T>(T expected, T actual, string label) =>
    Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{label}: expected {expected}, got {actual}");

ModText.Initialize(null, _ => { });
ModText.SetLanguage("en");
ListPosition.Enabled = true;

// Navigation: no wrapping, a page opens on Cross, Back returns to the entry that opened it, Back on the first page closes.
var inner = new MenuPage("Inner", new MenuItem[] { new Plain("a"), new Plain("b") });
var root = new MenuPage("Root", new MenuItem[] { new Plain("first"), new PageItem(inner), new Plain("last") });
var navigator = new MenuNavigator(root);
Equal(ModText.Format("list.position", 1, 3), navigator.Focus()[(navigator.Focus().IndexOf(", ") + 2)..], "position follows the label");
navigator.Handle(MenuCommand.Previous);
Equal(0, navigator.Index, "no wrap at the top");
navigator.Handle(MenuCommand.Next);
Equal(ModText.Format("menu.submenu", "Inner"), navigator.Focus().Split(", ")[0] + ", " + navigator.Focus().Split(", ")[1], "a page entry says it is a submenu");
var opened = navigator.Handle(MenuCommand.Activate);
Check(opened.Speech.StartsWith("Inner. a"), "opening a page says its title and first entry");
Equal(1, navigator.Depth, "page pushed");
navigator.Handle(MenuCommand.Last);
Equal(1, navigator.Index, "Last");
navigator.Handle(MenuCommand.Next);
Equal(1, navigator.Index, "no wrap at the bottom");
var path = navigator.Path;
Equal("1,1", string.Join(",", path), "path from the first page");
var back = navigator.Handle(MenuCommand.Back);
Equal(0, navigator.Depth, "Back pops");
Equal(1, navigator.Index, "Back returns to the entry that opened the page");
Check(!back.Close && back.Speech.Contains("Inner"), "Back speaks the entry again");
Check(navigator.Handle(MenuCommand.Back).Close, "Back on the first page closes");
var rebuilt = new MenuNavigator(root);
rebuilt.Follow(path);
Equal(1, rebuilt.Depth, "Follow re-enters the page");
Equal(1, rebuilt.Index, "Follow restores the entry");
rebuilt.Follow(new[] { 9, 9 });
Check(rebuilt.Index >= 0, "Follow clamps a stale path");
Check(new MenuNavigator(new MenuPage("Empty", Array.Empty<MenuItem>())).Handle(MenuCommand.Next).Speech is null, "empty page is quiet");
ListPosition.Enabled = false;
Equal("first", new MenuNavigator(root).Focus(), "positions can be switched off");
ListPosition.Enabled = true;

// Booleans flip with Cross or either direction.
var flag = new FakeSetting(typeof(bool), true, true);
var toggle = new SettingItem(flag, new SettingSpec("Enabled", "x"), "Toggle", null);
Equal(ModText.Get("state.on"), toggle.Value, "on");
Equal(ModText.Get("state.off"), toggle.Activate().Speech, "Cross toggles");
toggle.Adjust(-1);
Equal(true, (bool)flag.Value, "left toggles too");

// Integers step and clamp to the option's own range.
var volume = new FakeSetting(typeof(int), 100, 100, (0, 100));
var percent = new SettingItem(volume, new SettingSpec("Volume", "v", SettingUnit.Percent, 5), "Volume", "Loudness");
Check(!percent.Adjust(1), "at the maximum nothing changes");
percent.Adjust(-1);
Equal(95, (int)volume.Value, "steps by five");
Equal(ModText.Format("menu.unit.percent", 95), percent.Value, "percent unit");
volume.Value = 3;
percent.Adjust(-1);
Equal(0, (int)volume.Value, "clamps at the minimum");
Check(percent.Reset() && (int)volume.Value == 100, "Triangle restores the default");
Check(percent.Details.Contains(ModText.Format("menu.default", ModText.Format("menu.unit.percent", 100))), "details give the default");
Check(percent.Details.Contains(ModText.Format("menu.range", ModText.Format("menu.unit.percent", 0), ModText.Format("menu.unit.percent", 100))), "details give the range");
Check(percent.Details.StartsWith("Loudness"), "details start with the description");

// Floats step on the step grid without drift; the catalog bounds apply when the option has none.
var multiplier = new FakeSetting(typeof(float), 1f, 1f);
var times = new SettingItem(multiplier, new SettingSpec("M", "m", SettingUnit.Times, 0.25, 0.5, 4), "Range", null);
for (int i = 0; i < 3; i++) times.Adjust(-1);
Equal(0.5f, (float)multiplier.Value, "float clamps to catalog minimum");
for (int i = 0; i < 5; i++) times.Adjust(1);
Equal(1.75f, (float)multiplier.Value, "float steps exactly");
var seconds = new FakeSetting(typeof(double), 0.2, 0.2);
var poll = new SettingItem(seconds, new SettingSpec("P", "p", SettingUnit.Seconds, 0.1, 0.1, 2), "Poll", null);
poll.Adjust(1);
Equal(0.3, (double)seconds.Value, "double avoids 0.30000000000000004");
var range = new FakeSetting(typeof(int), 12, 12, (0, 30));
var zero = new SettingItem(range, new SettingSpec("R", "r", SettingUnit.Metres, 1, ZeroText: "menu.value.game_range"), "Range", null);
range.Value = 0;
Equal(ModText.Get("menu.value.game_range"), zero.Value, "zero has its own words");

// Choices move without wrapping; the language list starts with automatic.
var language = new FakeSetting(typeof(string), "auto", "auto");
var choice = new SettingItem(language, new SettingSpec("Language", "language", Choices: ModMenuCatalog.Languages), "Language", null,
    code => "name:" + code);
Equal("name:auto", choice.Value, "choice text");
choice.Adjust(-1);
Equal("auto", (string)language.Value, "no wrap before the first");
choice.Activate();
Equal("en", (string)language.Value, "Cross moves to the next choice");
language.Value = "pt-BR";
choice.Adjust(1);
Equal("auto", (string)language.Value, "an unknown value restarts at the first");
// Number choices (life and mana steps): stored as numbers, read with their unit, no wrap.
var lifeStep = new FakeSetting(typeof(int), 25, 25);
var steps = new SettingItem(lifeStep, new SettingSpec("LifeStep", "vitals_life_every", SettingUnit.Percent, Choices: ModMenuCatalog.VitalSteps),
    "Life step", null);
Equal(SettingItem.UnitText(SettingUnit.Percent, 25), steps.Value, "a number choice reads with its unit");
steps.Adjust(1);
Equal(25, (int)lifeStep.Value, "no wrap after the last step");
steps.Adjust(-1);
Equal(10, (int)lifeStep.Value, "left moves to the previous step");
steps.Activate();
Equal(25, (int)lifeStep.Value, "Cross moves to the next step");
lifeStep.Value = 7;
steps.Adjust(1);
Equal(1, (int)lifeStep.Value, "an unlisted number restarts at the first step");
var text = new FakeSetting(typeof(string), "{0}", "{0}");
var free = new SettingItem(text, new SettingSpec("F", "f"), "Format", null);
Check(!free.Adjust(1), "free text does not step");
Equal(ModText.Get("menu.edit_in_file"), free.Activate().Speech, "free text points to the file");

// The catalog covers every option the mod binds, and every text key exists.
string repo = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(repo, "LeAccess", "LeAccess.csproj"))) repo = Path.GetDirectoryName(repo)!;
var english = JsonSerializer.Deserialize<Dictionary<string, string>>(
    File.ReadAllText(Path.Combine(repo, "LeAccess", "Translations", "en.json")))!;
var listed = new HashSet<string>();
var ids = new HashSet<string>();
foreach (var section in ModMenuCatalog.Sections)
{
    Check(english.ContainsKey($"menu.section.{section.Id}"), $"section title {section.Id}");
    foreach (var spec in section.Options)
    {
        listed.Add($"{section.Section}/{spec.Key}");
        Check(ids.Add(spec.Id), $"unique id {spec.Id}");
        Check(english.ContainsKey($"menu.option.{spec.Id}") && english.ContainsKey($"menu.option.{spec.Id}.details"),
            $"texts for {spec.Id}");
    }
}
var grouped = new HashSet<string>();
foreach (var group in ModMenuCatalog.Groups)
{
    Check(english.ContainsKey($"menu.group.{group.Id}"), $"group title {group.Id}");
    foreach (var section in group.Sections) Check(grouped.Add(section.Id), $"section {section.Id} in one group");
}
Check(grouped.SetEquals(ModMenuCatalog.Sections.Select(section => section.Id)), "every section page is in a group");
Check(ModMenuCatalog.Groups.Any(group => group.Id == ModMenuCatalog.SoundsGroup), "the sounds group holds the master volume");
foreach (string key in new[] { "menu.listen", "menu.preview_hint", "menu.world_volumes", "menu.distances", "menu.sound_hint" })
    Check(english.ContainsKey(key), $"sound page text {key}");
Check(english.ContainsKey($"menu.option.{ModMenuCatalog.MasterVolume.Id}.details"), "master volume texts");
foreach (string code in ModMenuCatalog.Languages)
    Check(english.ContainsKey($"menu.language.{code}"), $"language name {code}");
var bind = new Regex(@"\.Bind\(\s*([A-Za-z_]\w*|""[^""]*"")\s*,\s*""([^""]+)""");
int binds = 0;
foreach (string file in Directory.EnumerateFiles(Path.Combine(repo, "LeAccess"), "*.cs", SearchOption.AllDirectories))
{
    if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")) continue;
    string source = File.ReadAllText(file);
    foreach (Match match in bind.Matches(source))
    {
        string section = match.Groups[1].Value, key = match.Groups[2].Value;
        if (section.StartsWith('"')) section = section.Trim('"');
        else
        {
            var constant = Regex.Match(source, $@"const string {section} = ""([^""]+)""");
            section = constant.Success ? constant.Groups[1].Value : null;
        }
        if (section != null && ModMenuCatalog.SoundPageSections.Contains(section)) continue;
        if (section != null && ModMenuCatalog.Retired.Contains($"{section}/{key}")) continue;
        binds++;
        bool found = section != null ? listed.Contains($"{section}/{key}") : listed.Any(entry => entry.EndsWith("/" + key));
        Check(found, $"{section ?? "?"}/{key} ({Path.GetFileName(file)}) is in the menu catalog");
    }
}
Check(binds >= 50, $"found the mod's options ({binds})");

// The Controls pages.
var store = new MemoryBindings();
var bindings = new BindingSet(store, CommandTable.Default, _ => { });
bindings.Load();
var family = PadFamily.PlayStation;
var controls = ControlsPages.Build(bindings, () => family);
Equal(ModText.Get("menu.group.controls"), controls.Label, "the group is titled Controls");
Equal(2, controls.Page.Items.Count, "a controller page and a keyboard page");
Equal(ModText.Get("controls.page.pad"), controls.Page.Items[0].Label, "controller page title");
Equal(ModText.Get("controls.page.keyboard"), controls.Page.Items[1].Label, "keyboard page title");
foreach (var pageItem in controls.Page.Items)
{
    var items = pageItem.Page.Items.Cast<BindingItem>().ToList();
    Check(items.Select(item => item.Command).SequenceEqual(ModCommands.Bindable), $"{pageItem.Label} lists every bindable command in page order");
}
foreach (var command in ModCommands.Bindable)
{
    string id = ModCommands.Id(command);
    Check(english.ContainsKey($"controls.command.{id}") && english.ContainsKey($"controls.command.{id}.details"), $"texts for command {id}");
}
foreach (string key in new[] { "menu.group.controls", "controls.page.pad", "controls.page.keyboard", "controls.unbound", "controls.press_button", "controls.press_key",
    "controls.moved", "controls.refused_last", "controls.unavailable", "controls.pad_hint", "controls.key_hint", "controls.key.ctrl", "controls.key.shift",
    "controls.key.alt", "controls.key.numpad", "input.button.create", "input.button.options", "input.button.view", "input.button.menu",
    "input.button.right_stick_up", "input.button.right_stick_down", "input.button.right_stick_left", "input.button.right_stick_right" })
    Check(english.ContainsKey(key), $"controls text {key}");
Check(english.Keys.All(key => !key.StartsWith("menu.option.mod_menu_") && !key.StartsWith("menu.option.vitals_report_key") && !key.StartsWith("menu.option.vitals_controller_view")),
    "the retired option texts are gone");
BindingItem Item(ModCommand command, BindingDevice device) =>
    (BindingItem)controls.Page.Items[device == BindingDevice.Pad ? 0 : 1].Page.Items.Cast<MenuItem>().Single(item => ((BindingItem)item).Command == command);
var lockPad = Item(ModCommand.Lock, BindingDevice.Pad);
var lockKey = Item(ModCommand.Lock, BindingDevice.Keyboard);
Equal(ModText.Get("controls.command.lock"), lockPad.Label, "label is the command's");
Equal(ModText.Get("input.button.cross"), lockPad.Value, "PlayStation names the south button Cross");
family = PadFamily.Xbox;
Equal("A", lockPad.Value, "Xbox names it A");
Equal(ModText.Get("input.button.left_shoulder"), Item(ModCommand.ModMenu, BindingDevice.Pad).Value, "Xbox names L1 Left Shoulder");
Equal(ModText.Get("input.button.left_stick_button"), ChordNames.Pad(PadInput.LeftStickPress, PadFamily.Xbox), "Xbox L3");
Equal(ModText.Get("input.button.view"), ChordNames.Pad(PadInput.Back, PadFamily.Xbox), "Xbox Back is View");
family = PadFamily.PlayStation;
Equal("L1", Item(ModCommand.ModMenu, BindingDevice.Pad).Value, "PlayStation names L1");
Equal(ModText.Get("input.button.create"), ChordNames.Pad(PadInput.Back, PadFamily.PlayStation), "PlayStation Back is Create");
Equal(ModText.Get("input.button.options"), ChordNames.Pad(PadInput.Start, PadFamily.PlayStation), "PlayStation Start is Options");
Equal("L3", ChordNames.Pad(PadInput.LeftStickPress, PadFamily.PlayStation), "PlayStation L3");
Equal(ModText.Get("controls.unbound"), Item(ModCommand.Status, BindingDevice.Pad).Value, "no button reads unbound");
Equal("Ctrl + B", lockKey.Value, "a keyboard chord reads with its modifiers");
Equal("R", Item(ModCommand.Vitals, BindingDevice.Keyboard).Value, "a bare key reads alone");
Equal(ModText.Format("controls.key.numpad", "5"), ChordNames.Key(new KeyChord("Keypad5", KeyMods.None)), "numpad keys read as Numpad 5");
Equal(string.Join(" + ", ModText.Get("controls.key.ctrl"), ModText.Get("controls.key.shift"), ModText.Get("controls.key.alt"), ModText.Format("controls.key.numpad", "5")),
    ChordNames.Key(new KeyChord("Keypad5", KeyMods.Ctrl | KeyMods.Shift | KeyMods.Alt)), "modifiers in order");
Equal("Left Arrow", ChordNames.Key(new KeyChord("LeftArrow", KeyMods.None)), "a key name reads as words");
Equal("3", ChordNames.Key(new KeyChord("Alpha3", KeyMods.None)), "a number row key reads as its digit");
Check(lockPad.Details.Contains(ModText.Get("controls.command.lock.details")) && lockPad.Details.Contains(ModText.Format("menu.default", ModText.Get("input.button.cross"))) &&
    lockPad.Details.Contains(ModText.Get("controls.pad_hint")), "details give the description, the default and the hint");
Check(lockKey.Details.Contains(ModText.Get("controls.key_hint")), "keyboard details give their own hint");
Equal(MenuCapture.PadButton, lockPad.Activate().Capture, "Cross on a pad binding waits for a button");
Equal(ModText.Get("controls.press_button"), lockPad.Activate().Speech, "and says so");
Equal(MenuCapture.KeyChord, lockKey.Activate().Capture, "Cross on a key binding waits for a key");
Equal(MenuCapture.None, new Plain("x").Activate().Capture, "other entries wait for nothing");
var moved = lockPad.Bind("FaceEast");
Equal(ModText.Format("controls.moved", ModText.Get("input.button.circle"), ModText.Get("controls.command.repeat_entry")), moved.Speech, "taking a button says who lost it");
Equal(ModText.Get("input.button.circle"), lockPad.Value, "the item follows the live binding");
Equal(ModText.Get("controls.unbound"), Item(ModCommand.RepeatEntry, BindingDevice.Pad).Value, "the displaced command reads unbound");
var cleared = lockPad.Alternate();
Equal(ModText.Get("controls.unbound"), cleared.Speech, "Square clears");
Equal(ModText.Get("controls.unbound"), lockPad.Value, "and the item reads unbound");
Equal(ModText.Get("input.button.cross"), lockPad.Restore().Speech, "Triangle restores the default");
var menuKey = Item(ModCommand.ModMenu, BindingDevice.Keyboard);
Equal(ModText.Get("controls.refused_last"), menuKey.Alternate().Speech, "the keyboard menu shortcut cannot be cleared");
Equal(ModText.Get("controls.refused_last"), lockKey.Bind("Ctrl+F1").Speech, "or taken");
Equal("Ctrl + F1", menuKey.Value, "it keeps its chord");
Equal(ModText.Format("menu.capture_cancelled", lockKey.Value), lockKey.Cancelled().Speech, "a cancelled capture says so and reads the binding");
var nav = new MenuNavigator(controls.Page.Items[0].Page);
nav.Handle(MenuCommand.Next);
var viaNavigator = nav.Handle(MenuCommand.Reset);
Equal(Item(ModCommand.CategoryPrevious, BindingDevice.Pad).Value, viaNavigator.Speech, "Triangle through the navigator restores the entry's default");
var capture = nav.Handle(MenuCommand.Activate);
Equal(MenuCapture.PadButton, capture.Capture, "Cross through the navigator asks for a capture");
Plain.Pressed = 0;
var plain = new MenuNavigator(new MenuPage("P", new MenuItem[] { new Plain("a") }));
plain.Handle(MenuCommand.Preview);
Equal(1, Plain.Pressed, "Alternate on an ordinary entry still previews");
Equal(null, plain.Handle(MenuCommand.Reset).Speech, "Restore on an entry with no default says nothing");

// After a capture the menu ignores commands until inputs are up, and never for longer than the cap.
{
    var gate = new MenuReleaseGate();
    Check(!gate.Blocks(0, () => true), "an unarmed gate never blocks");
    gate.Arm(10);
    Check(gate.Blocks(10.1, () => true), "a held input blocks");
    Check(gate.Blocks(10.5, () => true), "still held, still blocked");
    Check(!gate.Blocks(10.6, () => false), "released input opens the gate");
    Check(!gate.Blocks(10.7, () => true), "the gate stays open once released");
    gate.Arm(20);
    Check(!gate.Blocks(20 + MenuReleaseGate.MaxSeconds, () => true), "a stuck input cannot block past the cap");
    gate.Arm(30);
    gate.Clear();
    Check(!gate.Blocks(30.1, () => true), "Clear disarms the gate");
}

Console.WriteLine($"ModMenu tests passed: {checks} checks");

sealed class Plain : MenuItem
{
    internal static int Pressed;
    private readonly string _label;
    internal Plain(string label) => _label = label;
    internal override string Label => _label;
    internal override bool Preview() { Pressed++; return true; }
}

sealed class MemoryBindings : IBindingStore
{
    private readonly Dictionary<(ModCommand, BindingDevice), string> _values = new();
    public string Read(ModCommand command, BindingDevice device) => _values.GetValueOrDefault((command, device));
    public void Write(ModCommand command, BindingDevice device, string text) => _values[(command, device)] = text;
}

sealed class FakeSetting : ISetting
{
    internal FakeSetting(Type type, object value, object defaultValue, (double, double)? range = null)
    { Type = type; Value = value; DefaultValue = defaultValue; Range = range; }
    public Type Type { get; }
    public object Value { get; set; }
    public object DefaultValue { get; }
    public (double Minimum, double Maximum)? Range { get; }
}
