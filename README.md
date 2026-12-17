# LeAccess

A screen-reader accessibility mod for Last Epoch.

Status: first public test release. I have played about 20 hours with it and have a level 23 Paladin. It has been
tested with several characters, online and offline, including co-op with a friend, and the game is quite playable. It
is not finished: some screens are still silent, and you will find rough edges.

What changed in each release is in [CHANGELOG.md](CHANGELOG.md) and where the mod stands in [STATUS.md](STATUS.md);
the technical notes behind each feature are in
[reference/](reference/).

## Disclaimer

This is a hobby project, and it is a mod of a closed-source Unity game. Almost all of the code was written by Claude
(Anthropic's AI) under my direction; I design the features, play, test and report what is wrong. Last Epoch updates
itself through Steam, and any update can break part of the mod or all of it until I catch up. I fix things when I have
time, so bugs will not always be fixed quickly.

That said, it works well. It reads the menus, it lets you explore by sound, and you can fight, loot, craft, level up,
travel and play online with other people. Just know what you are getting into.

## What you need

- **Last Epoch for Windows 64-bit, Steam version.** I test on 1.5.1 (Steam build 25816319). Other stores are untested.
- **A screen reader.** NVDA is what I use and test with. Speech goes through Tolk, which also talks to JAWS and a few
  others and falls back to SAPI if no screen reader is running, but those are untested.
- **A controller.** The mod is built around the game's controller mode; the keyboard only has a few mod shortcuts.
  - DualSense (what I use) or DualShock 4: the **Create** (Share) button is the mod button.
  - Xbox and other controllers: their View/Select button opens the game's controller menu, so **L3** (clicking the
    left stick) is the mod button instead. On those pads L3 no longer toggles the game's overlay map during gameplay
    (it is a purely visual map). In menus L3 still does what the game says: comparing items, forging and so on.
- **Internet on the first launch**, so the loader can download some Unity files. You do not need to install .NET; it is
  in the package.

## Installation

Download the latest version here (this link always points to the newest release):
<https://github.com/Ali-Bueno/LeAccess/releases/latest/download/LeAccess.zip>

What changed in each version, day by day: [CHANGELOG.md](CHANGELOG.md).

1. Close Last Epoch.
2. In Steam, right click Last Epoch, then Manage, then Browse local files.
3. Extract **everything** in the ZIP straight into that folder, next to `Last Epoch.exe`. Do not leave it inside an
   extra folder. You should end up with `winhttp.dll`, `doorstop_config.ini` and the `BepInEx` and `dotnet` folders
   next to `Last Epoch.exe`.
4. Start NVDA before the game.
5. Start the game from Steam as usual. There is no launcher or BAT file.

The first launch can take several minutes while the loader (BepInEx) prepares itself. It is silent; let it finish and
do not close the game. Later launches are fast. After a game update the next launch takes longer again for the same
reason.

