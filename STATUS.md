# LeAccess status

Where the mod stands now and what comes next. What changed in each release is in [CHANGELOG.md](CHANGELOG.md); the
dated session diary and handoffs behind it are archived in [reference/history/](reference/history/README.md).

## Version and build

- Mod: [0.2.14](https://github.com/Ali-Bueno/LeAccess/releases/tag/v0.2.14) (2026-12-26).
- Game: Last Epoch for Windows, Steam build 27123061 (offline build and hook audit), Unity 6000.4.8f1,
  IL2CPP metadata 39. Offsets and RVAs in reference docs belong to the build each one names.
- Loader: BepInEx 6.0.0-be.788 with Il2CppInterop 1.5.3. After a game update BepInEx regenerates the interop on the
  first launch, and the mod's InteropRepair preloader patcher repairs the Unity rows the generator leaves orphaned
  ([Steam port](reference/steam-port.md)).
- Build: `dotnet build LeAccess/LeAccess.csproj` builds and deploys to the game's plugin folder (`-p:GameDir="..."`
  overrides the path); add `-p:SkipPluginDeployment=true` while the game is running.
- Tests: about 60 host test suites under `tests/`; `LeAccess.PatchSafety.Tests` audits every native hook target against
  the installed interop and must be rerun after a game update.
- Speech: Tolk (NVDA tested; other screen readers untested) with bounded reconnection
  ([lifecycle](reference/screen-reader-lifecycle.md)).

## Releases

