# LeAccess - Last Epoch Accessibility Mod

BepInEx 6 IL2CPP plugin that makes Last Epoch playable with a screen reader: menu and tooltip reading, notifications,
character creation, inventory, skills, passives, the forge, quests, dialogue, and audio cues for navigation and combat.

Read these first:

- [PRINCIPLES.md](PRINCIPLES.md): engineering, accessibility, testing and documentation rules for this repository.
- [STATUS.md](STATUS.md): current feature status, known issues and next steps.
- [reference/](reference/): one document per feature or investigation, with the API evidence behind it. Older
  session handoffs are in [reference/history/](reference/history/).
- [reference/steam-port.md](reference/steam-port.md): the current game build, loader versions, interop generation and
  runtime limits.

> **Shared accessibility playbook (optional):** the original author keeps a shared playbook for their accessibility mods
> at `D:\code\modding projects`, outside this repository. It holds the master `PRINCIPLES.md` and a `reference/` library:
> PRISM integration, audio navigation, UI specs and per-engine screen-reader transport. Read it if it exists on your
> machine. Contributing doesn't require it; `PRINCIPLES.md` here is its copy of the ground rules.

> **No agent memory:** never write to an agent's auto-memory or any other memory outside this repository (Claude Code
> auto-memory, Codex memories, Antigravity Knowledge, Gemini `save_memory`, ChatGPT memory). Record every discovery,
> preference and decision in the repository's docs (`STATUS.md`, `reference/`) so every contributor and tool sees them.

> **Any agent:** this file is the single source of truth for every coding agent; `CLAUDE.md` only imports it. Keep no
> parallel `GEMINI.md` or other copy. `PRINCIPLES.md` §11 *Working context and token efficiency* applies to you. Its
> references to `CLAUDE.md` §12 and `reference/token-efficiency/` (model tiers, subagents, settings) are Claude tooling
> in the shared playbook above; apply their intent with your own tool: delegate bulk reading (decompiled dumps, logs,
> broad sweeps) to a cheaper sub-agent if you have one, keep the main context to decisions and evidence, and read
> `/clear` as "start a fresh session".

## Building and testing

Build and test instructions, including how to point the build at your own game folder and how to compile without
deploying while the game runs, are in the README's [Building](README.md#building) and [Tests](README.md#tests)
sections. In short: `dotnet build LeAccess/LeAccess.csproj` from the repository root builds and deploys the plugin, and
each project under `tests/` is a console program run with `dotnet run --project tests/<Project>`.

Compile after every change. Run the test projects that cover what you touched, and run the patch safety audit
([tests/LeAccess.PatchSafety.Tests](tests/LeAccess.PatchSafety.Tests/)) after adding or changing any Harmony patch;
it needs a local game installation with generated interop.

## Repository map

- `LeAccess/`: the plugin project.
  - `Plugin.cs`: entry point. Binds configuration, initializes speech, applies all Harmony patches with one
    `PatchAll`, initializes each feature, and adds the `MenuAccessibility` MonoBehaviour.
  - `Accessibility/MenuAccessibility.cs`: the per-frame driver. Its `LateUpdate` polls every feature that cannot rely
    on a game hook.
  - `Accessibility/ScreenReader.cs`: the single speech sink. All output goes through `ScreenReader.Speak` and its
    `TrySpeak*` variants; never call the speech library directly.
  - `Accessibility/Patches/`: Harmony patches, grouped by feature. Patches stay thin and hand off to feature code.
  - `Accessibility/<Feature>/`: one folder per feature area. `Announcements/` holds generic focus and menu reading
    (`ElementAnnouncer`, `TextDetector`, `TextClassifier`), `ScreenContent/` reads modal windows and generic screens,
    `Audio/` holds the NAudio synthesizers and mixers, `Exploration/`, `Navigation/`, `MapSections/`, `Landmarks/` and
    `WorldCues/` cover moving through the world, and the rest are named for the game screen or system they cover.
  - `Accessibility/Utils/`: text cleaning (`TextUtils`) and small shared helpers.
  - `I18n/`: the mod's own speech text (`ModText`), game-language following (`GameLocale`) and list positions.
  - `Translations/`: one JSON catalog per language for every mod-owned speech key. See
    [reference/localization.md](reference/localization.md).
  - `MapSections/`: extracted map-section data shipped with the plugin. See
    [reference/map-section-data.md](reference/map-section-data.md).
  - `Sounds/`: bundled audio cues, with provenance in `Sounds/provenance.json`.
- `LeAccess.InteropRepair/`: a BepInEx preloader patcher that repairs a generated-type issue in the Unity interop.
- `tests/`: standalone console test projects, one per area, plus shared stubs and `LocalizationSources.props`.
- `tools/`: test-package build script and Python map-extraction and audio-import tools.
- `packaging/`: player-package files (Spanish readme, third-party notices, licenses).
- `references/`: local third-party DLLs needed to build (for example `references/tolk/`); their contents are not in
  the repository.
- `reference/`: feature documentation and investigation notes.

## Conventions

- Speech text owned by the mod goes through `ModText.Get`/`ModText.Format` with a key in every catalog under
  `LeAccess/Translations/`. Text the game already shows (names, labels, descriptions) is read from the game, not
  translated by the mod.
- Keep logic that can run without the game in files with no game or Unity dependencies. Test projects compile those
  source files directly (`<Compile Include="../../LeAccess/...">`), so a game type in such a file breaks its tests.