With a new account the game first asks you to accept its terms, then for a display name and an email (optional: "no
thanks"). Accept only unlocks once the terms text has been scrolled to the end: the mod says so, names the button that
jumps there and tells you when Accept is available. In the name and email fields Cross opens the screen keyboard, as
in the other name fields below; then go down to Submit.

If you already use BepInEx or other mods, back up their files and `BepInEx/config` before mixing installations.

When a newer version is published, the mod says so each time the game starts (it asks GitHub once per start; turn it
off on the Updates page of the mod menu). To update, close the game and extract the new ZIP the same way; your LeAccess
settings in `BepInEx/config/LeAccess.cfg` are kept.

To turn the mod off, with the game closed, move `BepInEx/plugins/LeAccess` out of the `plugins` folder. To turn off the
loader as well, rename `winhttp.dll` (that also turns off any other BepInEx mods). Your saves are never touched.

## Getting started

Last Epoch is an action RPG in the style of Diablo: you run around, hit things, pick up loot and make your character
stronger. Online and offline both work; the mod keeps whatever you choose on the first screen. Most of what the mod does
happens on its own, by sound and speech, while you play with the game's normal controls:

- The menus speak: the focused element with its value, state and position ("3 of 8"). Push the **right stick up** in a
  menu to hear the details or tooltip of what is focused.
- A wall radar: a knock when a wall comes within about two metres, and a breath when you slip past a wall's edge into
  space that goes on (a doorway, a side passage, the end of a wall). A breath that ends in a quick double pip leads
  toward somewhere you have not explored.
- Wall tones, off by default: an alternative or companion to the radar, in the Grimdark style. A soft, steady rush of
  air per direction grows louder as a wall comes closer: high ahead, low behind, mid in the left or right ear. Turn
  them on in the mod menu (Wall tones page); turn the radar off there to use them instead of it.
- A wall bump: a dull thud from the side you push when you walk into a wall and stop, and your footsteps go quiet
  while you keep pushing, so you know you are no longer walking.
- Things in the world have sounds: loot by rarity, gold, potions, chests, the stash, portals, waypoints, exits, shrines,
  rifts, NPCs (wooden taps) and enemies (growls), all panned and faster or louder as you get closer.
- An exploration scanner: hold the mod button and move the right stick to go through exits, waypoints, rooms, NPCs, enemies, loot and more, nearest first, with distance and direction. Mod
  button and Cross starts a beacon that leads you there through ground you have already explored. When a quest lies
  beyond what you have explored, the scanner names the best way toward it, as a sighted player plans one on the minimap.
- Automatic speech for the things a sighted player sees at a glance: life and mana when they drop, potion charges, gold
  you pick up, level ups and new points, quest updates, zone and era names, the names of NPCs and players you walk up
  to, boss and elite life, dialogue and subtitles, notifications and minion orders.
- The season's Rage of Morditas event: the kills it needs before time runs out, kill counts, time warnings, the circle
  to stay in and the enemies left, the outcome, and a drip sound from the nearest monster each time the game draws its
  blood trails (also a scanner category the beacon can follow).
- Optionally, Diablo IV's low-life warning and heartbeat when your life drops under a chosen percent (40 by default;
  off by default, `Vitals.LowLifeSound`).

The basic flow: walk with the left stick and listen. The radar tells you about walls and openings. When you hear loot,
walk toward it; Cross picks up or interacts with the nearest thing, and the D-pad up/down chooses which nearby thing
Cross uses. Enemies growl as they come into sight; your abilities are on Square, Triangle, R1, L2 and R2, and the
game's controller targeting aims them (I play with the game's auto-targeting). Circle dodges, L1 drinks a potion, R3
opens a portal to town.

When you do not know where to go, hold the mod button and flick the right stick up or down to pick a category (exit,
waypoint, quest, unexplored room...), then left or right to step through it. Each entry says its name, how far it is in
steps and one of eight screen directions. Mod button and Cross locks the beacon on it; follow the pings. The scanner
learns places as you see them and remembers them for all your characters, the way you would remember a map you have
played. When the walkable way is not the straight line, the entry gives the route length and the way to head first;
with `Exploration.RouteLegs` above 0 it reads the route's straight stretches instead ("down 40 steps, then right 60
steps, going up, then up 30 steps").

When there is no known route to an entry, typically a quest in ground you have not explored yet, the scanner says which
edge of the explored map leads toward it: "Quest, 190 steps, up right, no known route. Best of 3 ways: unexplored room
4, 30 steps by route, head left; from there, 90 steps, up". It ranks the ways by the walk to that edge plus the
straight line from there to the target, which is what the minimap shows; it does not know what lies in the unexplored
part, so a way can turn out to be a dead end. The next category, "ways to …", lists every way, best first; Cross on one
of them starts the beacon toward the quest by that way. Locking the quest itself takes the best way. The beacon keeps
leading on as new ground opens, says "Dead end. Next way: …" when the ground it led into went nowhere new, and "Known
route to …" once the explored map reaches the target.

The game assumes you know what you are doing, so a few things are worth knowing:

- Each class picks a mastery partway through the campaign. That choice screen is read, and so are the passive and
  skill trees.
- The scanner's "last death" category leads to where you last died; there is no corpse to pick up.
- The controller menu (touchpad on PlayStation, View on Xbox) opens a wheel with the panels: inventory, skills,
  passives, map, forge and the rest. The wheel is read as you move the right stick.
- Holding the mod button alone plays a click and pauses the game's actions on the other buttons, so Square and Cross do
  what the mod says instead of casting or interacting. Let go and they work again.
