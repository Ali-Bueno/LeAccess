# Exploration mode (proposal, 2026-10-03)

Status: implemented 2026-10-03 (sections below); unexplored areas added 2026-10-04 and
replaced the same day by the full D2R category set ([D2R categories](#d2r-categories-2026-10-04)). Requested by the user after
learning that Last Epoch gives sighted players no route line to quests (only the
minimap icon and its edge arrow, see
[automatic orientation](automatic-orientation.md#live-report-silent-for-a-whole-session-2026-10-03-2118-log)).
The user's rule: do not compute help the game does not give sighted players;
build an exploration mode like the D2R mod's instead.

Built on this: the [route trace](route-trace.md) follows the beacon's route and starts from scanner entries, so changes
to the scanner's entries, the seen rule or the beacon's routing affect it too.

## What the D2R mod (the author's unreleased Diablo 2 mod) does (`D:\code\c++\diablo 2 access project\d2r-access`)

There is no separate mode toggle: "exploration" is the default fairness policy of
the right-stick scanner plus the beacon (`docs/entity-scan.md`, `docs/beacon.md`,
`docs/decisions.md`). "Full assistance" is opt-in.

- Scanner: right stick up/down picks a category (empty ones skipped, name spoken),
  left/right steps through its entries nearest first: name, straight-line distance
  in steps (`esES.h` "%d pasos", `EntityRadar::DistancePhrase`) and one of eight
  screen directions ("arriba y a la izquierda", `Radar::ScreenSector`). Both describe
  the direct line to the target, not the walking route.
- Categories: exits, portals, waypoints, NPCs, stash, shrines, other objects, quest
  objects, unexplored rooms, enemies (live only), players, corpses. Loot and
  ordinary chests excluded (they have their own loops).
- Discovered only: drawn on the automap, stood in, or seen in range and line of
  sight. Found places persist per map. First discovery speaks "new exit/place" with
  a one-shot sound.
- Beacon: L3 locks the last spoken entry (same entry again cancels, another entry
  retargets). After 600 ms a 620 Hz ping repeats, 160-1200 ms by remaining route,
  panned toward the next route leg, aimed ahead to turn corners early. Routes only
  through explored ground ("helps you return, not discover"); otherwise refused.
  Arrival releases the lock. Silent but kept in menus/dialogue.
- Lessons: R3 was bound by the game, so the lock moved to L3; diagonal radar rays
  were an "overload of cues" and were reverted; an automatic beacon to the nearest
  frontier was rejected as too close to routed navigation; the mod's own
  visited/seen memory proved more reliable than the native automap.

## Last Epoch input facts

- The game uses Rewired through `EpochInputManager` (`rewiredPlayer`); action ids in
  `EpochInputManager.InputActions` (Ability1-5, UsePotion 8, UsePortal 9,
  DodgeRoll 192, Map 14, QuestLog 41...). Bindings live in serialized Rewired user
  data, not on disk; `%USERPROFILE%\AppData\LocalLow\Eleventh Hour Games\Last Epoch\`
  holds no binding file.
- Verified gameplay bindings (DualSense, Rewired `Default` map, live log 22:41,
  layout Default): L1 potion; Square/Triangle/R1/L2/R2 abilities 1-5; Cross
  interact; Circle dodge; Options main menu; **L3 overlay map; R3 portal;
  D-pad up/down "Keybased Item Selection" (choose the nearby object to pick up);
  D-pad left minion AI toggle; D-pad right dungeon ability**; left stick movement.
  Touchpad opens the controller menu wheel (`FixedUiInputs`, right stick navigates
  it). **Create (Share) has no action in any map.** The right stick has no
  `Default` action, only `ControllerMenuH/V` (wheel) and `VirtualMouseH/V`.
- Other maps (`SkillsMenu`, `InventoryMenu`, `WorldMap`, `ItemToolTip`,
  `VirtualKeyboard`...) reuse the same buttons inside their panels; in the world map
  the D-pad steps quests.
- The right stick aims: `ControllerTargeting.RightStickTarget`,
  `RightStickHitTarget(Vector3)`, `GetMostViableTarget(..., rightStickInput)`.
- Mod controller reads today (read-only, game still receives them): right stick up
  flick (`MenuDetailInput.cs:26`, menu details and F7 enemy scan), right stick down
  flick (`MenuDetailInput.cs:27`, F6 orientation), Back/View (`VitalsInput.cs:41`,
  vitals report). Reads use the Rewired gamepad template, so custom remaps are not seen.

## Proposed Last Epoch mapping (awaiting the user)

- The D-pad, L3 and R3 are all bound in gameplay, and the mod only reads input (the
  game still receives it), so they cannot host the scanner.
- Scanner on the right stick as in D2R (up/down category, left/right entry), only in
  gameplay. It replaces today's F6/F7 flicks. Cost: `ControllerTargeting` reads the
  stick for manual aim, so a flick during a fight may nudge aim; the user to confirm
  whether the right stick visibly aims in practice.
- Lock/cancel beacon on **Create (Share)**, the only button with no game action.
  Keyboard equivalents as in D2R.
- Categories: exits, waypoints, portals, NPCs/merchants, stash, shrines
  (`ShrinesManager.allShrines`), quest markers, enemies, players. Quest markers may
  be listed with straight-line distance and direction even when unexplored, because
  the minimap shows them to sighted players; they must not require the minimap to be
  shown.
- Discovered: the mod's own visited/seen memory, or currently on the native minimap.
- Beacon: open question for the user: straight bearing only (like the minimap
  arrow), or D2R's route through explored ground only.
- Existing route-computing guidance (automatic orientation, F6) conflicts with the
  rule and would be turned off by default or removed.

## Controller binding log (installed 2026-10-03)

`Diagnostics/ControllerBindingLog.cs`, config `[Diagnostics] ControllerInputLog`
(default **false** since the research run; the first build used `ControllerBindingLog`,
default true, which is now an unused cfg key). Read-only; no hooks.

- On first sight of a joystick: `[Controller bindings]` lines with each Rewired map
  (category, layout, enabled) and every element → action (`name (descriptiveName)`).
- When the set of enabled maps changes: `[Controller bindings] enabled maps
  (gameplay|menu): ...`, showing which categories are live in each context.
- On every button press, and every axis crossing 0.5 (sticks, triggers):
  `[Controller press] <element> (gameplay|menu): mapped=[actions in enabled maps]
  fired=[actions whose GetButtonDown is true this frame]`.

Research run done (22:41 log): results above. Limitation: in menus the press lines
showed the `Default` map's elements disabled, yet no "enabled maps (menu)" line was
logged; the once-per-second map summary missed that change. Not investigated.

## User decisions (2026-10-03, after the binding run)

- Scanner on the right stick: accepted. The user plays with auto-targeting, so
  right-stick aim is not a concern for them.
- Create (Share) held = a mod menu. While held: Square = life/mana report, Cross =
  start guidance toward the target currently selected in the scanner.
- Today Create alone already gives the vitals report: on the DualSense it is the
  Rewired gamepad template's `back` (log 22:41: the report at line 578 is the same
  frame as the Create press), which `VitalsInput` reads.
- The user's concern: Xbox pads have only View/Menu, and View probably opens the
  game's controller wheel (the DualSense touchpad does). Unverified: needs the
  binding log run with an Xbox pad. Xbox Series pads have a Share button; Xbox One
  pads do not. The modifier should be configurable.

Technical consequence: the mod only reads input, so Square would also cast ability 1
and Cross would interact. While the modifier is held the mod must switch off those
buttons' game bindings and restore them on release, focus loss, scene change,
errors and cleanup (restore only after the buttons are released, to avoid a cast).
Compile-checked against the installed interop: `ActionElementMap.enabled`,
`ControllerMap.enabled` and `MapHelper.SetMapsEnabled` are settable; no hook needed.
Not yet tried live.

## Implementation design (2026-10-03)

User answers: suppression while Create is held is accepted; the right stick drives
the scanner only in gameplay (never with the controller wheel or any menu open,
where it keeps reading tooltips); automatic orientation, F6 and F7 are removed
(`5a494a4`); the beacon routes only through explored ground, as in D2R.
Other pads (8BitDo Ultimate 2C, Xbox One) have only Start/Select, so the modifier
must be configurable later; this first version targets the DualSense.

Code lives in `LeAccess/Accessibility/Exploration/`.

- `ExplorationInput` (input): one command per frame from the right stick
  (edge-triggered flick from neutral, dominant axis: up/down = previous/next
  category, left/right = previous/next entry), from keyboard Ctrl+Numpad 8/2/4/6 and
  Ctrl+B, and from the held modifier (Rewired template `back`, Create on the
  DualSense): Square = vitals, Cross = lock. While the modifier is held in gameplay,
  every enabled Button-type `ActionElementMap` of the player's joysticks is
  disabled; each one is re-enabled after the modifier is released and its own
  button is up, and all of them immediately on leaving gameplay, errors or
  cleanup. Only maps the mod disabled are re-enabled. Axes stay enabled, so the
  player can keep moving.
- `ExplorationCatalog` / `ExplorationProbe` (scanner): categories with entries,
  nearest first; a category step speaks its name and nearest entry; an entry step
  speaks name, distance in steps (1 step = the character's body width) and one of
  eight screen directions (`GuidanceGeometry.Direction`). Places are listed once
  seen (within a seen range with NavMesh line of sight, remembered per fixed-layout
  scene); quest markers and the encounter return arrow are listed when the game
  shows them (minimap visibility not required); enemies are live only.
- `ExplorationBeacon` (beacon): Create+Cross locks the selected entry, again cancels,
  another entry retargets. It keeps an explored-cell map (cells seen with NavMesh
  line of sight) and routes only through it (A* with NavMesh-checked edges);
  otherwise it refuses. A D2R-style ping (about 620 Hz, 80 ms) repeats 0.16-1.2 s
  by remaining route, panned toward a look-ahead point; arrival speaks and releases;
  a route lost for 3 s releases.

## Implemented first version (2026-10-03, not yet heard)

Files in `LeAccess/Accessibility/Exploration/`: `ExplorationInput` + `ExplorationInputLogic`
(input and suppression ledger), `CommandBindings` (the command table), `ExplorationCatalog`, `ExplorationProbe`,
`ExplorationSeenMemory` (scanner), `ExploredMap` + `ExploredMapRouting` + `ExploredMemory`
(explored cells, A*), `BeaconState`, `BeaconCueSynthesizer`, `BeaconAudio`,
`NavMeshWalkability`, `ExplorationBeacon` (beacon), `ExplorationAccessibility` (service,
run before vitals in `MenuAccessibility.LateUpdate`). Tests: `LeAccess.ExplorationCatalog.Tests`
(30), `LeAccess.ExplorationInput.Tests` (27), `LeAccess.Exploration.Tests` (133),
`LeAccess.VitalsInput.Tests` (28).

- Categories: objectives (tracked quest markers read without requiring the minimap to be
  shown, `GuidanceTargetReader.TryRead(..., requireMinimapVisible: false)`, plus the
  Morditas return arrow), exits (zone/dungeon transitions), travel (waypoints, portals),
  characters (NPCs, with service role), services (stash, forge, non-NPC merchants), enemies
  (living hostiles within `ControllerTargetingParadigm._SkillTargetMaxDistance`). Chests,
  loot and signposts are left to their own sounds.
- Seen: a place enters the list once within `[Exploration] SeenRange` (20) with NavMesh
  line of sight; off-mesh places (doors, exits) within half that. Remembered per
  fixed-layout scene for the game session (not saved to disk yet).
- Speech: category step "Salidas, 2. Salida hacia X, 12 pasos, arriba a la izquierda";
  entry step "Name, N pasos, direction"; "aquí" within one step. 1 paso = body width.
- Beacon tuning (from the beacon implementation): 2-unit cells, explore radius
  `[Exploration beacon] ExploreRadius` default 20 (raised from 8 so places seen from
  afar can be routed to), 0.4 s route refresh, reroute after 2 units off path or target
  moved, 4-unit look-ahead, pings 0.16-1.2 s saturating at 30 units of route, first ping
  0.6 s after locking, route lost after 3 s, minimum arrival 1.5, A* cap 6000 expansions.
  Ping recipe 620 Hz / 80 ms / 0.15 peak / rear x0.94 from d2r-access `beacon_audio.cpp`.
  Lock "Guiando hacia X, recto/rodeando", refusal "No hay una ruta por zonas exploradas
  hacia X", arrival, route lost, target lost; same entry again cancels, another retargets
  (a refused retarget keeps the old lock).
- Live checks: Create+Square/Cross never cast or interact, and buttons always come back
  (`[Exploration input] game button bindings paused/restored` log lines); quest markers
  with the minimap hidden (`[Exploration] ... objectives=` status every 10 s); floor checks
  on a bridge (`unverified_floors` in the beacon status); performance of the 20 Hz map ticks.
- Not done yet: configurable modifier for pads without Create (8BitDo 2C, Xbox One), saving
  explored ground and seen places to disk, "new place discovered" speech, shrines.

The exploration chords live in one ordered, Rewired- and Unity-free command table (`CommandBindings.cs`, `CommandTable.Default`). Each row binds a command to a pad input (named by position, such as `FaceSouth`) and a keyboard chord (a Unity `KeyCode` name plus exact modifiers). Table order is the precedence: keyboard still beats pad, pad chords still need the mod button held, and the first row whose chord fired wins. `ExplorationInput` reads the hardware into a `PadFrame` of fired inputs (R2 crossing half travel and right-stick flicks are edges like button presses; an R2 on a pad whose trigger element is unknown is flagged unguarded and gives `TraceLockUnavailable`) and the table resolves it. The Vitals key and the mod-menu chord stay outside the table. The controls are unchanged.

## Saved exploration

- Shared by every character, offline and online (2026-10-13; a sighted veteran knows the campaign maps):
  `<BepInEx config>/LeAccess/Exploration/shared.bin` holds the explored ground and the seen places (exits, waypoints,
  stash, NPCs, visited minimap rooms `room|...`). The character key (`offline-<name>-<classId>`, `online-` when
  `GameplayEnvironment.IsOnlineClient`; Unicode letters kept, invalid characters and spaces `_`) is still needed to
  know a character is present (no name, no persistence) and names the one per-character file,
  `<key>.deaths.bin`, which holds only the last death place (`death|...`): that is the character's own, so it is
  not shared.
- Migration (`ExplorationShared.MergeLegacy`): when `shared.bin` is missing (or corrupt and set aside), the first
  load merges every old `<key>.bin` in the folder: points are deduplicated through `ExploredMap.Import` (same
  column and floor collapse; capped at 100000 per scope), keys are united (50000 per scope), scopes capped at 4096,
  old death keys are dropped. A corrupt old file is renamed `.corrupt` and skipped. The old files stay in place
  untouched; they are never read again except that a character without a `.deaths.bin` takes its death place from
  its own old file. The merged result is saved at the next 30 s tick.
- Format (`ExplorationStore`, little endian): `LEXP`, int32 version (1); explored scopes: int32 count, each
  ushort-prefixed UTF-8 scope (`scene|variant`), int32 point count, x/y/z float32; seen scopes: int32 count, each
  scope (scene name), int32 key count, ushort-prefixed keys. Reading rejects the whole file on bad magic/version,
  counts over the caps (4096 scopes, 100000 points, 50000 keys per scope), non-finite floats, truncation or trailing
  bytes; a rejected file is renamed `.corrupt` and ignored.
- Cadence (`ExplorationPersistence.Update`, from `ExplorationAccessibility.Refresh`): load the shared file on first
  sight of a character (and that character's death place; a switch saves, swaps only the death place and keeps
  the shared memories); save when dirty every 30 s, on a scene
  session change and on `Cleanup`. Writes go to `.tmp`, then replace the file.
- Imported cells carry no links: `ExploredMap.Import` makes no NavMesh calls and routing proves each uncached edge
  when the search reaches it (bounded by `MaxExpansions` x 8 per search).
- Not saved: procedural scopes (regenerated), the locked target, catalog selection. Plugin `Unload` is the only
  `Cleanup` path, so a game exit relies on the 30 s save.

### Online saving (2026-10-07, co-op log 16:16)

Report: "online, maps do not count as explored after passing through them".

- In-session memory is fine: `visited_rooms` grows with movement (Z62 2 -> 42, line 6107 onward) and a re-entered
  scene keeps its rooms (Z52 `remembered=47` at line 4658, 49 at 5770).
- Nothing persisted: the 16154-line log has no `[Exploration saved]` line at all, no `Exploration persistence` warning,
  and the config folder holds only `offline-fiona-4.bin` (2026-10-05). Every first entry starts at 2-8 remembered
  places (lines 687, 1337). The save/load path is silent while `CurrentKey()` is null, so the key was null online
  although `getPlayerData()` was non-null (quests spoke, line 3668). The online character is `yarkidius` (line 551);
  the likely gap is a blank `CharacterData.CharacterName`/class online (not provable from the log).
- Fix (`ExplorationKey`, `ExplorationPersistence.CurrentKey`): online, the name falls back from `CharacterData` to
  `CharacterDataTracker.getCharacterName()`, then `LocalPlayerInfoProvider.getCharacterName()`, then the account
  `UserIdentity.Username` of the local rig (`online-account-<name>`); a missing class drops from the key
  (`online-<name>`). Offline keys are unchanged. Online, one `[Exploration saved] online identity key=... data=...
  name=... class=... account=...` line is logged whenever the key changes, so the next log shows which source worked.
- Not changed: the beacon refuses party members, NPCs and the death place whose route crosses unexplored ground
  (lines 7611, 9178, 14657) by design (explored ground only).
- To check in game: a `[Exploration saved] saved key=online-...` line within 30 s of walking, the file under
  `BepInEx/config/LeAccess/Exploration/`, and `loaded key=` plus a high `remembered=` on the next launch.

## Live report fixes (2026-10-04, first listening session, 23:54 log)

The user confirmed the scanner, Create menu and beacon work offline. Fixes:

- Guardiana Leena was never listed although the user walked up and talked to her
  (`[NPC name]` named her; the scanner's status stayed `unseen=5`). The landmark status
  (`candidate=1566276`, `active=15`) proves her listener is in the active scene, so the
  cause is the seen test: her position never passed the NavMesh line-of-sight check (on a
  platform, behind a counter or off the mesh; exact geometry unknown). Places within the
  game's own interaction range (capped at 10 units) or 6 units now count as seen without
  line of sight. The scanner also accepts listeners from any loaded scene, like the NPC
  probe (consistency, not the cause). The status line now names up to six places not yet
  seen (`not_yet_seen=[...]`).
- The stash ("Alijo", twice) was listed under characters: it passes the NPC test. Stash,
  forge and waypoints are now classified before the NPC test.
- Exploration is saved per character (section above); `MenuAccessibility.OnApplicationQuit`
  also flushes, since closing the game skips `Plugin.Unload`.
- Online characters: the code paths use the online player visuals and the player's own
  NavMesh agent like the radar, but nothing has been heard online yet. `origin=False` in the
  `[Exploration]` status would mean no walkable mesh for line of sight and routing.

## Unexplored areas (2026-10-04)

User report (2026-10-04, 00:46 log): in Z62 the quest marker "Escapa de la cámara de los
guardianes" stayed 190-260 steps away, the beacon refused it (`no explored route`, 403 cells)
and nothing listed new ground "like the unexplored rooms in Diablo 2". Port of the D2R
*unexplored room* category (`d2r-access docs/entity-scan.md`, `docs/decisions.md` 2026-09-24):
only the edge of the known map is listed, nothing inside is revealed, the beacon may enter it.

**Rooms: the game's minimap persistence volumes.** `MinimapVolumesManager.volumes` holds one
`MinimapVolume` (`SphereCollider col`, `hasBeenTriggered`) per room; `Statuses` (bool per volume,
same order) is what the game saves with the character (`MinimapVolumesSaving`, packed into a
ulong, 64 slots). Bundle survey of build 25690669 (scratch scripts, not kept): 185 of 360 scenes
have exactly one manager plus volumes, the other 175 (Z12 and, presumably, procedural maps)
have none. Z62 has 61 volumes, Z32 43, Z42 55, Z52 62; most scenes have at most 64, but WE505 has
74 and C2S10 157 (how those are saved is unknown). Volumes are all named
`MinimapPersistenceVolume` under `MinimapVolumesHolder`, so identity is the array index. Z62 radii
are 8.0-21.3 (median 14.9), centres 8-19 apart, spheres overlapping in a chain along the paths.
All colliders are serialized with `m_IsTrigger=False`; whether `Start` turns them into triggers is
unknown, so the mod does not rely on the game's flags alone.

- `MinimapRoomReader`: finds the manager with `FindAnyObjectByType` at most every 5 s while
  absent, reads centre (`TransformPoint(center)`) and radius (`radius` x largest lossy scale)
  once per scene session, statuses and `hasBeenTriggered` on every scanner refresh.
- A room is **visited** when the game marks it, or once the player stands inside its sphere;
  the latter is remembered with the seen places (`room|<version>.<count>|<index>`, saved per
  character). A room is **listed** when not visited and at least one explored cell lies inside
  its sphere (the player has seen some of its ground). Position is the sphere centre (it may sit
  inside scenery; it gives direction and distance), arrival radius the sphere radius.

**Frontier, for scenes without rooms** (`ExploredFrontier.cs`). Each explored cell checks its eight
neighbour columns: walkable on the same floor, unexplored, a straight step away, and opening onto
an unseen region of at least 6 cells (breadth-first over unexplored walkable columns, verdict
kept), so a pocket behind a crate is not listed. Checks run newest cell first within 24 NavMesh
queries per beacon tick (a region search may add up to 48), in every scene since 2026-10-19 ([ground no room covers](#ground-no-room-covers-2026-10-19));
saved cells are checked again after loading. Links are grouped into 8x8-cell areas per floor,
anchored at the edge nearest the group's middle; key `frontier:x,z,floor`, arrival 2 cells.

**Scanner and beacon.** First shipped as *Zonas sin explorar* / "Zona explorada"; the same day these
became D2R's *sala inexplorada N* and *sala N* ([D2R categories](#d2r-categories-2026-10-04)). A locked
unexplored room is reached on entering it ("Has llegado a sala inexplorada N", with the room cue); a
frontier area when its edge is seen or reached. The radar marks opening cues toward a listed area
([unexplored mark](navigation-radar.md#latency-and-the-unexplored-mark-2026-10-04)).

**Evidence and limits.** 338 exploration checks (corridor edge moving ahead, pillar pocket not
listed, doorway, budget and backlog, saved maps, rooms visited/listed/layout change) and 45
catalog checks. Not heard in game. Live checks: the `[Exploration]` status line now has
`unexplored= source=rooms|frontier rooms= visited_rooms= frontier_pending=`; confirm
`source=rooms rooms=61` in Z62 and `source=frontier` in Z12 or a dungeon; whether `Statuses`
already marks rooms entered before this version (`visited_rooms` right after loading); that
listed rooms point along real paths; the frontier's cost in a large saved map.

## D2R categories (2026-10-04)

The user, after the first version: "I want the same categories as the D2R radar; I asked you to
implement the exploration mode as it is there and you did it halfway." Sources:
`d2r-access src/entity_radar.h` (`Category`), `src/map_survey.cpp` (`CategoryOrder`),
`src/map_survey_service.cpp` (speech), `src/native_entities.cpp` (`ObjectCategory`),
`src/terrain_service.cpp` (`RememberPlaces`), `docs/entity-scan.md`, `docs/exploration.md`.

**Order and Last Epoch sources** (`ExplorationClassifier`, `ExplorationProbe`):

| D2R | Spoken | Last Epoch |
|---|---|---|
| BloodTrail (LeAccess) | rastro de sangre | where the Rage of Morditas hunt's blood trails point, "rastro de sangre N", only during the hunt ([details](rage-of-morditas.md#blood-trails)) |
| Exit | salida | zone and dungeon transitions ("Salida hacia X"), same-scene transitions, echo continuations |
| Portal | portal | portals (`PortalVisualController`) |
| Waypoint | punto de viaje | `service.waypoint` |
| UnexploredRoom | sala inexplorada | minimap rooms glimpsed, never entered, "sala inexplorada N"; frontier areas where a scene has no rooms |
| Room | sala | minimap rooms entered or revealed by the game, "sala N" (N = volume index + 1) |
| Quest | misión | quest markers and the encounter arrow the game shows |
| Npc | PNJ | relay/`NPCInteraction`, or a name tooltip plus conversation on an actor body |
| Player | jugador | every other player (`NearbyPlayerProbe.TryReadAll`), in sight or not, online only; entry "username, character name, Nivel N" (name and level only when known) |
| LastDeath (D2R Corpse) | última muerte | "donde moriste": where the player last stood alive before dying in this scene; only a destination, Last Epoch leaves no corpse to pick up (renamed from "cadáver" 2026-10-08 at the user's request) |
| Stash | alijo | `service.stash` |
| Enemy | enemigo | live hostiles on screen (camera viewport, as a sighted player sees them) or within skill-targeting range (2026-10-08; before only targeting range, so the category was usually absent while exploring) |
| Treasure | tesoro | chest identities of the world sounds (`WorldCueIdentityReader`), until opened |
| Shrine | santuario | listeners under `ShrinesManager.GetAllShrineObjects()` (refreshed every 5 s) |
| Interactable | mecanismo | everything else with a name: notes and journals (name tooltip and conversation, no actor), the forge and other non-NPC services, levers, signposts |
| Item | objeto | ground items the loot filter doesn't hide, gold, potions and experience and favor tomes, in sight or within their world sound's range (2026-12-16) |

The catalogue's old numbers stay in the saved keys (exits 1, waypoints 2, NPCs 3, stash 4), so seen places
survive the change; new categories are appended. Lore notes were listed as characters before.

**Speech.** A category step says the category name, then its nearest entry ("salida. Salida hacia X, 12
pasos, arriba y a la izquierda"); counts are not spoken. Empty category: "aquí no hay X"; nothing at all:
"aquí no hay nada". Diagonals read "arriba y a la derecha" as in D2R.

**What is remembered** (D2R `MapSurvey::Fixed`): exits, waypoints, the stash, NPC names, visited rooms and the
death place are saved per character and scene; portals, chests, shrines, objects and items only for the game
session (`ExplorationSeenMemory.Persistent`).

**New places** (`TerrainService::RememberPlaces`): the first sighting of an exit says "El radar ha registrado
una salida nueva: X" (destination name), a waypoint or the stash "... un lugar nuevo: X", queued, with the
discovery chime once per refresh. The exit back to the scene the player came from is the way back, not a
find. `[Exploration] Discoveries` turns both off.

**Room sounds** (`docs/exploration.md` "Supplied exploration sounds"): the whole D2R recordings, re-imported
with `tools/import_audio.py` settings (`Loops/unexplored_room.wav` 1.04 s, `inside_unexplored_room.wav`
0.93 s, `discovery.wav` 2.85 s). The nearest unvisited room (not the one the player is in) loops from its
nearest point within `[World object sounds] LoopRange`, with that volume, on its own output
("Exploration rooms"); entering an unvisited room plays the entry cue once (never on the first pass after
loading, never again on return), and is the beacon's arrival sound for such a room. Menus and dialogue
silence both. `[Exploration] RoomSounds`.

**Not ported:** D2R's full-assistance mode, the reach filter (Ctrl+U), quest-object finds (Last Epoch has no
readable quest-source flag on interactables), following another player through unexplored ground, and
corpses (none exist). Rooms come only from minimap volumes; frontier scenes have no room sounds, as D2R's open
levels have none.

**Evidence.** Exploration 357 and catalog 45 checks (order, speech composed from the test's own templates,
category walk, key compatibility, room numbering/entry/baseline, nearest room point and pan, persistence
filter, death replacement). Nothing heard in game. Status line fields: `quests players items death unexplored
source rooms visited_rooms frontier_pending`; log lines `[Exploration] El radar ha registrado ...`,
`entered unexplored room N`, `death place x,z`.

## Elevation blind spot (2026-10-08, End of Time report)

Scanner distance and direction are horizontal only (`ExplorationCatalog.Describe`), so a target on
another floor sounds close. Fin de los Tiempos: Elder Gaspar stands at Y 16.89 (`EoT.unity`
`SceneObjects/Gameplay/0.9.1 Mastery Adjustments/Elder Gaspar`, x -22.66 z 67.58) on the central hex
platform, right above the Forgotten Knight (Y 1.2, x -24.84 z 58.46). The scanner said "Anciano Gaspar,
7 pasos, arriba" while the user stood under him, and the beacon correctly refused (upper floor unexplored).
The default-agent NavMesh (`sceneassets_EoT_unity.bundle`, 9 tiles, 407 polygons, decoded with the
`tools/map_section_navmesh.py` layout plus neighbour links) is one connected component: the way up is the
east stairs north from about x -18 z 78, a ramp west along z ~101 to x -38, south to the upper island
(x -43 z 87, Y 16.7), then east and south across to Gaspar. The user had climbed the first flight and
turned back because the marker was behind; found Gaspar later the same day. Open: say when a target is on another floor
(|dY| >= `ExploredMap.LevelHeight`); awaiting the user.

## Arrival and the way back (2026-10-08)

User report: after the cinematic from A90 the radar in B10 found only the map exits. Log
`BepInEx/LogOutput.log` of 2026-10-08 (line numbers) and a survey of `scene_B10_unity.bundle`
(scratch UnityPy script, not kept):

- **No stuck registry or gate.** First B10 status (30698): `places=0 unseen=4 quests=0 enemies=0
  rooms=56 visited_rooms=0`; the scanner answered "aquí no hay nada" four times, so it ran. World sounds
  `registry=0/0/6/0` after loading has the shape of B20's normal arrival (`0/0/8/0`, 31880); the
  `39/27/5/0` at 30694 is A90's last scan logged during the load. Loot grew later from kills (a party
  member joined at 20:22:03). `[NearestEnemy] living` counts every registered living foe anywhere; the
  scanner reads the same `HostileRegistry` limited to the screen or skill reach, and no enemy came into
  range before 30926. The `Map places` floor lines are one-shot diagnostics of the place-name probe
  (5 in B10, as elsewhere), not the scanner.
- **The arrival area is bare.** The player spawns at `Transitions Folder/A90/TransitionExitWIP/from ( zone )`,
  the ordinary arrival from A90 (the cinematic changes nothing). The 56 minimap volumes start 87 m away
  (first entered at x 18, z 74: `entered unexplored room 30`, 31375); the waypoint is ~106 m away, the
  other exits' arrival points ~98 m and ~276 m. The only quest marker (`Pulse ControllerFindWelryn`,
  "Encuentra la ciudad de Welryn", ~294 m) waits for its objective: the quest log still read "Llega a la
  superficie a través del Bosque Guarecido" at 30836, the marker appeared at 30922.
- **The way back missed the seen test.** The A90 exit's listener is 10.5 m (flat) from the spawn and
  below it: beyond its 9 m interaction range and the 10 m off-mesh limit, without NavMesh line of sight
  from the spawn. It was listed only after the player moved.

**Fix.** `ExplorationArrival` keeps the first position of each scene session; an exit to the scene the
player came from, within `SeenRange` of that arrival point, counts as seen (still not a find). An
arrival far from that exit (a waypoint) reveals nothing.

**Diagnostics.** The `[Exploration]` status is logged on the first refresh of each scene session and
adds `room_gap=` (distance to the nearest minimap room the player is not in), `came_from=` and each
unseen place's flat distance (`not_yet_seen=[Punto de viaje 106m; ...]`).

**Evidence and limits.** `LeAccess.Exploration.Tests` 383 checks (15 arrival checks with the B10
geometry). Not heard in game. Unverified: what advances the B10 objective (no quest trigger near the
path in the bundle; possibly a server event); the new status fields in a live log; the bundle-to-runtime
height offset (spawn y -0.9 in the bundle, 6.16 at runtime), so the survey used flat distances only.

## Generated caves (2026-10-09)

User report: a rift (fisura) in Túnel abandonado (`B1S30`) led to a cave where the scanner listed only the hunter
NPC and one room. Log 2026-10-09 21:51-21:53: the cave is `PCG_Cave`, the Primal Hunt nest of a rift beast
(`LE.Gameplay.PrimalHunt.CaveManager`), loaded additively while `B1S30` stays loaded (only its `Visuals`/`Gameplay`
are switched off). On arrival the player is in the cave lobby with Skarven (`HunterState.Lobby`); the beast room,
eggs and `CaveTreasureChest` lie deeper in the generated cave.

- **Rooms of the other scene.** `MinimapRoomReader` took the first `MinimapVolumesManager` loaded anywhere: in the
  cave it read the tunnel's 63 volumes (`rooms=63 visited_rooms=0 room_gap=1434`) and offered "sala inexplorada 32,
  1844 pasos". It now searches the active scene's roots only; a scene without a manager uses the frontier.
- **Places of the other scene.** The scanner's listener pass skips listeners outside the active scene (the tunnel
  listed the cave's chest at 1541 m, the cave the tunnel's Nemesis at 1447 m, as unseen).
- **Untagged transitions.** The tunnel's cave entrance and the cave's lobby exit have no `HoverTagOnMouseOver`
  (`[LandmarkStatus] candidate=…:no_tag:no_tag`, world cue `Interactable`), so nothing named them.
  `UntaggedTransitions` reads `UsePlayerSpawnInteraction.ToScene` (else `sceneName`; `CaveEntranceLogic` and
  `CaveExitLogic` use it) and, for `CaveLobbyExitInteraction`, `LevelUtility.TryGetLevel(scene).ParentScene`.
  The scanner lists them as exits ("Salida hacia Cueva", the lobby exit as the way back), the landmark
  announcement says the destination (status `untagged_destination:<scene>`), and world sounds use the exit loop.

**Evidence and limits.** `LeAccess.LandmarkProbe.Tests` 108, `LeAccess.WorldCues.Tests` 254 checks; plugin
builds against the installed interop. Unverified in game: that these interactions sit on or above their listener,
that `ToScene` is filled for the entrance, and the final exit after the beast.

## Controller remap (2026-10-08)

The scanner needs Create held: Create + right stick up/down = category, left/right = entry. Without Create the
right stick goes to the game, which uses it for minion commands ([details](minion-commands.md)). While Create is held
the mod clears `EpochInputManager.canControllerMinionCommand` each frame so the game does not also issue a command.
Keyboard unchanged. Earlier text above that says "right stick" for the scanner means Create + right stick.

## Targets on another level (2026-10-08)

The user confirmed the End of Time case above (Gaspar reached only with sighted help). Scanner entries now add "en un
nivel más alto/más bajo" when the target is at least one floor above or below: `ExplorationCatalog.LevelHeight` is the
baked NavMesh agent height (`NavMeshWalkability.LevelHeight`, the floor height the explored map already uses), set
before each scanner command; distance and direction stay horizontal. "Arriba" is not used for height because it already
means screen up. ExplorationCatalog 49 checks (the Gaspar geometry among them). Listening pending; a route to the
other level is still the user's to find.

## L3 as the mod button on non-PlayStation pads (2026-10-10)

User report: on pads with only Start and Select, Select (Rewired template `back`, the button the mod reads as Create)
opens the game's controller menu, so the scanner was unusable. On PlayStation pads the touchpad opens that menu and
Create has no action (binding run, 2026-10-03). The user chose L3 and asked that it apply only off the DualSense and
that L3 keep working in menus.

- Pad kind: the game's own `EpochInputManager.REWIRED_DUALSENSEGUID` / `REWIRED_DUALSHOCK4GUID` compared with
  Rewired `Joystick.hardwareTypeGuid` (`LeftStickModifier.IsPlayStation`). Both PlayStation pads keep `back`.
- Other pads read `IGamepadTemplate.leftStick.press` as the modifier (`ModifierChoice`, config
  `[Exploration] LeftStickOnOtherPads`, default true; false restores `back`).
- The L3 press would toggle `InputActions.OverlayMap` (38, purely visual). While gameplay owns input (the existing
  gate: `ControllerManager` on `DefaultMap`, no menu navigable), every enabled joystick `ActionElementMap` of those
  pads with that action id is disabled, recorded in a `BindingSuppression` ledger and restored on leaving gameplay,
  controller change, errors and cleanup. Menu maps (item comparison, forge) are never touched.
- Log: `[Exploration input] L3 is the mod button; overlay map bindings off in gameplay: N` (once per change).
  `N = 0` would mean the pad's layout has no overlay-map button binding.
- "Choose a destination" hint names L3 on those pads (`exploration.scanner.no_selection_l3`).
- Not verified with an Xbox pad; Steam Input presents PlayStation pads as XInput, which would make L3 the mod button.
ExplorationInput 49 checks, Localization 5720.

## 2026-10-10, user report: levels, towns, shrines, gold

- Level phrase: `ExplorationCatalog.Describe` now compares NavMesh-sampled ground of player and target (`Ground`, set from the beacon walkability), never raw heights. The quest target is the minimap icon, which floats above its floor, so every objective said "higher level". If either sample fails no level is claimed. Quest entries are also snapped to the sampled ground Y (`ExplorationProbe.OnGround`); the first one logs `[Exploration] quest marker icon_y=.. ground_y=.. offset=..`.
- Towns: `TownExplored` seeds the explored map from `NavMesh.CalculateTriangulation` (`NavMeshSeed` rasterizes walkable triangles onto map cells, 400 triangles per beacon tick, `MaxCells` respected) when `SceneList.IsTownZone(scene)`. Config `[Exploration beacon] TownFullyExplored` (default true). Log: `[Exploration beacon] town scene=.. seeding ..` then `seeded cells=..`. Seeded cells are saved with the other fixed-layout ground.
- Off-mesh goals (NPC or stash behind a counter): the route ends at an explored cell within max(arrival radius, one cell), since a cell centre can sit a cell from the walkable edge.
- On-screen listing: shrines, portals, exits, the stash and items are listed when the camera sees them (`ExplorationSight`, `BossLifeProbe.OnScreen`), besides the seen-range rule. Gold piles (`GroundGoldVisuals.all`) are Item entries named with the amount (`gold.pickup`), key `gold:{id}`.

## 2026-10-11, tester report: mod-button layout and breakables

- Layout while the mod button is held (Create; L3 on other pads): Square = life, mana, level and experience percent, potion charges, debuffs (one readout); Triangle = gold, unspent passive points, skills that can take a point, zone; Circle = repeat the selected scanner entry (`ExplorationCommand.RepeatEntry`, `ExplorationCatalog.RepeatSelected`: the same sentence as an entry step with fresh distance and direction, or `exploration.scanner.empty` when nothing is selected), or the route's current stretch while trace speech is active (`TraceGuide.Repeat`); R2 = guide to the selected entry by route trace, again cancels (`ExplorationCommand.TraceLock`, `TraceGuide.Decide`, see [route-trace.md](route-trace.md)); Cross = beacon lock. Keyboard: R = Square's readout, Ctrl+G = Triangle's, Ctrl+L = level and progress (unchanged `ProgressionState.StatusText`), Ctrl+Numpad 5 = repeat entry, Ctrl+Numpad 0 = trace lock (R2). The button-to-command map is `CommandTable.Default` (see below). Readouts: [vitals-api.md](vitals-api.md#2026-10-11-tester-report-life-and-mana-announcements-and-the-new-readouts).
- Breakables: scanner category "breakables" (`ExplorationCategory.Breakable = 15`, after objects and before items; listed on screen or when seen, like items; `exploration.category.breakable`). Source: the actors the game files under `Alignment.ID.Barrel` in `ActorManager.visuals` (online) or `.actors` (offline), the registry the hostile walk already uses, so there is no scene search and no new patch (`BreakableProbe`). A dead or invalid actor drops out; name = the game's display name (`NearestEnemyProbe.ReadName`/`ReadOfflineName`) else `exploration.breakable`. Other game members found and not used: `Barrel` (registers in `ItemCleanup.barrels`, arena-oriented), `JN3D_breakable.broken`, `TriggerBreakableOnDeath`.
- Log lines: `[Exploration] breakables: N (standing M)` when the count changes; `breakables=N` in the 10 s `[Exploration] scene=...` status.
- Unverified live: that crates and pots are also in the Barrel alignment group (if not, only barrels are listed and a second source such as `JN3D_breakable` is needed), their display names, and that broken props leave the group at once.

## Route-aware directions and reachable goals (2026-10-11, tester report)

Report: scanner readouts gave the straight line ("exit: 190 steps to the right" at Grael in the Burning Forest, where
the walkable way runs down, right and up), and the beacon delivered the player "above and behind" the Storerooms
entrance in the Fortress Walls (Z52), which is reachable only from below.

**Storerooms cause** (survey of `scene_Z52_unity.bundle` and `sceneassets_Z52_unity.bundle`, scratch scripts not kept).
The entrance listener (`Transitions Folder/TransitionExitWIP (2)/TransitionStandard/Logic`, path ID 37691) stands at
(26.45, -5.00, -21.98) with `interactionRange` 9 and `controllerTargetingUsePlayerY` 0, off the NavMesh: 2.0 m on the
map and 3.1 below the entrance pocket (Y -1.92, where the return spawn `from ( zone )` 236 stands), 1.84 m on the map and
9.1 below a plateau at Y 4.08 that is a ~75 m walk away (one connected mesh, no local link). The old code made an off-mesh
target its own goal, let any explored cell within the 9 m range end the route with no wall or floor test
(`ExploredMapRouting.Reaches`), and declared arrival on the same flat 9 m radius (`BeaconState.Tick`). From the plateau
the route ended on the plateau and arrival fired there. Of the 13 listeners in Z52 and Z22 this is the only one far
off the mesh vertically; the others are on it or within 1.7 m at the same height.

**Goal and arrival rule** (`ExploredGoal.cs`):
- Areas (minimap rooms, unexplored rooms, frontier edges; `ExplorationTarget.Area`): unchanged, reached on entering the radius.
- A point target on the mesh is its own goal. Off the mesh, the goal is its nearest walkable point in 3D within its
  range (`IWalkability.TrySampleWithin`): the Storerooms pocket at 3.7 m, not the plateau at 9.3 m. Nothing walkable within
  range keeps the old range-only rule (`goal=Unsampled`).
- A route ends at an explored cell on the goal's floor (|dY| below the agent height) within max(range, 2 cells) and in a
  clear NavMesh line to the goal; its last leg goes to the goal.
- Arrival needs the flat range as before and the target at hand: the player's sampled ground on the goal's floor with a
  clear NavMesh line to it (`BeaconState.AtHand`). Otherwise the lock stays and keeps pinging along the route.
- The explored-ground rule is kept: from the plateau with the pocket never seen, the beacon now refuses and the scanner
  says the route is unknown, instead of leading to the plateau.

**Scanner speech** (`ExplorationCatalog.DescribeEntry`, the one readout for category steps, entry steps and any repeat of
the current entry). Only the spoken entry is routed, with the beacon's router (`BeaconState.Measure`); entries are still
sorted by straight distance.
- A detour: "Exit, 260 steps by route, head down" (`exploration.route_steps_one/_many`, `exploration.route_heading`); the
  direction is toward the beacon's look-ahead point, 4 units along the route.
- A straight route (one leg, or the same steps and direction as the line) keeps "Exit, 12 steps, up".
- No explored route: the straight readout plus "no known route" (`exploration.entry_unrouted`).
- The level phrase follows as before. Until the beacon has resolved the scene's explored map, the old readout is spoken.

**Log lines** (`BepInEx/LogOutput.log`):
- `[Exploration] route name= straight= route=|route=none failure= direct= aim= goal=OnMesh|Approach|Area|Unsampled goal_at= goal_offset= goal_dy=`
  for each spoken entry (an identical repeat is dropped).
- `[Exploration beacon] locked ... goal=...` and `refused reason=... goal=...`.
- `[Exploration beacon] arrival held name= blocked=wall|other level|player off NavMesh distance=` once per reason while
  in range; `at hand ...` just before `released reason=arrived`.

**Evidence and limits.** Exploration 425 checks (a U-shaped corridor for the Burning Forest case: "head down" and the
beacon pans down; a Storerooms model: approach in the pocket, plateau refused, arrival held there and given in the
pocket; a same-floor wall: the route goes round, arrival waits), ExplorationCatalog 77. With the old flat goal rule the
wall test fails, without the approach point the Storerooms test fails. Unverified live: the runtime coordinates of the
Storerooms geometry (bundle values; see the B10 height offset above), whether the game's interaction there uses the
listener or the `to ( zone )` trigger (radius 7 at Y -2), whether arriving 9 m away in the pocket is close enough for
Cross, the cost of a scanner route on a large saved map (the same capped A* as a lock), and the wording in game.
Listeners flagged `controllerTargetingUsePlayerY` take the player's height (`ExplorationProbe`), so their approach is
sampled from the player's floor; none in Z52 or Z22 are flagged. Routes still need explored ground; the game's minimap
reveals whole room volumes while explored cells come from line of sight within 20 units, so a route a sighted player
can see may still be "unknown" here (possible follow-up: seed explored cells from visited minimap rooms).

## Visited minimap rooms count as explored (2026-10-11)

The tester's detours: the game's minimap reveals whole room volumes (`MinimapVolumesManager`, one sphere each), while
explored cells came only from line of sight within `ExploreRadius`, so a detour a sighted player sees could read "no
known route". User decision: mark visited rooms as explored. `VisitedRoomSeed` takes the rooms `ExplorationProbe` finds
visited (the player stood inside, or the game's own status says revealed, as remembered per scene) and rasterizes the
walkable NavMesh triangles inside each room's sphere (3D distance, so other floors outside the sphere stay out) onto
the explored map, through `NavMeshSeed.Restart(regions)`: per beacon tick at most `TrianglesPerStep` triangles are
rasterized and `RegionScanFactor` times as many bounding-box tests made; a failed mesh read waits `RetrySeconds`.
Routes still check each edge on the NavMesh, so extra cells add options, never false passages. Seeded cells are saved
with the other ground of fixed-layout scenes. Log: `[Exploration beacon] visited rooms seeded: +N (total M), cells +C,
map T`. Tests: `VisitedRoomTests` (only visited rooms, not the floor above, spaced retries, bounded scan, a U-shaped
detour that routes once its room is seeded). Unverified live: mesh copy cost on large maps (copied once per scene
session) and how much room spheres reach past walls.

## Route legs (2026-10-11, optional)

The tester's report also asked for the path itself, as a sighted player plans it on the minimap: barriers, level
changes and which side an entrance is entered from. Option `Exploration/RouteLegs` (mod menu, Exploration page,
"Route stretches read"; 0 = off, up to 10; default 4 since the user chose it on the same day). When set, a detour's readout replaces "head down" with its
stretches: "Exit, 260 steps by route, down 40 steps, then right 60 steps, going up, then up 30 steps", and past the
limit "and 2 more stretches". The level phrase follows as before; a straight route keeps the plain readout.
- Corners (`ExploredMap.Corners`): the whole route straightened with the beacon's own pulling (`Pull`, NavMesh-clear
  lines) instead of only its first 32 points; a corner nearer than one cell to the previous one is grid noise and is
  folded. The final stretch to the goal is always kept, since the goal may be off the mesh; it is the way in (the
  Storerooms: along the pocket floor).
- Legs (`RouteLegs`): one per stretch, named with the scanner's 8 screen directions; consecutive stretches in the
  same direction join; a stretch under one step is not read; a stretch whose height changes by a floor (the NavMesh
  agent height, as the level phrase) says "going up"/"going down". Fewer than two legs reads the first heading.
- Only the spoken entry is routed and straightened, once per readout. Log: `[Exploration] route … corners=N`.

Tests: ExplorationCatalog 99 (legs, joining, limit and remainder, sub-step stretches, climbs, off), Exploration 448
(the U-shaped detour reads down, right, up with corners that walk the route; the Storerooms legs descend the ramp and
end on the pocket floor). Unverified live: wording and length in game, and the corner count on real NavMesh routes
(cell-sized jogs at doorways may still add short diagonal legs).

## Every interactable in the scanner (2026-10-11, user request)

Request: everything the player can interact with (the Nemesis, the Rage of Morditas, time rifts...) must be in the scanner.

- New roles in `InteractableRoles.Read` (game component on the listener or an ancestor, alive and enabled):
  `RageOfMorditasInteractableObject` and `RageOfMorditasRewardVisualController` (named by their own `InteractLabel` hover
  tag, else `exploration.morditas_*`), `UnstableRiftVisualController`, `BeaconVisualsController`,
  `ForgeVisualController`, `TimelineCatalystVisualController` (all `LE.Gameplay.Monolith`) and `OmenMirrorVisualController`.
  Rift, beacon and catalyst file under Portal (`IsTravel`, as the time rift); the rest under Interactable. No Quest
  category: none of them is a quest objective by itself.
- The seven event-owner lookups are cached per listener (`InteractableRoles.EventOwners`, keyed by instance ID and
  pointer; availability is still checked each time): the scanner reads every listener twice a second.
- Sound: travel roles use the Portal loop, the other new roles the Shrine loop (landmark reach); no new WAV files.
- On screen: `ExplorationPlace.ListsOnScreen` is set for every roled place (Nemesis included), so it lists when seen, not
  only within the 20 m NavMesh line of sight; plain interactables keep that rule. Chests stay on the seen-range rule.
- Nameless listeners that pass the filters are listed as `exploration.interactable` and each distinct GameObject name is
  logged once: `[Exploration] unnamed interactable: <name>`. Only the Interactable category falls back; unnamed NPCs and
  exits are still dropped.
- Menu objects (`OpenMenuInteraction.MenuToOpen`, `WorldServiceReader.MenuServiceKey`): arena, dungeons, Vault of Uncertain
  Fate, Sanctuary of Eterra, factions (Circle of Fortune, Merchant's Guild, Forgotten Knights, The Woven), observatory,
  gamblers, The Weaver, hunter and timeglass vendors, woven-echo exchange, mastery and the crafting variants get
  `service.*` keys, filed under Interactable. `Stash` (a native no-op) and `MtxShop` (cosmetic shop) stay unmapped, as the
  landmark tests record. The service name is also appended to an NPC's spoken name, as the forge already was.
- Ancient bone piles (`GroundAncientBoneVisuals`) join the ground-loot test (`GroundLootListener.Owns`, shared by the
  scanner and the world cues); they have no list or loop of their own yet.
- Strings use the game's terms (glossary); the hunter vendor and the generic and Morditas-reward names are the mod's own.

Unverified in game: which of the new components are present and enabled when the player stands near them; whether the
Morditas label text resolves; the unnamed-interactable log will show what is still missing. The Weaver altar and the rune
prison have no listener field found and are not implemented.

Tests: WorldCues 304, NpcProbe 116, LandmarkProbe 111, ExplorationCatalog 103, Exploration 448, Localization 9110.

## Ways toward a target beyond explored ground (2026-10-13, user request)

Request: the scanner said only "quest, 190 steps, up right, no known route", while a sighted player plans a route on
the minimap. A sighted player cannot see under the fog either: they pick the edge of the known map that heads toward
the marker. User decisions: use only what the minimap shows (no NavMesh path through unexplored ground, PRINCIPLES
"prefer manual exploration"), and share the explored ground between characters like a veteran's memory of the
campaign maps ([saved exploration](#saved-exploration)).

**Ranking** (`ExploredMap.FindWays`, `ExploredWays.cs`; the straight line on is weighted since
[2026-10-19](#ways-that-lead-toward-the-target-complete-route-searches-2026-10-19-tester-report)). Openings are the scanner's `UnexploredRoom` entries (unexplored
minimap rooms, or frontier edges in scenes without rooms). One A* from the player over explored cells toward the
target: a cell that reaches an opening (the area-goal rule of routes) may finish there, costing its walk so far, the
step into the opening and the straight horizontal line from the opening's sampled point to the target. The queue's
estimate is the horizontal distance to the target, which no finish undercuts, so finishes leave in estimate order and
the search stops after `BeaconState.MaxWays` (5). Paths are straightened like routes and the list re-sorted by the
straightened estimates. An opening no explored cell reaches is no way; an opening as target gets no ways.

**Scanner** (`ExplorationCatalogWays.cs`). An entry with no explored route (other than an opening) reads its best way
after the unrouted readout: "Quest, 190 steps, up right, no known route. Best of 3 ways: unexplored room 4, 30 steps by
route, left 10 steps, then up 20 steps; from there, 90 steps, up". The opening part is its ordinary routed readout
(route legs apply); "from there" is the straight line from the opening's position to the target. The ways then form a
category, "ways to <name>", right after the target's own category, best first (not nearest first), until the target
has a route or leaves the list; an opening explored since drops out. Create+Cross on a way locks the target, starting
by that way (`ExplorationCatalog.OpeningKey`, `WaysTarget`).

**Beacon** (`BeaconState`, `ExplorationBeacon.WaysToward`). Locking an entry with no explored route refuses only when
there is no way: "Guiding to <target>, by <opening>". Each route refresh tries the explored route to the target first;
without one it follows a way, pinging and pacing along it to its opening:
- the current way is kept while listed, unless another estimate is lower by `WaySwitchMargin` (two cells);
- once its opening is gone (entered, or the frontier seen), it keeps leading into it for `WaySettleSeconds`, the time
  one observe plan of the explore radius takes to drain at the beacon tick (pi r^2 / cell^2 / `QueriesPerObserve` x
  0.05 s, about 1.3 s at 20 units), then takes the best way. If that way was already listed when the gone one was
  chosen, the gone one led nowhere new: "Dead end. Next way: <opening>". A new opening is followed silently;
- a route found to the target: "Known route to <target>", once per lock, then the ordinary route;
- no way left: after the usual 3 s, "No ways left to <target>" and the lock ends.

**Log lines**: `[Exploration] ways name= openings= found= best= route= beyond= expansions=` (or `failure=`) per readout
with no route; `[Exploration beacon] locked … via= route= beyond= preferred=`; `[Exploration beacon] way name= via=
news= remaining= distance= openings=` on every change of way; `way=` in the status line; `released reason=route-lost …
way=`.

**Evidence and limits.** ExplorationCatalog 123 checks (best way and its count, a single way, none, the ways category
placed and named after its target, kept order, a selected way's opening, an explored opening dropped, ways dropped
once the target is routed or gone, no ways for an opening), Exploration 500 (a fork whose farther-promising opening
ranks first, an opening off the explored ground, walkable paths ending in their opening, limit, failures; beacon:
refused without ways, preferred way, margin, settling, dead end said once, a new opening followed silently, route
known said once, no ways left). Not heard in game. Unverified live: the cost of a failed route plus a way search per
refresh on large shared maps (each capped at 6000 expansions; uncached edges of saved cells cost a NavMesh raycast);
whether 1.3 s lets an entered room's onward openings appear (visited rooms are also seeded over several ticks), which
would show as false dead ends; speech length with route legs at 4; how often the straight line from an opening misleads
on real campaign maps.

## Ground no room covers (2026-10-19)

Tester report: ways work "in areas that show unexplored rooms"; where the scanner lists none, the quest is again "no
known route" with nothing to try. In scenes with minimap rooms the frontier was never computed, so openings came only
from unvisited rooms with seen ground. With every nearby room visited (or revealed by the character's saved minimap),
ground outside every room sphere (corridors between spheres, parts of a scene no volume reaches) offered nothing, while
a sighted player still sees the fog's edge there.

Now the beacon drains the frontier in every scene (`ExplorationBeacon`), and in scenes with rooms the probe adds, after
the rooms, the frontier edges whose unexplored column lies outside every visited or listed room
(`RoomTracker.AddFrontier(..., rooms)`, `ExploredMap.CollectFrontier(..., covered)`): a visited room is explored ground
(seeded), a listed room is its own opening, a room with no seen ground covers nothing yet. They are named
"unexplored area N" (`exploration.unexplored_area`, own numbering) in the same category, so they feed ways, the beacon
and the radar's unexplored marks like rooms. Scenes without rooms keep "unexplored room N" for their frontier.

Log: the status line's `unexplored_areas=`. Tests: `UnexploredTests.GroundNoRoomCovers` (area past every room; a listed
room takes the edge; a revealed room is no edge; an unseen room leaves it listed); Exploration 505. Unverified live: the
first frontier pass over a large saved room map (cheap lookups for interior cells are not budgeted, only NavMesh
queries) and how many areas campaign maps list.

## Ways that lead toward the target, complete route searches (2026-10-19, tester report)

Report on v0.2.5 (Discord, no log yet): in areas already explored a quest still gets no way when no unexplored rooms
are listed; and ways "take you in the opposite direction and leave you further away … until it finds nowhere else to
go". Causes found in the code, not yet confirmed against the tester's log:
- **Ranking.** A way cost its walk plus the straight line from its opening to the target, both at the same weight. An
  opening just behind the player beat one toward the target whenever the explored walk there exceeded its straight-line
  gain plus the backward loss; after walking to it, the next opening farther back won again by the same margin (the
  walk back is charged to the good opening, never to the next one behind), so the beacon kept going away until that
  branch ran out.
- **Search cap.** Route and way searches stopped after 6000 expanded cells (`failure=expansion cap`). With shared
  exploration and seeded visited rooms a campaign map holds thousands of cells, so a long winding route, or openings far
  from the explored area the player stands in, could end in no route and no ways.
- **Cost.** The edge cache keyed each pair of cells by a `long` whose own hash XORs the two indices. Imported and seeded
  cells have consecutive indices, so neighbouring pairs collided and every cached lookup walked long chains: a
  7,400-cell search took 66 ms in the test harness (about 9 µs per cell), which is also why the cap had to stay low.

Changes:
- `ExploredMap.WayEstimate`: walk plus `BeyondWeight` (3) times the straight line on, so a way may walk up to three
  times the ground it gains before an opening nearer the player, even behind, wins; a sighted player heads for the fog
  edge nearest the marker. The way search's queue bounds each cell by its least straight line to an opening plus that
  opening's weighted line on: consistent, so cells expand once, finishes still leave in order, and the search heads for
  promising openings instead of flooding toward the target.
- `EdgeKeys`: Fibonacci hashing of the edge key. The same search takes 3.2 ms (0.4 µs per cell), ways 3.7 ms.
- `DefaultMaxExpansions = MaxCells`: a search may visit every explored cell once.
- `TryRoute` refuses a target with no explored cell within its reach before searching (`no explored route`, 0
  expansions), so scanner readouts and beacon refreshes do not flood the map for every target beyond explored ground.

Tests: Exploration 511 (`MapTests.Winding`: a saved map of twenty lanes, over 6000 cells, routed and walkable; a target
beyond explored ground refused with no expansions. `WayTests.Behind`: an opening behind the player loses to one near
the target at the end of a winding loop, also once the player stands in it). Both fail with the old weight and cap.
ExplorationCatalog 126. Unverified live: whether the tester's case was the cap (`[Exploration] route … failure=` and
`[Exploration] ways … failure=` lines); the first search's NavMesh cost on a large saved map (imported cells prove their
links lazily, about four raycasts per cell, once per scene session); whether 3 picks the ways a sighted player would.
Not addressed, if the log points there: a link proven blocked (a closed gate) stays blocked until the player enters
that cell, and NavMesh raycasts do not cross off-mesh links.

## Explored ground the grid could not link (2026-10-19, tester log)

The tester's `LogOutput.log` (v0.2.5) answered the two reports above. No search ever hit `expansion cap`, so the cap
was not their cause (the faster, complete search stays).

**The Keepers' Vault (Z62).** 61 rooms, 60 visited, 2716 explored cells; seeding the visited rooms added 0 cells (every
column already had one). Every route and way search from the arrival reached only 495-742 cells: the quest (290 m),
Keeper Balthas (71 m) and a breakable 18 m away all read "no known route", the one listed opening was "no opening
reached", and nothing else was listed (`unexplored_areas=0 frontier_pending=0`): no unexplored column bordered the
player's part of the map. The player then walked to the breakable in seconds, past `2Rotate/Entrance/StairsCollider`.
So links between explored cells fail on ground the player walks: the straight NavMesh check (`Clear`, a raycast)
cannot cross a link or seam between NavMesh pieces at those stairs, or refuses a saved cell's height there; the log
cannot tell which.

**Fix: the engine's path over explored ground** (`ExploredMeshRoutes.cs`). When the grid's search runs out without
reaching the goal, `NavMesh.CalculatePath` (mask overload; native-invoked in the Steam interop and called by the game
itself, 26 callers; every corner checked on the player's mesh since it
[never ran in v0.2.6](#engine-paths-never-ran-2026-10-19-second-tester-log)) gives a path, accepted only if every half-cell step lies in an explored column, or a neighbouring one, on its
floor (seeded maps leave columns along walls empty). An area is entered where the path first comes within its radius;
the last stretch to a point target is free within the reach the grid's routes end at; an off-mesh target is approached
at the nearest explored cell within its reach. Ways try it for up to `MaxWays` openings the grid did not reach, most
promising first, when the grid found fewer. Side effect: a door opened after its links were proven routes at once
instead of waiting for the player beside it. Log: `mesh=1` on `[Exploration] route` lines, `mesh_routes=` in the
status. Tests: Exploration 519 (`MapTests.Linked`: a seam crossed by the engine's path, refused over unexplored
columns; `WayTests.Seam`; `MapTests.Door` updated); they fail with the fake path disabled. Unverified live:
the vault itself.

**The Risen Lake (C40).** The target ("Travel west to Thetima") lies off the walkable mesh
(`goal=Unsampled`, 243.9, 5.3, 94.8). 60 rooms, 20 visited, 9-15 unexplored areas listed, none of them nearer the target
than the player (each way's straight line on was at least 343 m while the player stood 337-434 m away); the beacon took
9 dead ends in a row and ended 434 m away with "No ways left". Explored ground there ends at terrain toward the target
(the lake), so every opening first leads away. The 3x weight picks the opening nearest the target among them but cannot
make one lead toward it.

**User decision (2026-10-19): the engine's path picks the opening.** This revises the 2026-10-13 rule for choosing
only: the beacon still leads no farther than the edge of explored ground and reveals nothing beyond it, but the way it
offers first is the one the game's own path to the target takes (`ExploredMap.GuideOpening`). `CalculatePath` runs from
the player to the target, or to the nearest walkable point within `ExploreRadius` of a marker off the mesh (a point a
player could see it from); the first half-cell step off explored ground is where it leaves, and the listed opening
nearest that point within its radius, or within a frontier area's span (8 cells), is the guided way. It is computed by
the grid or the engine's path over explored ground like any way, then sorted first (`ExploredWay.Guided`,
`BeaconWay.Guided`). The beacon switches to a guided way at once (no margin), and going on by an opening listed before
is not announced as a dead end, since the engine's path does not lead into one. Without an engine path, with one that
never leaves explored ground, or one leaving where no opening is listed, ways rank by the weighted estimate as before.
Log: `guide=<index>|none|explored|unlisted` and `guided=` on `[Exploration] ways` lines, `guided=` on `locked`.
Tests: Exploration 524 (`WayTests.Guided`: the far opening leads over a nearer dead-end pocket; an unlisted leaving point
guides nothing. `WayTests.GuidedLead`: a guided way takes over at once, no dead end on an earlier opening); both fail
with the guide disabled. Unverified live: the Risen Lake target's distance from the mesh (beyond `ExploreRadius` it
guides nothing) and whether the engine's path there leaves explored ground by a listed area.

## Engine paths never ran (2026-10-19, second tester log)

Tester log on v0.2.6: the Risen Lake (C40), quest "The Admiral's Dreadnought" ("Travel west to Thetima" is the game's
own objective text), arrival by the waypoint (-8.2, 5.6, -125.0) on a shared map of 3071 explored cells. Every search
from there reached 2122 cells. The quest (334 m), the exit to The Soul Wardens' Road (107 m), the Outcast Seer (246 m)
and all 7 unexplored areas read "no known route" (`ways … found=0 failure=no opening reached guide=none`), and the
beacon refused the quest. Only rooms 36 and 38 routed, by the grid. No line had `mesh=1`.

**Cause.** `NavMeshWalkability` took the engine's path only when exactly one NavMesh agent type was registered. The game
registers two in `globalgamemanagers` (`NavMeshProjectSettings`): Humanoid (0) and Flying (-1372625422). So since v0.2.6
the engine's path never ran in any scene, for routes, ways or the guide; the Keepers' Vault fix above never ran either.
An offline sweep of all 26,667 bundles found:
- 339 scenes bake only type 0, and no scene bakes Flying.
- 21 scenes have no baked mesh: the PCG scenes build theirs at runtime through `LE.PCG.Level.GenerateNavMesh`, agent type
  unknown.
- 7 non-scene bundles hold type-0 data.

The objective guidance probe (`GuidanceRouteProbe`) has the same one-type gate, so it has only given bearings. It is
left unchanged.

**C40's mesh** (offline, `sceneassets_C40_unity.bundle`) is one NavMeshData of type 0: 49 tiles, no off-mesh links.
- The waypoint, the Seer, the exit and unexplored area 1 lie in one component of 2043 polygons.
- The marker is 6.2 m from the mesh: 3.3 m on the map, with the ground at y 0 under its y 5.3. That is within
  `ExploreRadius`.
- The engine's path from the waypoint is about 773 m: north, east past area 1 (125, -103), then north along x ≈ 183.
- Unexplored area 7 (49 m) lies on a 17-polygon island of the lake floor that no path reaches. Visited-room seeding takes
  every triangle inside a room, islands included. Not addressed.

**Fix.** `TryPath` runs whatever agent types are registered. The mask overload of `CalculatePath` names no agent type,
so a path counts only when every corner samples onto the player's mesh (`SamplePositionFilter` with the player's type).
Refused paths are counted.

Log changes:
- `guide=` adds `far` (no walkable point within `ExploreRadius` of the target) and `pathless` (no complete path on the
  player's mesh). `none` now means no guide was computed.
- Path counts on `ways` lines and the beacon status are described in the next section.

Tests: Exploration 526 (`WayTests.Unguided`). The runtime gate itself cannot be tested offline.

Unverified live:
- Whether the C40 path leaves explored ground at a listed area (`guide=<n>`) or not (`unlisted`).
- Whether the openings and the quest route over explored ground (`mesh=1`).
- No `off_mesh` paths in the PCG scenes.

## Long engine paths end short (2026-10-20, third tester log)

Tester log on v0.2.7 in the Risen Lake, from the waypoint again. The engine's path now ran: the exits to The Soul
Wardens' Road (153 m, 12 corners) and The Ruins of Etendell (137 m, 6 corners) routed by it (`mesh=1`). The Outcast Seer
and the quest still read "no known route", with `guide=pathless`, and no opening was reached.

An offline emulation of Detour's `findPath` over C40's polygons shows the cause is not the mesh:
| Target | Polygons in path | Nodes used | In game |
|---|---|---|---|
| Etendell exit | 56 | 240 | complete |
| Soul Wardens' exit | 57 | 297 | complete |
| Outcast Seer | 121 | 608 | no path |
| Quest marker's nearest walkable point | 295 | 1913 | no path |

- All four are reachable on the baked mesh.
- The game runs Unity 6000.4.8f1, whose NavMesh query code is closed. Its public C# shows no cap.
- The likeliest cause is a cap on the polygons of one synchronous path, somewhere between 58 and 120. When it is hit,
  Detour keeps the path's first stretch and reports it partial; the previous code took only complete paths.
- Not confirmed: a node pool that small is ruled out for the Seer, and a corner off the player's mesh is the other
  candidate.

**Fix.** `IWalkability.FindPath` reports `None`, `Partial` (corners end short of the target) or `Complete`.
`ExploredMap.TryEnginePath` goes on from where a partial leg stops, up to `MaxPathLegs` (16) legs. It gives up when a leg
gets no nearer, which is how a target that is truly out of reach (an island) ends, after two queries. A complete leg
must end within half a cell of the target, so a path cut by a corner limit also goes on. Both the guide and the routes
over explored ground use it.

Log: `ways` lines and the beacon status add:
- `paths=complete:N,partial:N,off_mesh:N,failed:N`: queries in this scene.
- `legs=`: legs beyond the first that paths needed.

`partial` with `legs` above 0 confirms the cap; `off_mesh` above 0 points at the corner check instead.

Tests: Exploration 528. `FakeGrid.PathCap` ends a path partial after N tiles, and an unreachable target gives a partial
path to the nearest reachable tile, as Unity does. `WayTests.Guided` with a 10-tile cap still guides through the far
opening; `WayTests.Unguided` stops on an island before the legs run out. With one leg allowed, the guided check fails.

Unverified live: the Seer and the quest in C40 (`guide=<n>`, `legs=` above 0), and whether a way along explored ground
then leads to the guided area. That needs the whole path to the area to lie on explored ground.

## 2026-10-21, tester log: interactables still unnamed

The scanner logged `unnamed interactable: <GameObject name> (parent <name>)` for these objects; decisions from the game code and the log:

| Object | What it is | Name source | Decision |
|---|---|---|---|
| `<Effect> Shrine (Clone)` (Warpath, Experience, Phoenix, Unique, Ice Beetle, Chaos Bolts, Timeslow Aura, Nature Beam, Rip Blood) | Placed shrine prefab. The scanner never recognised it as a shrine: the role came only from `Shrine`/`ShrineSync`/`ShrineVisualsCreator` or `ShrinesManager.GetAllShrineObjects`, and none matched at scan time; the hover tag has no text. | Object name gives the shrine token; the matching shrine buff (`NonAilmentUIBuffID` `Shrine*`, plus `AilmentList.shrineBuffs`) gives the game's localized name (`NonAilmentUIBuff.getName()` through `Localization.GetText`, `Ailment.getLocalizedName`). | `InteractableRoles.Read` also takes a name ending in ` Shrine` on the listener or up to 3 ancestors as `Shrine` (sound, landmark and scanner share it). `InteractableRoles.Name` tries hover text, then `ShrineBuffNames.Of`, then the mod word. `InteractableNames` holds the pure rules. Prefix match: `Phoenix` finds `ShrinePhoenixFlamethrower`. Shrines with no buff of that name (Ice Beetle, Unique, probably) keep the mod word "shrine". |
| `MTXShop_NPC Variant` | Cosmetics store NPC; its `OpenMenuInteraction.menu` is `MtxShop`, which had no service key and the NPC has no name tooltip text. | New mod key `service.mtx_shop` (all ten catalogs) through `WorldServiceReader.MenuServiceKey`; `NpcNameReader` falls back to the service. | Named "Cosmetics store" (translated). The landmark probe now names it too (test updated). |
| `Chest1 - suitcase (Clone)` | Loot container prefab with none of the chest components `WorldCueIdentityReader` knows. | Prefab name starts with `Chest`; text is the hover text or the mod word `exploration.chest`. | Filed as Treasure by name (`InteractableNames.IsChestObject`). |
| `WorldEventTriggerArea` | Radius trigger (`WorldEventTrigger.triggered`, `radius`, `triggerTags`) that fires when a tagged actor enters. Nothing to click; the Rage of Morditas crystal appears after the player walks in. | None. | Excluded from the scanner when it has no hover text. The crystal is already named (`MorditasCrystal`). |
| `Logic`, `Clicker`, `Click Target`, `Interactable` | Generic helper prefabs with a click listener; the decompiled code gives no component or text that identifies them (prefab data is not in `last epoch code/`). | None found. | Kept under the generic word. The log line now adds the parent object's name to identify them next session. `Logic` next to a shrine is covered when it sits under the shrine object. |

Unverified live: which components shrines carry at scan time (the fix does not depend on it), that shrine buff names resolve for each prefab token, and what `Clicker`, `Click Target`, `Interactable` and a standalone `Logic` are.

## Quest markers off the walkable ground (2026-10-21, tester log)

Report on v0.2.8: "I was quite close to the quest, sometimes 4 steps away, and the scanner sent me along unrelated
routes". Evidence in that `LogOutput.log` (line numbers):
- Imperial Welryn (C30), "Find the outcasts in the Risen Lake": `route … straight=3.5 route=none failure=no explored
  route goal=Unsampled goal_at=101.1,5.3,130.9` (57605), `ways … best=unexplored room 33 route=34.5 beyond=37.7
  guide=explored` (57606), spoken "…, 4 steps, up left, no known route. Best of 5 ways: unexplored room 33, 38 steps,
  down right; from there, 42 steps, up left" (57607). The beacon led by rooms 61 and 33 ("Dead end") 3.7-4.1 m from
  the marker (status 57413, 57666); the player then walked into the exit beside it.
- The Soul Wardens' Road (C35): the beacon via unexplored area 24, 3.3 m from the marker (74516).
- The Risen Lake (C40), "Travel west to Thetima": 3.8 m, `Unsampled` at 243.9,5.3,94.8, best way unexplored area 129,
  40 steps, `guide=explored` (97136-97138, beacon 97200). Thetima: 26 m, the same (113584-113586).

**Cause.** Every quest goal in the log is `Unsampled`, and no other target's is. The quest entry is the minimap icon;
`ExplorationProbe.OnGround` put it on the ground only when the NavMesh lay within the sample radius (about 1.4 m).
Markers for the next zone float 5.3 above the ground and stand past the mesh edge (C40: 6.2 m in 3D, 3.3 m on the map,
[above](#engine-paths-never-ran-2026-10-19-second-tester-log)), so the entry stayed in the air. `ResolveGoal` found
nothing walkable within its 1.5 m arrival radius, and an unsampled goal ends a route only at an explored cell within
2 m on the map (`Reaches`), which no cell can be: the quest was unroutable from anywhere, and 1.5 m flat arrival
impossible. Scanner and beacon fell back to ways, while the ways' guide, which approaches such a marker from the
nearest walkable point within `ExploreRadius`, found the engine's path there on explored ground (`guide=explored`:
all four such lines in the log). The cause predates v0.2.6-v0.2.8; since ways (2026-10-13) it sends the player away
instead of only saying "no known route".

**Fix.** `ExploredMap.MarkerGround` (`ExploredGoal.cs`), called by `OnGround`: within the sample radius the marker keeps
its map spot at the ground's height, as before; otherwise the quest entry stands at the nearest walkable point within
`ExploreRadius`, the guide's point (user decision 2026-10-19); with nothing within sight it stays at the icon. The
entry is then a target on the mesh: the scanner reads its route ("Quest, 4 steps, up left"), lists no ways, and the
beacon routes there and arrives within 1.5 m. Log: `[Exploration] quest marker icon_y= ground_y= offset= moved= icon=
ground=` once per marker moved on the map (the first unmoved one as before).

Tests: Exploration 540 (`RouteTests.QuestMarker`, the C40 geometry: the icon unsampled and unrouted with
`guide=explored`; its ground point 3.3 m away routes, reads without ways and is arrived at. `RouteTests.MarkerGround`:
low, high and out-of-sight markers). `QuestMarker` fails with the far sample removed. ExplorationCatalog 126.

Unverified live: the mesh by the C30 and C35 markers (the nearest walkable point in 3D could be a ledge rather than the
ground the player walks); speech and arrival at the mesh edge; the cost of one `ExploreRadius` sample per moved marker
per scanner refresh. Not addressed: other point targets off the mesh keep the 2026-10-11 range-only rule (none was
unsampled in this log), and a target a few steps away behind unexplored ground still reads "no known route" with ways.

## Towns count as fully explored (2026-12-13)

Fork issue 17: `TownFullyExplored` only seeded the beacon's explored cells (`town scene=Z32 seeded cells=711`), while the scanner still listed 29 of 43 minimap rooms as unexplored and kept town NPCs behind the 20 m seen rule. The setting now covers the scanner as well, wherever `TownExplored.Applies(scene)` holds (setting on and `SceneList.IsTownZone`).

- Rooms: `ExplorationProbe.TryRefresh` calls `TownSeen.MarkRooms`, which adds every room's `RoomTracker.VisitKey` to the seen memory before `AddRooms`, so all rooms are visited and none is listed as unexplored. The frontier areas that fill the ground no room covers are skipped in a town.
- Places: each listener place is added to the seen memory on first sight of the listener, before the range and line-of-sight test, so NPCs, the waypoint, exits and the stash are listed at any distance. No "new place discovered" speech fires for them (the add happens before the find check).
- The marks use the existing seen memory, so they are saved with the other fixed-layout places, and turning the setting off does not unmark a town already visited with it on.
- Log: `[Exploration] town scene=.. rooms visited=N places seen=N`, once per tick that marked anything new (counts are the new ones).
- Scenes: the installed SceneList's Town class has 16 named bundles: A30, B25, Bazaar, C10, D40, E60, EoT (The End of Time), F40, G40, G80, H10, H50, I80, Observatory, WeaversHub and Z32. No combat or story variant of these shares the class. Whether `IsTownZone` is exactly that class is not verified, since interop wrappers carry no method bodies.

## Loot that can be heard can be found (2026-12-16)

A potion could loop in the world sounds while the scanner listed no items. The world sounds read five ground
registries (`GroundGoldVisuals`, `GroundItemVisuals`, `GroundPotionVisuals`, `GroundXPTomeVisuals`,
`GroundFavorTomeVisuals`); the scanner read only the first two, and listed an item only while the game drew
its label and it stood in NavMesh line of sight. So a potion was never listed, and gear behind a wall or with
an undrawn label was audible but missing.

The scanner now reads all five, and lists loot in sight or within its kind's world sound range
(`SoundLevels.Range(kind, WorldCueSounds.LoopRange)`), walls or not, so the beacon or route trace can take the
player to anything they hear. The loot filter's hide rule still applies to gear. Names come from the label
while the game draws it; otherwise gear uses `ItemDataUnpacked.FullName`, and potions and tomes use the mod's
`exploration.potion`, `exploration.experience_tome` and `exploration.favor_tome`, since those types carry no
name or localization key of their own. Ancient bones (`GroundAncientBoneVisuals`) have no world sound and are
still not listed.

A route around a wall can lead out of both sight and sound range, and the lock then ended with "target lost"
halfway there (user report, items and breakables alike). Loot and breakables the beacon or trace is locked on
now stay listed while they exist (`ExplorationBeacon.LockedKey`); picking an item up or breaking the prop still
ends the lock.

The same log showed every locked gold pile ending as "target lost": gold is collected automatically a step
before the 1.5 m arrival radius, so it vanished first. Loot that disappears within `BeaconState.PickupReach`
(4 m) now releases as arrived; farther away it is still lost.