- Tests build expected speech from `ModText` keys, never from translated literals, so they hold in every language.
- Announce state changes, not unchanged state every frame. Feature readers track what they last said.
- Navigation and combat aids work passively, through sound and speech, while the player plays. Manual queries are
  extras on top, not the primary way to get the information.
- No backups of plugin files or configs; git is the history.
- Source stays lean. Durable explanations go in `reference/`, and a class may point there with a one-line
  `<remarks>See reference/....md</remarks>`.
- Speech is currently a Tolk adapter behind `ScreenReader`. PRINCIPLES.md names PRISM as the target backend; that
  migration has not happened yet, so do not add a second speech path in the meantime.

## Game code

Decompiled game code is not in the repository. To look up a type or member, decompile the BepInEx interop assemblies
(`BepInEx/interop/` in your game folder after first launch; the game UI lives mainly in `LE.dll` and
`LE.UI.Controls.dll`) or the game itself with a tool such as ILSpy. The interop wrappers give signatures and fields,
not method bodies. Verify every hook and member against the current build before relying on it; notes from earlier
game builds can be stale.

## IL2CPP rules

- Cast interop objects with `.TryCast<T>()`; a C# cast does not see the IL2CPP runtime type.
- Compare IL2CPP objects by `.Pointer` (or `GetInstanceID()` for Unity objects), not by reference.
- A wrapper can outlive its native object. Check liveness with `NavigationObjectLifetime.IsAlive` (null,
  `WasCollected`, then Unity's null check) before touching a Unity object you did not just fetch.
- Never call `FindObjectOfType` or similar global searches every frame. Cache the result and re-find only when the
  cached object is no longer alive.
- Never call an interop *generic* method with an `out` or `ref` of a non-blittable IL2CPP struct (for example
  `ConcurrentDictionary<string, FriendStatus>.TryGetValue`). The wrapper reserves a pointer-sized slot, the struct
  overruns it and the game hard-crashes. Use `ContainsKey` plus the indexer, which returns the value boxed. Enums and
  primitives are fine. [Evidence](reference/nearby-player-names.md#crash-when-a-friend-is-nearby-2026-10-12)
- All patches are applied by one `PatchAll` in `Plugin.Load`. One patch whose target is missing throws there, and the
  rest of the plugin never initializes. Check that the target exists in the current interop before adding a patch.
- Patch a method on the type that declares it. `ListNavigable` does not declare `HandleSubmitInput` (it only
  inherits it), so a patch aimed at `ListNavigable` does not hook its submits.
- Do not patch a method whose native body is shared with other methods, or one that passes a bare
  `Il2CppObjectBase` through its signature. The patch safety audit rejects both.
- Unity's `Selectable` has no `OnSubmit`. Submit goes through the game's navigables, so patch the specific
  navigable's `HandleSubmitInput` (existing patches cover `VerticalNavigable`, `SkillsPanelManager`,
  `PassiveTreeNavigable`, `MapPanel` and `EpochMasteryUI`).

## Key game types

These are the types most features build on, as LeAccess uses them today. Feature-specific types are documented in
the matching `reference/` file.

- `NavigationManager.currentlySelected`: the active navigable (an `INavigable`). Most readers start here.
- `PrioritizedNavigable.ActiveSelectable`: the focused control of the common navigable base class. Many screens move
  focus without firing a cursor hook, so readers poll this.
- `VerticalNavigable`: menu lists, with `selectables` and `currentlySelectedIdx`. Its `HandleSubmitInput` is patched
  for settings submits.
- `ListNavigable`: lists with `_selectableChildren` and `_lastSelectedIndex`. The character-creation class carousel is
  one, and it moves without the focus cursor, so `ClassCarouselHandler` polls it.
- `ControllerFocusCursor.Show`: the visual focus highlight; patched to announce focus moves where it fires.
- `UIPanel.Open` / `UIPanel.Close`: panel open and close announcements.
- `EpochInputManager.instance`: input state. `IsControllerActive` and the `InputActions` enum identify controls and
  their bindings.
- `InfoForTooltip.tooltipInfo`: `nameText` and `mainText` give a control's label and description; the first layer of
  generic menu reading.
- `ControllerNotification.ShowNotification` and `UIQuickNotificationText.Show`: popup notifications and quick hints,
  both patched and read by `NotificationAnnouncer`.
- `ChatToggleField.IsActive`: a chat-settings toggle that is not a Unity `Toggle`; its setter is patched.
- Character creation: `CharacterSelect` owns the screen, `CharacterCreationSelection.characterContext` separates new
  from existing characters, `CharacterClassID` identifies classes, and `MasteryPanel` (`masteryButtonTMPs`),
  `MasteryButton` (`classDescription`, `classDescriptionLocalizationKey`, `isMasteryClass`, `passiveBonuses`) and
  `MasteryButtonTooltip.masteryName` supply mastery names and descriptions. See
  [reference/creation-menu-reading.md](reference/creation-menu-reading.md).

Generic focus reading is `ElementAnnouncer.BuildAnnouncementText`. Feature readers (crafting, social, market, panels
and so on) get first claim on a control; anything left falls through layers: `InfoForTooltip`, then `TextDetector`
searches of the control's own option container, its parents, and finally a cleaned GameObject name.
`TextClassifier` sorts found text into label, value and description. Add a specialized reader rather than another
generic heuristic when a screen reads wrong. Audits of what reads well are in
[reference/menu-reading-audit.md](reference/menu-reading-audit.md) and
[reference/settings-reading.md](reference/settings-reading.md); speech timing and ownership are in
[reference/announcement-lifecycle.md](reference/announcement-lifecycle.md).

## Repository

https://github.com/Ali-Bueno/LeAccess