- The right stick on its own still gives your minions orders, and the mod says them ("Minions: attack X").
- The screen readers' keys (Ctrl, Shift, Alt, Insert, Caps Lock) do not throw the game out of controller mode, so you
  can silence speech without losing your place in a menu.
- Name fields (character name, usernames, account name and email) open the game's screen keyboard with Cross. While it is open you can type on
  your physical keyboard; Enter accepts and Escape leaves.
- For co-op both characters must be online, in the same realm and mode (Normal or Hard), and neither can be on Solo
  Loot. Your username for invitations is read in the Social panel. Careful: on the character creation screen, pressing
  Normal or Hard always switches to the other mode.
- Last Epoch has a lot of systems. The game's own guide (in the game menu, read by the mod) and online build guides
  are your friends.

## Controls

The game's own bindings must stay at their defaults. The mod reads the standard controller layout and does not follow
remapped buttons.

PlayStation names are used below. On an Xbox pad: Cross is A, Circle is B, Square is X, Triangle is Y, L1/R1 are LB/RB,
L2/R2 are LT/RT, Options is Menu and the touchpad is View. "Mod button" means Create on PlayStation pads and L3 on
everything else.

### Menus

| Button | Description |
|---|---|
| D-pad or left stick | Move the focus. Grids (skills, passives, backpack, merchants) say the row, column or branch when you enter it, then "N of M"; they do not wrap |
| Cross | Activate |
| Circle | Back / close |
| Right stick up | Details of the focused thing: item tooltip, skill or passive node, quest, class, setting description. Return the stick to neutral before repeating |
| Options | Game menu |

### The game's buttons in the world

| Button | Description |
|---|---|
| Left stick | Move |
| Cross | Interact / pick up the nearest thing |
| D-pad up / down | Choose which nearby object Cross uses |
| Square, Triangle, R1, L2, R2 | Abilities 1 to 5 |
| Circle | Dodge |
| L1 | Potion |
| R3 | Town portal |
| L3 | Overlay map (PlayStation pads only; on other pads it is the mod button) |
| D-pad left | Minion AI on/off |
| D-pad right | Dungeon ability |
| Right stick | Minion orders (spoken) |
| Touchpad (View on Xbox) | Controller menu wheel |
| Options | Game menu |

### The mod button (hold it)

These are the defaults; every command here can be rebound in the Controls group of the settings menu (see "Rebinding commands").

| Button | Description |
|---|---|
| Right stick up / down | Previous / next scanner category (says the category and its nearest entry) |
| Right stick left / right | Previous / next entry in the category, nearest first |
| Cross | Start the beacon toward the selected entry; again cancels it. It pings along a route through ground you have explored, faster as you get closer. With no explored route it leads by the best way toward the target, and refuses only when no way leaves the explored ground |
| Square | Life, mana, the Rage of Morditas status during that event, level and experience percent, potion charges and debuffs |
| Triangle | Gold, unspent passive points, skills that can take a point, and the zone |
| Circle | Repeat the selected scanner entry with its current distance and direction; while a route trace is guiding you, the route's current stretch with the steps left |
| R2 | Guide to the selected entry by route trace: speaks the route stretch by stretch with a countdown to each turn, and no pings; again cancels. On the entry Cross already locked, it switches that guidance to the trace |
| R1 | Next minion: its name and life percent, or the count on a group card; after a 10-second pause it starts again at the first |
| L1 | Open or close the settings menu (L3 + L1 also works on every pad) |

The scanner categories, in order: blood trail (only during the Rage of Morditas hunt), exit, portal, waypoint, unexplored room, room, quest, NPC, player, last death, stash,
enemy (everything on screen), treasure (chests), shrine, object (levers, notes, the forge and other things you can use),
breakable (barrels, crates and pots) and item (loot on the ground). Rooms are the game's minimap rooms: "room N" once you have been inside, "unexplored room
N" when you have seen it but not entered; "unexplored area N" is ground no minimap room covers, where the
explored map ends. A target on another floor says "on a higher level" or "on a lower level".
After an entry with no known route, a "ways to …" category follows its own category.

### Inventory, merchants and the forge

