# STATUS diary, 2026-10-03 to 2026-10-26

Archived on 2026-12-12 from `STATUS.md` (lines 1 to 216). The text is verbatim; only relative link paths were changed so they resolve from this folder. Newest first. Current state is in [STATUS.md](../../STATUS.md); the index of this archive is [README.md](README.md).

# STATUS — Last Epoch

**Updated:** 2026-10-26 (player suggestions, built, unheard): minion life on mod button + R1 / Ctrl+M, one HUD minion card per press as in D2R ([minions](../minion-health.md)); Nemesis panel item slots say their item instead of "nemesis item" ([Nemesis](../endgame-panels.md#nemesis-item-slots-2026-10-26)). Vitals 145, Inventory 386 checks. Released as `v0.2.10`. Then `v0.2.11`: Nemesis/Morditas item details (right stick up) built from the item when the game tooltip is not readable, so stats are read; ItemTooltipModel 117 checks.
Earlier, 2026-10-21 (tester log on v0.2.8, four reports): quest markers that float past the walkable ground now stand at the nearest walkable point, so a quest 4 steps away routes instead of offering ways that lead away ([cause](../exploration-mode.md)); scanner shrines take the game's buff name, the cosmetics NPC, suitcase chests named, trigger areas dropped (`Logic`, `Clicker`, `Click Target`, `Interactable` still generic, log now names their parent); Morditas reward slots read item, target and sacrifice state, Claim adds charges and the reason ([slots](../rage-of-morditas.md#reward-panel-slots-2026-10-21)); a Morditas circle pulse from the gauntlet centre, then the reward crystal, twice a second, a fifth lower and dull behind ([pulse](../rage-of-morditas.md#circle-pulse)). Time beast evolution tiles say which is chosen, choosing speaks it, Evolve names the choice ([beast](../faction-vendor-panels.md#time-beast-and-loot-filter)). Exploration 540, Morditas 108, MenuReading 571, Inventory 386, WorldCues 312, Localization 9780; built and installed; unheard. Released as `v0.2.9`.
Earlier, 2026-10-20 (tester log on v0.2.7, Risen Lake): the engine's path ran for nearby exits but long paths (the Seer, the quest) still had none. The likely cause is that Unity ends a path past some number of polygons as partial, so paths now go on leg by leg. The log now gives path counts and legs, to confirm the cause ([details](../exploration-mode.md#long-engine-paths-end-short-2026-10-20-third-tester-log)). Exploration 528; built and installed; unheard. Released as `v0.2.8`.
Earlier, 2026-10-19 night (tester log on v0.2.6, Risen Lake): the engine's path never ran. v0.2.6 took it only with one registered NavMesh agent type, and the game registers two (Humanoid, Flying), though only Humanoid is baked. It now runs with any number of agent types, and every corner of a path is checked on the player's mesh. `guide=` now tells `far` and `pathless` apart ([details](../exploration-mode.md#engine-paths-never-ran-2026-10-19-second-tester-log)). Exploration 526; built and installed; unheard. Released as `v0.2.7`.
Earlier, 2026-10-19 evening (tester log): the cap was not their cause. In the Keepers' Vault explored ground is split where the player walks (straight NavMesh checks fail at stairs), so routes and ways now fall back to the engine's path when it stays on explored ground ([vault](../exploration-mode.md#explored-ground-the-grid-could-not-link-2026-10-19-tester-log)). Then, user decision for the Risen Lake (every opening led away from an off-mesh target): the engine's path to the quest picks which opening the beacon leads to; it still stops at the edge of explored ground. Exploration 524; built and installed; unheard. Released as `v0.2.6`.
Earlier, 2026-10-19 afternoon (tester reports on v0.2.5): scanner ways lead toward the quest (the straight line beyond an opening weighs 3x, so an opening behind no longer wins and chains away), and route/way searches visit the whole explored map (the 6000-cell cap could leave explored areas with no route and no ways) and run about 20x faster (edge-cache hash collisions) ([ways](../exploration-mode.md#ways-that-lead-toward-the-target-complete-route-searches-2026-10-19-tester-report)). Cause unconfirmed until the tester's log. Exploration 511, ExplorationCatalog 126; built and installed. Unheard; released with the next entry as `v0.2.6`.
Earlier, 2026-10-19 morning (tester reports): the Rage of Morditas event (the season's blood crystal) speaks its hunt requirement the game never shows (20 kills before time runs out), kills, time warnings, the gauntlet circle, enemies left, leaving and returning, outcome; a drip from the nearest blood trail each time the game draws them, and the trails as the scanner's first category ([Morditas](../rage-of-morditas.md)). In room scenes the scanner also lists "unexplored area N", explored-map edges no minimap room covers, so ways exist once nearby rooms are visited ([ground no room covers](../exploration-mode.md#ground-no-room-covers-2026-10-19)). Morditas 97, Exploration 505, ExplorationCatalog 126, PatchSafety 47, Localization 9680; built and installed. Unheard. Released as `v0.2.5`.
Earlier, 2026-10-17 (user reports and requests): the character sheet reads in sections, right stick up/down, with
life, mana and regeneration found as the bare stat displays they are (the first fix looked for line items and found
none) ([sheet](../character-sheet.md#sections-and-life-from-the-prefab-2026-10-17-second-report)); Classes 160; the mod menu is five
groups (Sounds, Exploration, Announcements, Menus and screens, General) with "Listen" entries on each sound page, and
enemy, NPC, object and beacon pulses have `RepeatSpeed` 50-300 % ([menu](../mod-menu.md#pages)). Keyboard play
investigated, nothing built: some players have no pad, others want the game's own keyboard shortcuts; plan: in-process virtual XInput pad (no driver) plus the game's keys over controller mode; parked by the user for a later session ([options](../keyboard-support.md)). ModMenu 354, Localization 9430, NpcLifecycle 110. Sheet sections confirmed by the user ("funcionó"); menu and repeat speed unheard. Released as `v0.2.4`.
Earlier, 2026-10-13 evening (user request): the scanner plans like the minimap. An entry with no explored route
(a quest in unexplored ground) names its best way: the edge of the explored map (unexplored room or frontier) whose
walk plus straight line on to the target is shortest, with "from there, N steps, direction"; a "ways to …" category
lists up to 5; locking the target follows a way, says "Dead end. Next way: …" and "Known route to …"
([ways](../exploration-mode.md#ways-toward-a-target-beyond-explored-ground-2026-10-13-user-request)).
Explored ground and seen places are now shared by all characters, offline and online (`shared.bin`, old files
merged; last death stays per character) ([saved](../exploration-mode.md#saved-exploration)). Exploration 500,
ExplorationCatalog 123; built and installed. Unheard; not released.
Earlier, 2026-10-13 (tester report, no log): first-login screens reworked: the terms say Accept unlocks only
once the text reaches its end and announce when it does; the display-name and email fields work like the character
name (Cross opens the keyboard, physical typing, Back keeps the text) and their title, help and errors are read
([first login](../first-login.md)); Settings opened from the pause menu over class selection now returns to
the classes ([pause](../pause-focus.md#2026-10-13-tester-report-settings-from-the-pause-menu-over-class-selection)).
Why Settings was silent there is still unknown (a `[PauseFocus] waiting` log line now names the selection). Unheard;
needs a fresh account or the tester's log. Released as `v0.2.3`.
Earlier, 2026-10-12 (tester crash log): the game closed when a friend's player joined the zone, not on contact as
reported; non-friends never crashed. Reading the friend's character name from the social cache with `TryGetValue`
corrupted memory. It now uses `ContainsKey` and the indexer
([cause](../nearby-player-names.md#crash-when-a-friend-is-nearby-2026-10-12)). Players 53, Social 74, package 250;
installed. Released as `v0.2.2`. Next: testers confirm 0.2.2 with a friend in the zone.
Earlier, 2026-10-11 14:00 (tester log, user report and request): the pad went dead after the mod menu when the
controller mode changed while it was open (Ctrl+F1, arrows, Alt+Tab): the game reloaded the pad's maps, which came in off,
and closing turned on the old objects. Maps now come back by identity, the mode stays frozen while the menu blocks input,
and the game's controller map is held with `CurrentMap` = `defaultMap` instead of a null selection, whose Circle ran
`UIBase.CloseAll` and closed the inventory ([menu](../mod-menu.md#while-open)). Startup speech says
"LeAccess version 0.2.1 loaded". Verified in game with a virtual XInput pad: 0.2.0 reproduced both bugs, 0.2.1 fixes
them. Released as `v0.2.1`. Confirmed 2026-10-11 22:03 by the tester who reported it: their pad works with 0.2.1.
Earlier, 2026-10-11 afternoon (user report and requests): wall tones are now soft bands of air like Grimdark's
loops (measured: band noise, not tones), warmer (800/450/250 Hz, nothing above about 2 kHz), same level, curve and pans
([warm sounds](../navigation-radar.md#warm-wall-sounds-2026-10-11)); a startup update check says when GitHub has
a newer release (`Updates/CheckAtStartup`, on; the mod's version is now 0.2.0 and each release must be tagged `v<Version>`,
[updates](../updates.md)); the scanner lists every interactable: Rage of Morditas crystals and reward, Unstable
Rifts, Beacons, Monolith forge, Timeline catalysts, Omen mirrors, menu objects (arena, dungeons, Observatory, factions,
gamblers...), Nemesis on screen, unnamed objects under a generic name and logged
([scanner](../exploration-mode.md#every-interactable-in-the-scanner-2026-10-11-user-request)). Installed (game
closed) and released as `v0.2.0`, with a day-by-day [CHANGELOG.md](../../CHANGELOG.md). Unheard.
Earlier, 2026-10-11: optional low-life sound: Diablo IV's warning when life drops under 40 percent and its heartbeat
while it stays there (`Vitals.LowLifeSound`, off; percent and volume in the mod menu) ([details](../vitals-api.md#low-life-sound-2026-10-11)).
Route legs now on by default (4). Unheard.
Earlier, 2026-10-11: life and mana steps are configurable (every 1, 5, 10 or 25, then every 10, 5 and 1 below
chosen percents; defaults = the earlier bands) and life comes first (`Vitals.LifeFirst`, on: it cuts any speech and
nothing cuts it for 2 s) ([vitals](../vitals-api.md#configurable-steps-and-life-first-2026-10-11-user-request)). Unheard.
Earlier, 2026-10-11 11:18: wall tones rebuilt in the Grimdark style as an alternative or companion to the radar
(mod menu "Wall tones", off by default): a soft steady tone per screen direction, louder as a wall comes closer
((1 - d/12 m)²), high ahead, low behind, mid in each ear, the farthest of three lanes per direction; about 6 dB under
Grimdark ([wall tones](../navigation-radar.md#wall-tones-2026-10-11)). Unheard.
Earlier, 2026-10-11: route legs: with `Exploration/RouteLegs` above 0 (mod menu, 4 by default, user choice) a detour's
scanner readout lists its stretches by direction with climbs and descents, the last one the way in
([legs](../exploration-mode.md#route-legs-2026-10-11-optional)); committed 8465b53, unheard.
Earlier, 2026-10-11 11:07: the user confirms the wall bump and silent footsteps offline too (earlier game; that
log was overwritten, so the `Actor` source line is unseen) and chooses to keep the radar as it is.
Earlier, 2026-10-11 11:04: second trace (235 cues, 95 flips): the flips are mostly real pillars, props and gaps
passed at about 6 m/s; neither shadow variant removed most of them and both lost real openings, so the live radar is
unchanged and the shadow is removed; event lines stay ([decision](../navigation-radar.md#second-trace-and-decision-2026-10-11-1100)).
The user says the bump and the silent footsteps help a lot (online).
Earlier, 2026-10-11 09:49: the user confirms online that the wall bump sounds and the footsteps stop (offline not
tried). A short first trace (14 cues): 2 of 3 flips were a live ray grazing the wall the player touched, absent from
the shadow; the shadow now has two variants, the moved origin alone and the three lanes, to tell which is needed
([findings](../navigation-radar.md#first-trace-2026-10-11-0945)). Waiting for a session with more walking.
Earlier, 2026-10-11 09:30: radar trace for a diagnosis session — every generated cue logged with time, flip
interval, edge distance and its last 0.4 s of depths, and a silent shadow reading (three lanes from an origin moved
off a touching wall) logged beside it; no audible change ([trace](../navigation-radar.md#radar-trace-2026-10-11)).
Waiting for the user's play session; the shadow is temporary.
Earlier, 2026-10-11 09:19: wall bump — a thud from the pushed side when the stick walks the player into a wall
and they stop, and the character's footsteps silenced while pushing (no hook: the foot trigger's emitter is detached),
offline and online; `[Reactive radar] WallBump`, `WallBumpVolume`, `MuteFootstepsAtWalls`, glossary `WallBump`
([bump](../navigation-radar.md#wall-bump-2026-10-11)). Outside radar proposals reviewed against the 2026-10-10
log; no radar change yet ([review](../navigation-radar.md#review-of-outside-proposals-and-the-2026-10-10-log-2026-10-11)). Unheard.
Earlier, 2026-10-11: in-game settings menu with every option, a glossary of the mod's 38 sounds and per-kind volume
and distance (L1 while Create or L3 is held, Ctrl+F1; [menu](../mod-menu.md),
[levels](../world-object-sounds.md)); a release tester's report: scanner readouts and the beacon follow the explored
route ("260 steps by route, head down"), goals and arrival need a reachable point (the Fortress Walls storerooms)
([routes](../exploration-mode.md#route-aware-directions-and-reachable-goals-2026-10-11-tester-report)); mod button
Square = life, mana, level and experience, Triangle = gold and progress, Circle repeats the scanner entry; breakables in
the scanner ([layout](../exploration-mode.md#2026-10-11-tester-report-mod-button-layout-and-breakables)); visited minimap rooms
count as explored ground for routes ([rooms](../exploration-mode.md#visited-minimap-rooms-count-as-explored-2026-10-11)); separate
life/mana announcement options ([vitals](../vitals-api.md)); shrine names and effects ([shrines](../map-landmarks.md)).
Installed (game closed). Unheard; checks in [WHATS_NEXT.md](handoffs-2026-10-10-to-11.md).
Earlier, 2026-10-10 night: first report from a player outside the project; every item addressed. Name field echoes
typing ([echo](../character-name-reading.md#typing-echo-2026-10-10-user-report)); a lone dialogue response
repeats on a direction push and `[Dialogue] SpeakNpcLines` (default on) can silence voiced NPC speech
([dialogue](../npc-subtitles.md#optional-silence-for-npc-speech-2026-10-10-user-report)); Ctrl no longer arms
the intro skip, by polling, no hook ([intro](../runtime-feedback.md#intro-skipped-by-screen-reader-keys-2026-10-10-user-report));
"Entering …"/"Portaling to …" spoken ([transitions](../zone-reading.md#transition-pop-ups-2026-10-10-user-report));
character sheet summary ([sheet](../character-sheet.md#upper-half-summary-2026-10-10-user-report)); details
requests drop the position, `[Menus] AnnouncePositions`, keyword explanations, skill level and progress
([passives](../passive-reading.md#details-request-list-positions-and-keyword-text-2026-10-10-user-report),
[skills](../skill-tree-navigation.md#details-request-keyword-text-and-skill-level-2026-10-10-user-report));
inventory moves by row and column ([grid](../inventory-drop-focus.md#cell-based-grid-navigation-2026-10-10-user-report));
no false "higher level", towns fully routable, shrines and gold piles listed on screen
([scanner](../exploration-mode.md#2026-10-10-user-report-levels-towns-shrines-gold)); loot, landmarks and
enemies audible to the screen edge ([sounds](../world-object-sounds.md#2026-10-10-user-report-on-screen-objects-are-audible),
[enemies](../enemy-cues.md#2026-10-10-user-report-on-screen-enemies)). Installed (game closed). Unheard; checks in [WHATS_NEXT.md](handoffs-2026-10-10-to-11.md).
Earlier, 2026-10-10 morning: on pads other than DualSense/DualShock 4, L3 is the mod button (their Select opens
the controller menu); the overlay map is off on L3 in gameplay only, menus keep L3 ([details](../exploration-mode.md#l3-as-the-mod-button-on-non-playstation-pads-2026-10-10)).
README rewritten as player documentation for the first public test release. Installed. Unverified with an Xbox pad.
Earlier, 2026-10-10: world map says where the active main quest is, read live from quest state
([main quest](../waypoint-map.md#main-quest-on-the-map-2026-10-10)); login chat language and region and the
Settings language dropdown name their option ([rows](../settings-reading.md#untyped-dropdown-rows-language-and-region-2026-10-10-build-25816319));
mod speech follows a Settings language change live (verified natively, [localization](../localization.md)). Confirmed by the user.
Earlier, 2026-10-09 late night: equipment loops -3 dB, radar cues +3 dB (user request, combat masked the radar)
([levels](../sound-design.md)). Installed. Unheard.
Earlier, 2026-10-09 late night: rune, glyph and shard clicks take the one-shot headroom (were 10-15 dB under
gear) and each loot kind keeps a voice in a pile; shrines recognized by sounds and landmarks through the shrine manager
and visuals creator ([levels](../sound-design.md), [voices, shrines](../world-object-sounds.md)). Installed. Unheard.
Earlier, 2026-10-09 late night: generated caves (rift-beast nest from a fisura) — the scanner no longer lists the
parent scene's rooms or places; cave entrance and exits are named, listed as exits and sound like exits
([caves](../exploration-mode.md#generated-caves-2026-10-09)). Installed after the game closed. Unheard.
Earlier, 2026-10-09 night: mod speech in all ten game languages (French, German, Brazilian Portuguese, Polish,
Russian, Korean, Simplified Chinese, Japanese added with the game's own terms; Japanese `jp` recognized)
([localization](../localization.md)). Unheard.
Earlier, 2026-10-09 evening: the world-map list shows everything a sighted player sees: markers, icons, End of Time islands
([whole map](../waypoint-map.md#the-whole-map-as-a-sighted-player-sees-it-2026-10-09-user-request)). Unheard.
Earlier, 2026-10-09 afternoon: world-map list includes locked waypoints again (user request); the era name is no
longer cut by the place the map focuses after LB/RB ([map](../waypoint-map.md#counts-era-and-region-names-2026-10-09-user-report-2-de-15-with-about-5-places-eras-silent)). Unheard.
Earlier, 2026-10-09 11:27: the focused inventory item is no longer re-read when an online sync rebuilds the grid a few
seconds after a drop or equip ([details](../inventory-drop-focus.md#refresh-after-an-online-sync-2026-10-09)). Unheard.
Earlier, 2026-10-09 midday: world-map list counts only unlocked travel points, eras are spoken on LB/RB with
localized names ([counts](../waypoint-map.md#counts-era-and-region-names-2026-10-09-user-report-2-de-15-with-about-5-places-eras-silent)). Unheard.
Earlier, 2026-10-09 later: world map — with the quests hidden (Square), D-pad up/down snap from place to place
region by region with "N de M"; era tabs say title and position; hiding/showing quests is spoken
([map](../waypoint-map.md#list-navigation-with-the-quests-hidden-2026-10-09)); the epoch mastery panel
(Knowledge of Orobyss entry, timeline points, completion and travel) is read ([panel](../waypoint-map.md#epoch-mastery-panel-knowledge-of-orobyss-2026-10-09)). Unheard.
Earlier, 2026-10-09: radar openings are dynamic — past a wall's edge into space that goes on, from 3 m, so narrow
passages count and receding walls or niches do not ([radar](../navigation-radar.md#dynamic-openings-2026-10-09)).
Earlier, 2026-10-08 late night:
scanner targets on another floor say so; areas name their era when it changes ([eras](../zone-reading.md)). Unheard.
Earlier, 2026-10-08 night: equipped idols reachable and read ([idols](../idols.md)); rare/champion
enemies named with their class, elite cue and life narration ([classes](../enemy-class.md)); scanner moved to
Create + right stick and minion orders spoken ([minions](../minion-commands.md)); notes and lore records use
the tome loop instead of the NPC cue ([notes](../natural-world-sounds.md#notes-lore-records-and-paintings-2026-10-08)). All unheard.
Earlier, 2026-10-08 evening (Claude session, user away; installed after the game closed, all unheard):
ground loot sounds by rarity and type, shrines/time rifts/Nemesis get loops and names, duplicate WAVs removed
([sounds](../world-object-sounds.md)); cosmetics tab read ([details](../cosmetics-reading.md));
the focused inventory item is no longer re-read after an online sync ([details](../inventory-drop-focus.md#re-reading-after-an-online-sync-2026-10-08));
automatic quest updates speak online again ([details](../quest-updates.md)); the co-op partner is no longer
named on every radius crossing ([details](../nearby-player-names.md)); B10 arrival names the exit back
([details](../exploration-mode.md)). See [WHATS_NEXT.md](handoffs-2026-10-07-to-09.md).
Earlier that day (Claude session, user away): physical keyboard types from the first key once Cross opens
the screen keyboard, Enter/Escape leave the field ([details](../character-name-reading.md));
unread menus covered: [endgame panels](../endgame-panels.md) and [faction/vendor/service panels](../faction-vendor-panels.md);
the scanner lists every enemy on screen and "cadáver" is now "última muerte" ([details](../exploration-mode.md));
gold pickups are spoken ("50 de oro", [details](../vitals-api.md#gold-pickups-2026-10-08)); level ups, new
points and Create+Circle / Ctrl+L status ([details](../progression.md)). Later the same day: offline skills read
"Equipada" and bar slots again (a gate on `ComboAbilityList.HasInitialised`, set only after an ability is used;
[details](../skill-assignment.md)); Weaver tree, Forgotten Knights timelines, Observatory prophecies, Bazaar
listings, Ladder rows and Morditas ritual buttons are read. Afternoon: dropdowns everywhere read "N de M" and
selected state and say a new value once; Bazaar my stall and listing form; Observatory lens effects; other players
say level (and a friend's character name) in the scanner and on approach ([details](../nearby-player-names.md)).
Installed after the user closed the game; all unheard; 61 host suites pass.
Earlier, 2026-10-07 evening: game build 25764382. Online exploration memory now saves
(key had no character identity online); inventory no longer jumps to the last item (hidden pointer hover);
crafting materials, "Regalar objeto" gifting, the game guide article and stash tabs are read
([inventory](../inventory-drop-focus.md), [crafting](../crafting-reading.md),
[gift](../social-reading.md), [guide](../guide-reading.md), [exploration](../exploration-mode.md)).
All unheard. Earlier 2026-10-07: co-op works again after restarts. Online skills now say
Equipada/No equipada and action-bar slots read their skill (the online root has no `Actor`;
[details](../skill-assignment.md#online-equipped-slots-2026-10-07-build-25711439)). New-character
checkboxes, Normal/Difícil and the realm banner speak their state; either mode button flips the mode
([details](../creation-menu-reading.md)).
Earlier, 2026-10-06: first co-op session worked (invite, accept, portal). Fixed: the
joining player's mod losing its own character ([details](../multiplayer-local-player.md)) and the
"Grupo" party overview reading raw names ([details](../social-reading.md)); listening pending.
Earlier, 2026-10-05 latest: L3/R3 were still silent: the game draws its older
tooltip, now read too, with a log line per tooltip mode ([details](../item-comparison.md#older-tooltip-2026-10-05)).
The forge opens with focus on the inventory: it is now announced there with "L2 entra en la forja", and
Square's move or refusal is spoken ([details](../crafting-reading.md#forge-from-the-inventory-2026-10-05)); listening pending.
Earlier, 2026-10-05 late: L3/R3/both tooltip modes ([details](../item-comparison.md#controller-modes-2026-10-05));
forge grid reader ([forge](../crafting-reading.md#controller-forge-2026-10-05)).
Earlier, 2026-10-05 night: the inventory and every gold vendor (shop, gambler, faction
and other vendors) say the gold on opening and after a purchase or sale ([details](../vitals-api.md#gold-2026-10-05)); listening pending. Create+Triangle /
Ctrl+G reads the gold in gameplay (**user confirms it works**).
Earlier, 2026-10-05 evening: the passive mastery banner is a list (base class, then
masteries, "N de M"), says which tree is shown or that Cross opens it, and no longer speaks twice
([details](../passive-reading.md#mastery-banner-as-a-list-2026-10-05)); **user confirms it works**.
Earlier, 2026-10-05: passive trees follow the skill-tree rules — exits only
from the first column, column labels with their point threshold, quiet open nodes, points left and
opened columns after a point, refusals on Cross ([details](../passive-reading.md#reading-like-the-skill-trees-2026-10-05));
**user confirms it works**.
Earlier, 2026-10-05: skills can now be modified by ear — Up from a tree's root
reaches Especializar/Respec, trees speak specialised state, unspent points and point removal mode,
and slot selection is announced ([details](../skill-tree-navigation.md#modifying-a-skill-with-a-controller-2026-10-04-static-analysis));
**user confirms it works**; despecialising (Respec → Olvidar especialización) not yet heard.
Earlier, 2026-10-04 afternoon: Ctrl/Shift/Insert no longer drop controller mode
and menu focus; the Skills panel, passive trees and specialization trees navigate as grids (row,
column or branch named on entry, "N de M" inside it). **User confirms it works perfectly** (game 1.5.1.2);
new friend ZIP built; see [WHATS_NEXT.md](handoffs-2026-10-03-to-04.md).
Earlier that day: list navigation with positions for passive trees,
skill trees and the backpack; a navigation-hook crash fixed and three similar hooks made safe;
before that, the exploration scanner now has the D2R categories,
speech, new-place announcements and room sounds; earlier that night, unexplored rooms from the
game's minimap, radar cues no longer waiting behind other sounds and the opening mark; see
[WHATS_NEXT.md](handoffs-2026-10-03-to-04.md).
Earlier, 2026-10-04: menu fixes from the user's report — map travel
speech, passive trees/mastery overview and skill strip, inventory focus after drops,
equipment comparison, NPC lines no longer cut by the response menu. Earlier, 2026-10-03: Spam fixes (vitals, places/NPCs, generic
modals, settings), D2R ports (potions, effects, boss life), enemy scan and audio cues, world-map
waypoints, character tiles and localized button names; see [WHATS_NEXT.md](handoffs-2026-10-03-to-04.md).
All 61 host suites pass (2026-10-08); the rebuilt plugin is installed for Steam **25764382**.
Startup, online play and listening on this build still need in-game validation.
