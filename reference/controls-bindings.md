# Controls bindings

Stage 2 of the input redesign (issue 16). Every mod command, the settings menu chord and the vitals key included, can be
rebound on the controller and on the keyboard, cleared, or reset to its default. Stage 1 moved the chords into one
command table; stage 3 will redesign the keyboard defaults. The defaults here are unchanged from stage 1 except two:
the vitals key is a bare R (as before, now in the table) and the settings menu chord is the first row.

## Where it lives

- Pure files, no Unity, Rewired or BepInEx types (`LeAccess/Accessibility/Controls/`, namespace
  `LeAccess.Accessibility.Controls`; not `Input`, which would shadow `UnityEngine.Input`): `CommandBindings`
  (`ModCommand`, `PadInput`, `PadFrame`, `CommandTable.Default`, `ResolvePad` giving a `PadResolution`), `ModCommands`
  (`Bindable` page order, `Id` snake_case), `BindingText` (config grammar), `BindingSet` (store, load, assign,
  `LegacyBindings.Migrate`), `PadCapture` (which input a capture takes), `ChordNames` (speech names).
- Unity and BepInEx side: `ModBindings` (config entries, the live `ModBindings.Set`, parsed key codes) and
  `PadTemplateReader` (reads a pad's inputs, own mod button, trigger and button element ids).
- Menu side: `ModMenu/BindingItem.cs` (`BindingItem`, `ControlsPages`); capture state lives in `ModMenu`.

## Config

`LeAccess.cfg` has `[Controller bindings]` and `[Keyboard bindings]`, one string per command named by the enum
(`ModMenu`, `Vitals`, `Lock`, `Gold`, `RepeatEntry`, `TraceLock`, `Minions`, `Status`, `CategoryPrevious`,
`CategoryNext`, `EntryPrevious`, `EntryNext`). A value is `default`, `none`, a pad position (`FaceSouth`,
`RightStickUp`, ...; names by position, not vendor label) or a key chord (`Ctrl+B`, `R`, `Ctrl+Shift+Keypad5`; Unity
`KeyCode` names, modifiers Ctrl, Shift, Alt in that order, matched exactly). Parsing is case-insensitive. Capturing
always writes the explicit chord; Triangle writes `default`, so entries left alone follow future default changes.

Bad values are fixed at load only and never written back: an unparsable value counts as default and is logged once; a
pad value naming an excluded input (below) counts as unbound and is logged once; two commands on one device with the
same chord resolve explicit over default-derived, then table order, and the loser is unbound at run time (logged). The
keyboard `ModMenu` entry that ends up none is reset to its default.

## Rules

- Assigning a chord that another command holds on the same device moves it: the previous holder gets `none` and the
  item speaks `controls.moved`.
- The menu's last way in: the keyboard `ModMenu` binding can be changed but never cleared to none, and no other
  command can take its chord (`BindingOutcome.Refused`, speech `controls.refused_last`). The controller one may be none.
- Pad inputs that are the mod button on some pad cannot be bound, whichever pad is being captured: Back (Create on
  PlayStation pads, the mod button there always) never, L3 (`LeftStickPress`) while `Exploration/LeftStickOnOtherPads`
  is on, which is the default. L3 becomes bindable when that option is off. Pressing one during capture cancels, as the
  mod button does. This keeps a binding from ever sitting on the pad's own modifier (`PadCapture.IsExcluded`).
  `ModBindings.UseModifierOption` hands the option to the set when `ExplorationInput` binds it. Start is allowed;
  R3 is allowed though no default uses it.
- The extra L3 modifier of the settings menu chord on pads where Create is the mod button (DualSense L3+L1) applies only
  while no command is bound to L3, and L3 is cleared from the frame when it is the modifier, so it is never both the
  modifier and a chord input (`MenuChordRule`). A lone L3 click never opens the menu.
- Changing `Exploration/LeftStickOnOtherPads` applies at once: `ModBindings` re-resolves the bindings on
  `SettingChanged`, so a stored L3 binding goes inactive when the option turns on and returns when it turns off.
- After a capture ends (bound, cancelled or timed out) the menu ignores its commands until the keys and pad inputs it
  reads are released, for at most two seconds (`MenuReleaseGate`), so the bound D-pad direction or arrow does not move
  the cursor and cut off the confirmation.
- A pad's own mod button is never reported as a command press (`ExplorationInput` clears it from the frame).
- Right-stick directions need `Exploration/ControllerScanner` on, as the scanner did.
- The game's own buttons are held back under the mod button as before: every button element, and now both trigger axes
  (L2 joins R2). A trigger whose element the template does not give cannot be held back; a command on it says
  `controls.unavailable` with its label instead of running, once per press, with one warning per pad in the log.
- The settings menu chord's button is held back separately while any chord modifier is held, even outside gameplay
  (`MenuChordGuard`); a right-stick direction there cannot be held back.

## Capture

Cross (or Enter, Space) on a binding says `controls.press_button` or `controls.press_key` and waits up to 5 seconds.
Pad capture takes the first pressed input in the order face buttons (south, east, west, north), L1, R1, L2, R2, D-pad,
right-stick directions, R3, L3, Start, Back; it sweeps every pad's template inside the menu's own path while the game's
maps are off (templates read hardware regardless of maps, see [mod-menu.md](mod-menu.md)). Key capture takes any key
below the mouse buttons with the held Ctrl, Shift and Alt, except Escape, the modifier keys, Insert and CapsLock.
Escape, a mod button press or the timeout cancels (`menu.capture_cancelled`). While capturing, the open/close chord is
ignored. Square or P clears, Triangle or Delete restores the default.

## Speech

A binding item reads the command label and its chord or "unbound". Pad names follow the first connected pad's family:
PlayStation (Cross, L1, Create, Options, L3) or Xbox (A, Left Shoulder, View, Menu, Left Stick Button); no pad means
PlayStation names. Keys read as "Ctrl + Numpad 5" (`controls.key.*`). Speech elsewhere that used to name fixed buttons
(`exploration.scanner.no_selection`, the beacon trace guidance description) is worded neutrally.

## Migration

The old `[Vitals] ReportKey` and `ReportWithControllerView` and `[Mod menu] ControllerShortcut` and `OpenKey` options
are bound once, copied into the new entries only where those are still `default` (a ReportKey other than R becomes the
keyboard Vitals key, None means none; an OpenKey other than F1 becomes Ctrl plus that key, and None keeps the default
because the keyboard menu key cannot be none; a false controller flag makes that pad binding none), then removed from
the file (`ModBindings.Migrate`; they remain in `ModMenuCatalog.Retired` for the catalog audit).

## Tests

`tests/LeAccess.ExplorationInput.Tests` (table, resolution, text grammar, `BindingSet`, migration, `PadCapture`),
`tests/LeAccess.ModMenu.Tests` (pages, item speech, capture replies, text keys), `tests/LeAccess.VitalsInput.Tests`.
Unverified live: pad capture on each pad family, trigger bindings on a pad without a trigger element, and the chord guard
on a trigger.