| Button | Description |
|---|---|
| D-pad | Left and right go to the previous and next item ("N of M" moves by one); up and down move along the column. Items say their available actions with the button first |
| Right stick up | Full item tooltip |
| L3 (hold) | Compare with what you have equipped: the equipped item, the differences and changed lines |
| R3 | Explanations of the item's modifiers; L3 then R3 adds the ranges |
| Right, from the equipment's right column | Equipped idols (top row: the altar; second row: the idol grid) |

The inventory and every merchant say your gold when they open and after a purchase or sale. Merchants read prices for
buying, selling and buying back. The forge opens from the controller menu wheel; the focus starts on the inventory:
Square sends an item to the forge, L2 goes into the forge and R2 goes back to the inventory. Forge actions read the
affix, its tier and your shards; right stick up adds the preview and forging potential, or why you cannot forge.

### Skills and passives

- The Skills panel is a grid: the bar slots, the base class and each mastery are rows. Square carries the highlighted
  skill into the slot you choose.
- A skill's tree is a grid by branch. Up from the tree's root reaches Specialise and Respec. Each node says what it
  requires; right stick up gives the route from the start of its branch and what it leads to. Spending or removing
  points, and unspent points, are spoken. A specialised skill's tree says its level and the percent to the next one.
- Right stick up on a skill or passive node also reads the explanations of its status effects and keywords (the
  game's "more information" tooltip); holding R3 reads that tooltip too.
- Passive trees go by column: each column says the points it needs, and you can only leave the grid from the first
  column. The mastery banner above them is a list: up and down move through the trees, Cross opens one.
- The character sheet reads your level, life, mana and attributes when it opens. Right stick up and down move through
  its sections as laid out on screen: main stats, resistances, additional defences, then the open tab's stats in
  groups; each section says its place ("2 of 9").

### World map

- Square hides or shows the quests. With the quests hidden, D-pad up and down walk everything the map shows, region by
  region, like a list: places (locked ones and ones without a waypoint too), dungeons, factions and rifts. Each says its
  level, whether you are here, whether it is locked and its quests. Cross travels.
- L1 / R1 change era, with its name. Triangle goes back to where you are.
- The first quest entry, Knowledge of Orobyss, reads your epoch mastery progress.

### Keyboard

These are the defaults; every one can be changed in the Controls group of the settings menu (see "Rebinding commands").

| Key | Description |
|---|---|
| R | Life, mana, level and experience, potions and debuffs |
| Ctrl+G | Gold, passive points, skills and the zone |
| Ctrl+L | Level and progress |
| Ctrl+M | Next minion's life |
| Ctrl+Numpad 8 / 2 | Previous / next scanner category |
| Ctrl+Numpad 4 / 6 | Previous / next scanner entry |
| Ctrl+Numpad 5 | Repeat the selected scanner entry, or the route's current stretch while tracing |
| Ctrl+Numpad 0 | Guide to the selected entry by route trace; again cancels |
| Ctrl+B | Start or cancel the beacon |
| Ctrl+F1 | Open or close the settings menu |

### Settings menu

Every mod option, with a glossary of the mod's sounds. It opens anywhere, from the main menu to gameplay, with L1 while
Create or L3 is held (Ctrl+F1 on the keyboard); the same chord closes it. Both chords can be changed (see "Rebinding commands"). While it is open the game gets no input but
keeps running, so open it somewhere safe. Changes are saved at once.

| Button | Keyboard | Description |
|---|---|---|
| D-pad or left stick up / down | Up / Down | Previous / next entry (hold to repeat) |
| D-pad or left stick left / right | Left / Right | Lower / raise the value |
| Cross | Enter | Toggle, open a page, or play the sound |
| Circle | Escape | Back; on the first page, close |
| Triangle | Delete | Restore the default |
| Square | P | Play the entry's sound |
| Right stick up | I | What the option does, its default and its range |
| Options | | Close |

The first page has six sections: **Sounds**, **Exploration**, **Announcements**, **Menus and screens**, **Controls** and **General**.
Sounds starts with the master volume, then one page per kind of sound (wall radar, wall tones, objects, enemies, NPCs,
beacon, low life). Each of those pages has its volume, its repeat speed where the sound repeats, its other options, and
then "Listen" entries: Cross plays the sound. The object sounds page also has **Volume of each object** and **Sound
distances** (how far each kind of object carries; 0 follows the object distance).

### Rebinding commands

The **Controls** group has a **Controller** page and a **Keyboard** page. Each lists every mod command (the settings menu
itself, the scanner's category and entry moves, repeat, beacon lock, route trace, and the life and mana, gold, level and
minion reports) with its current button or key, or "unbound". The tables above are the defaults.

- Cross (Enter on the keyboard) on a command says to press the new input and waits five seconds. Press the button, or
  the key with any Ctrl, Shift and Alt you want held, and it is bound. Escape, the mod button or the timeout cancels.
  On the Controller page, face buttons, shoulders, triggers, the D-pad, the right stick directions, R3 and Start can be
  bound; the right stick directions only work while the right stick scanner is on.
- Square (P on the keyboard) clears the binding; Triangle (Delete) restores the default.
- A chord already used by another command on the same device moves to the one you are binding, and the menu says which
  command is now unbound.
- The mod button (Create on PlayStation pads, L3 on others by default) cannot be bound, because the commands are chords
  with it and the game's own buttons are paused under it. On other pads Back or View is never bindable either, and L3
  becomes bindable only when "L3 as the mod button" is off.
- The keyboard shortcut for the settings menu can be changed but never cleared, and no other command can take it, so
  the menu always stays reachable.

Bindings are saved in the `[Controller bindings]` and `[Keyboard bindings]` sections of `LeAccess.cfg`, one entry per
command, with the value `default`, `none`, a pad position such as `FaceSouth` or `RightStickUp`, or a key chord such as
`Ctrl+B`. The old `Vitals.ReportKey`, `Vitals.ReportWithControllerView`, `Mod menu.OpenKey` and
`Mod menu.ControllerShortcut` options no longer exist; their values are carried into the new entries the first time
you start the game.

## Configuration

Every option is in the settings menu (see above). They are stored in `BepInEx/config/LeAccess.cfg`, created on the first
launch; edit that file only with the game closed. The most useful ones:

| Section | Option | What it does |
|---|---|---|
| Localization | `Language` | `auto` follows the game's text language; or force `en`, `es`, `fr`, `de`, `pt`, `pl`, `ru`, `ko`, `zh` or `ja` |
| Exploration | `LeftStickOnOtherPads` | L3 as the mod button on non-PlayStation pads (default on) |
| Exploration | `RouteLegs` | How many stretches of a detour the scanner reads (default 4; 0 reads only the first heading) |
| Audio | `MasterVolume` | Volume of every mod sound (speech is not affected) |
| World object sound volumes / ranges | One key per kind (`Gold`, `Rune`, `Shrine`, `ZoneExit`...) | Each object sound's own volume (0-200%) and distance (0 follows `LoopRange`) |
| Reactive radar | `Enabled`, `Volume`, `WallBump`, `WallBumpVolume`, `MuteFootstepsAtWalls` | The wall radar, the wall bump and quiet footsteps against a wall |
| Navigation audio | `ContinuousWallSonar`, `SonarVolume` | Wall tones (off by default) and their volume |
| Enemy cues | `Enabled`, `Bosses`, `Elites`, `Ordinary`, `Volume`, `BossVolume`, `EliteVolume`, `OrdinaryVolume`, `RepeatSpeed` | Enemy sounds. `RepeatSpeed` (percent, 50 to 300, default 100) makes the pulses repeat faster or slower; the same option exists for objects, NPCs and the beacon |
| World object sounds | `Enabled`, `Volume`, `Loops`, `LoopRange`, `RepeatSpeed` | Loot, objects, portals, exits |
| NPC sounds | `Enabled`, `AnnounceNames`, `Volume`, `RepeatSpeed` | NPC taps and names |
| Vitals | `AutomaticAnnouncements`, `AnnounceLifeChanges`, `AnnounceManaChanges`, `LifeFirst`, `LifeStep`, `LifeEvery10Below`, `LifeEvery5Below`, `LifeEvery1Below`, the same four for `Mana`, `LifeMinimumChange`, `ManaMinimumChange`, `LowLifeSound`, `LowLifeBelow`, `LowLifeVolume`, `AnnouncePotionCharges`, `AnnounceGoldPickups` | Automatic life, mana, potion and gold speech. Life and mana speak every `Step` percent (1, 5, 10 or 25), then every 10, 5 and 1 percent below the chosen percents (0 = never); the defaults are 75, 50, 40, 30, 20, 10, 5, 4, 3, 2, 1 for life and the same down to 10 for mana. `LifeFirst` (default on) lets life cut any other speech and keeps other speech from cutting it. The minimum-change options hold a band back until the value has moved that many percent (critical life and empty mana always speak). `LowLifeSound` (off) plays Diablo IV's low-life warning under `LowLifeBelow` percent (40) and its heartbeat while life stays there |
| Landmarks | `AnnounceShrineEffects` | Say a shrine's name and effect after you use it |
| Combat feedback | `AnnounceBossLife`, `AnnounceEliteLife`, `AnnounceNearestEnemy` | Boss, elite and nearest-enemy speech |
| Quests | `AutomaticUpdates` | Quest progress speech |
| Dialogue | `SpeakNpcLines` | NPC lines, barks and cinematic subtitles (default on). Turn it off if you play in English and hear the voices; lines the game does not voice are silenced too |
| Menus | `AnnouncePositions` | "3 of 8" in lists and grids (default on) |
| Updates | `CheckAtStartup` | Say at startup when a newer LeAccess release exists (default on) |
| Tooltips | `ReadKeywordExplanations` | Status-effect and keyword explanations (the "more information" tooltip) in skill and passive details (default on) |
| Character sheet | `ReadSummaryOnOpen` | Level, life, mana and attributes read when the character sheet opens (default on) |
| Exploration beacon | `TownFullyExplored`, `RepeatSpeed`, `TraceBeaconGuidance`, `TraceSpeechLead`, `TraceCountdownBeeps`, `TraceCountdownDistance`, `TraceCountdownVolume` | In towns the beacon routes to any NPC or the stash without walking there first (default on); their places also count as seen and no rooms are listed as unexplored. `TraceBeaconGuidance` (default off) also speaks the route one stretch at a time, with the countdown, while Cross guides you (R2 guidance always does); `TraceSpeechLead` is how many steps before a corner it does (default 0, at the corner). While tracing, up to three rising beeps (`TraceCountdownBeeps`, 0 to 3, default 3; 0 is off) count down the last steps (`TraceCountdownDistance`, 1 to 30, default 9) to each turn at their own `TraceCountdownVolume` (0 to 200, default 100), independent of the beacon's `Volume` |

## Language

The mod's own speech follows the game's text language, and changes when you change it in the game's settings: English,
Spanish, French, German, Brazilian Portuguese, Polish, Russian, Korean, Simplified Chinese and Japanese. Game text
(items, skills, quests) is always the game's own. The Spanish texts are the ones I check by ear; the others use the
game's own terms where possible but have not been reviewed by native speakers, so they may sound odd. Corrections are welcome: the texts are in
`BepInEx/plugins/LeAccess/Translations/`.

## Reporting bugs

Open an issue on GitHub or post in the forum thread. Say what you were doing, and attach `BepInEx/LogOutput.log` from
after you closed the game. Read the log before sharing it: it can contain your user name or folder paths. Never share
saves, account folders or tokens.

## Known limitations

- Some screens and elements are still not read. Tell me which.
- Attack telegraphs and other purely visual warnings (ground effects about to explode, for instance) are not conveyed.
- Character lines that are audio-only have no text to read.
- Place descriptions are partial: many areas name their sections and buildings, but not every room or street.
- The radar is good, not perfect. Odd walls, slopes and big objects sometimes give a wrong knock or a missing breath.
- Other screen readers than NVDA are untested.

# Development

LeAccess is a BepInEx 6 IL2CPP plugin (Unity 6000.4.8f1, IL2CPP metadata 39). Durable engineering rules are in
[PRINCIPLES.md](PRINCIPLES.md); current state and next steps in [STATUS.md](STATUS.md); the archived
session diary and handoffs in [reference/history/](reference/history/README.md).

## Requirements

- A local Last Epoch installation with generated interop assemblies.
- BepInEx **6.0.0-be.788**, IL2CPP Windows x64, Il2CppInterop **1.5.3**. Setup and interop generation:
  [Steam port notes](reference/steam-port.md).
- A .NET SDK that builds `net6.0`.
- The speech dependencies in `references/tolk/` (not in the repository): `TolkDotNet.dll`, `Tolk.dll` and
  `nvdaControllerClient64.dll`. The shared policy targets [PRISM](https://github.com/ethindp/prism); this revision still
  uses the centralized Tolk adapter, and the move to PRISM is outstanding.

Game assemblies, decompiled game code, third-party DLLs and build outputs are not in the repository.

## ❤️ Support this project

I'm a blind developer from Brazil. I build these accessibility mods so that blind players can enjoy games that were never designed for us. Every mod takes many hours of reverse engineering, testing, and fixing things after each game update.

If this mod is useful to you, you can support my work with a one-time tip on Ko-fi. There's no subscription and no obligation; any amount helps me keep the mods updated and make new ones.

**[Support me on Ko-fi](https://ko-fi.com/alibueno)**

- **Español:** si este mod te resulta útil, puedes apoyarme con una donación única en [Ko-fi](https://ko-fi.com/alibueno), sin suscripción.
- **Português:** se este mod é útil para você, pode me apoiar com uma doação única no [Ko-fi](https://ko-fi.com/alibueno), sem assinatura.

## Building

You need Windows, the [.NET SDK](https://dotnet.microsoft.com/download) (8 or newer; the plugin targets net6.0, and
the tests also need the .NET 6 runtime) and a Last Epoch install.

One-time setup:

1. Install a LeAccess release into the game as described above. It includes BepInEx and the Tolk speech DLLs.
2. Launch the game once, so BepInEx generates `BepInEx/interop/`. Do this again after every game update.
3. From the repository root, run `./tools/setup.ps1`. It finds the game in your Steam libraries (or takes
   `-GameDir "..."`), writes the gitignored `LeAccess.local.props` with that path, and copies Tolk into
   `references/tolk/`.

Then, with the game closed:

```powershell
dotnet build LeAccess/LeAccess.csproj
```

This deploys the plugin and its dependencies to `BepInEx/plugins/LeAccess/` and the `LeAccess.InteropRepair` preloader
(which repairs a Unity 6.4 generated-type issue) to `BepInEx/patchers/LeAccess.InteropRepair/`. To compile without
deploying (for example while the game is running), add `-p:SkipPluginDeployment=true`. To build against a different
install for one command, pass `-p:GameDir="..."`; a `GameDir` environment variable also works.

## Tests

Standalone test projects under [tests/](tests/) cover state tracking, focus ownership, visibility, formatting,
navigation geometry, localization and announcement order without the game. Run them all, or a subset by name:

```powershell
./tools/run_tests.ps1
./tools/run_tests.ps1 -Filter Exploration
```

A single project runs with `dotnet run --project tests/LeAccess.ExplorationInput.Tests -p:SkipPluginDeployment=true`.

The [native hook audit](tests/LeAccess.PatchSafety.Tests/) checks hooks against the installed game's interop, so it
needs fresh interop for the current game version; skip it with `-SkipPatchSafety`. Host tests prove the
tested logic, not what is heard in a running game. The optional Python map-extraction tools use UnityPy and Shapely
with local game assets; see [map section data](reference/map-section-data.md).

## Test package

`tools/build_test_package.ps1` builds the player ZIP from the pinned official BepInEx archive, the plugin, the repair
preloader, the translations, the Spanish `Leeme-LeAccess.txt`, the licenses and a SHA-256 manifest. It contains no
game files, saves or personal configuration. The BepInEx archive is downloaded into `references/bepinex/` on first use
and checked against its pinned SHA-256. `tests/BuildTestPackage.Tests.ps1` checks the package after a build. See
[test packaging](reference/test-package.md).

## Credits

Some sounds were taken from Diablo IV. They are placeholders that I plan to replace; several of them (gold, potions,
tomes, portals, waypoints, exits and shrines) already use Last Epoch's own sounds. The optional low-life warning and
heartbeat are Diablo IV's own.

Third-party components and their licenses are listed in
[THIRD-PARTY-NOTICES.txt](packaging/test-package/THIRD-PARTY-NOTICES.txt).