Each release bumps `<Version>`, is tagged `v<Version>`, adds its days to the changelog and carries the package as an
asset named exactly `LeAccess.zip`, never as a pre-release, so the README's
<https://github.com/Ali-Bueno/LeAccess/releases/latest/download/LeAccess.zip> and the startup update check keep working
([release rule](reference/updates.md#release-rule), [package](reference/test-package.md)).

## Feature status

Nearly everything below is built and host-tested. "Confirmed" means a player reported it working in game; the rest is
unheard by players unless a known issue says otherwise.

- Menus and focus: generic menu reader with labels, values and descriptions; settings, dropdowns ("N of M"), pop-ups,
  tutorials, notifications and hints; screen-reader keys keep controller mode (confirmed)
  ([menu audit](reference/menu-visibility.md), [announcements](reference/announcement-lifecycle.md),
  [settings](reference/settings-reading.md)).
- Mod menu: every option in five groups, a glossary of the mod's sounds, per-kind volume, distance and repeat speed;
  hold Create or L3 and press L1, or Ctrl+F1. Blocking game input while open is confirmed on the landing screen only
  ([mod menu](reference/mod-menu.md)).
- Localization: mod speech in the game's ten languages, following a Settings language change live (confirmed);
  catalogs other than Spanish are unreviewed by native speakers ([localization](reference/localization.md)).
- First login, character creation and selection: terms, display name and email forms, class carousel, masteries,
  creation checkboxes and mode buttons, character tiles, name typing with the physical keyboard
  ([first login](reference/first-login.md), [creation](reference/creation-menu-reading.md),
  [name entry](reference/character-name-reading.md), [pause focus](reference/pause-focus.md)).
- Character sheet: summary and sections on the right stick (confirmed) ([sheet](reference/character-sheet.md)).
- Skills and passives: overview and trees navigate as grids, node requirements and routes, specialising, spending and
  removing points, despecialising, the mastery banner (all confirmed)
  ([skill trees](reference/skill-tree-navigation.md), [passives](reference/passive-reading.md),
  [assignment](reference/skill-assignment.md)).
- Inventory and items: backpack, stash, merchants and buyback as lists with "N of M", drop focus, L3/R3 comparison and
  explanations, equipped items, idols, cosmetics ([inventory](reference/inventory-drop-focus.md),
  [comparison](reference/item-comparison.md), [item model](reference/item-tooltip-model.md),
  [equipped](reference/equipped-items.md), [idols](reference/idols.md), [merchants](reference/merchant-reading.md),
  [cosmetics](reference/cosmetics-reading.md)).
- Crafting and loot filter: forge grid, shards, materials and results; filter rules read. Partial, see known issues
  ([crafting](reference/crafting-reading.md)).
- Endgame and faction panels: dungeons, arena, Monolith, Nemesis items with stats, Rage of Morditas (hunt, gauntlet,
  circle pulse, rewards), factions, gamblers, Weaver tree, Observatory, Bazaar, Ladder, time beast
  ([endgame](reference/endgame-panels.md), [Morditas](reference/rage-of-morditas.md),
  [factions and vendors](reference/faction-vendor-panels.md)).
- World map and quests: the map's places as a list by era and region, travel, epoch mastery panel, quest journal,
  automatic quest updates, dungeon objectives ([map](reference/waypoint-map.md), [journal](reference/quest-reading.md),
  [updates](reference/quest-updates.md), [objectives](reference/dynamic-objectives.md),
  [dungeon windows](reference/dungeon-warning-reading.md)).
- Dialogue: NPC lines, responses and subtitles; voiced NPC lines can be silenced ([dialogue](reference/npc-subtitles.md)).
- Social and co-op: Social panel, invitations, party overview, other players named with level; co-op confirmed with
  both players modded ([social](reference/social-reading.md), [local player](reference/multiplayer-local-player.md),
  [nearby players](reference/nearby-player-names.md)).
- Vitals and progression: life and mana steps with life first, low-life sound, potions, debuffs, gold (confirmed),
  level ups and points, minion orders and minion life ([vitals](reference/vitals-api.md),
  [progression](reference/progression.md), [minion orders](reference/minion-commands.md),
  [minion life](reference/minion-health.md)).
- Exploration scanner and beacon: D2R-style categories on Create or L3 plus the right stick, explored ground shared by
  all characters, routes over explored ground, ways toward targets beyond it, the game's own NavMesh path where the grid
  cannot link; offline scanner and beacon confirmed ([exploration](reference/exploration-mode.md)).
- Radar: reactive wall cues with dynamic openings, optional wall tones, wall bump and silenced footsteps at walls
  (bump confirmed online and offline; the user chose to keep the radar as it is) ([radar](reference/navigation-radar.md)).
- World sounds: looping loot, landmark, portal and exit sounds by type and rarity, NPC cues, shrines
  (loops confirmed) ([world sounds](reference/world-object-sounds.md), [recordings](reference/natural-world-sounds.md),
  [sound design](reference/sound-design.md)).
- Enemies: presence cues, elite class and cue, boss and elite life ([enemy cues](reference/enemy-cues.md),
  [classes](reference/enemy-class.md), [boss life](reference/boss-life.md)).
- Places: zone and era announcements, transitions, nearby landmarks and map sections; section overview and ground
  descriptions are off by default by the user's choice ([zones](reference/zone-reading.md),
  [landmarks](reference/map-landmarks.md), [sections](reference/map-sections.md), [surfaces](reference/map-surfaces.md)).
- Update check: says at startup when GitHub has a newer release ([updates](reference/updates.md)).
- Route trace: speaks the beacon's route stretch by stretch ("left 12 steps"), with an optional three-beep turn
  countdown; R2 starts trace guidance and Circle repeats the stretch. Played live 2026-12-13
  ([route trace](reference/route-trace.md)).
- Removed: objective orientation and automatic orientation (replaced by the scanner) and the quest ping
  ([objective](reference/objective-orientation.md), [automatic](reference/automatic-orientation.md)).

## Known issues and gaps

- Vendor, stash, crafting and loot-filter workflows are not verified end to end; advanced filter conditions and
  editing, some forge icons and cost ranges, and the critical-success presentation are unread.
- Visual-only attack telegraphs and hazards with no text or state source are not conveyed
  ([hazard sources](reference/hazard-sources.md)).
- Recovery after the screen reader rejects output is not yet reviewed for general menus, zone, map and nearby-entity
  readers.
- Kitchens, taverns, palace rooms and street names are not mapped; transitions without a `WorldObjectClickListener`
  are missed; audio-only lines such as the Rogue opening narrative have no text to read.
- The Weaver altar and rune prison are not in the scanner (no listener found), and unknown interactables beep only
  within their native radius of about 2.5 m.
- Enemy life is spoken for bosses and elites only. Not read: the Bazaar listing form's slot focus, remote players'
  class.
- In the Risen Lake (C40), unexplored area 7 lies on an unreachable island of the lake floor.
- Route trace: folding of short stretches not yet seen in play ([route trace](reference/route-trace.md)).

## Next steps

Nothing here has been reported heard since 0.2.11 shipped. Items marked unverified may already be settled. The
original author tests independently; do not launch the game without a new request.

- Check [quest marker recovery](reference/guidance-targets.md#scanner-fallback-for-missing-quest-icons) on return
  to Sturiax after death (Z52) and during The Void Assault (A10). Check Boss and Enemy distances in play.

1. Confirm the route fixes of 0.2.6 to 0.2.9 from a tester log in the Risen Lake (C40) from the waypoint: `mesh=1` on
   route lines, `guide=<n>` and `legs=` above 0 on ways lines, `paths=…partial:N` with N above 0. `off_mesh:` above 0
   would mean the corner check refuses long paths, `guide=unlisted` that the path leaves explored ground where no area
   is listed, and `guide=<n>` with `found=0` needs a decision
   ([details](reference/exploration-mode.md#long-engine-paths-end-short-2026-10-20-third-tester-log)).
2. Rage of Morditas: the live checks in [its doc](reference/rage-of-morditas.md), also as an online client and as a
   party member who did not start it; ask the tester for `[Morditas]` log lines.
3. First login on a fresh account (or with `TosAcceptedVersion` cleared). The `[PauseFocus] waiting` line's selection
   name should explain why Settings was silent over class selection ([first login](reference/first-login.md)).
4. 0.2.2's crash fix with a friend's player in the zone
   ([cause](reference/nearby-player-names.md#crash-when-a-friend-is-nearby-2026-10-12)).
5. 0.2.4 and later: the character sheet's other tabs, the mod menu groups, `RepeatSpeed`, Nemesis and Morditas item
   details, minion life, and with shared exploration the `shared.bin` merge, frame cost on a large saved map and no
   false "Dead end" right after entering a room.
6. Mod menu: the DualSense chord (L1 with Create), the startup version sentence, and input blocking in game panels and
   gameplay. Xbox pads: L3 as the mod button (unverified).
7. Earlier unheard batches, first: NVDA reconnect during quest and vitals changes, forge preview and unavailable
   reasons, leaving and re-entering a Morditas gauntlet, rune and glyph selection, stash and shop tabs, filter bounds,
   dialogue and tutorial handoffs. Then equipped items, passives, dungeon objectives, online speech, route cadence,
   world sounds and tent entry and departure.
8. Unverified details: whether Enter or Space also press the highlighted on-screen key while typing; boss life's online
   bar scale; the transformed (werebear) action bar; settings headings resetting on close (relies on
   `SettingsUIManager` turning invisible).
9. Source investigations: advanced loot-filter conditions, forge icons and cost ranges, critical success, visual
   attack telegraphs ([crafting](reference/crafting-reading.md), [hazards](reference/hazard-sources.md)).
10. `GuidanceRouteProbe` still requires exactly one NavMesh agent type (`GuidanceRouteProbe.cs`, the gate the
    exploration code dropped in 0.2.7); check whether that path is still used before fixing (unverified).
11. Parked or proposed, waiting on the user: keyboard play through an in-process virtual pad
    ([plan](reference/keyboard-support.md)); D2R ports of the attack-reach ping and ailment change cues (needs a
    spam-safe design); radar ideas such as the 1.35 m opening confirmation, only if the radar feels too busy
    ([radar decision](reference/navigation-radar.md#second-trace-and-decision-2026-10-11-1100)).
