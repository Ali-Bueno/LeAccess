# Route trace (turn-by-turn speech and turn countdown)

Fork issue: ATGillespie25/LeAccess#11. Status: speech built 2026-12-13 (phase one) and covered by tests, not yet heard
in game; the countdown is not built.

The trace speaks the beacon's route one stretch at a time as the player walks, and an optional countdown sound marks
the approach to each turn. It's an alternative or companion to the beacon's pings. Pings carry direction mostly
through stereo panning, which tells a one-eared player almost nothing, and repeating them constantly is tiring. With
the beacon's `Volume` at 0, the trace and countdown are meant to be enough to navigate by. The trace moves nothing and
is speech and sound only.

## Routing

The trace never plans a route itself. `BeaconState.Tick` plans a fresh route from the player every
`RouteRefreshSeconds` (0.4 s), because doors, world events, the growing explored map and the switching of openings
all change the route. The trace reads the beacon's current path, straightens it into corners with
`ExploredMap.Corners` (the same straightening the scanner's stretch readout uses), and compares those with the corners
it already holds.

- Corners are matched by position, within about a cell. Directions are only what gets spoken: the eight screen
  sectors flip near a boundary, so they aren't a reliable way to tell corners apart.
- If the fresh corners match the tail of the held ones from the same point, nothing has happened. If they match from
  further along, the player has passed a corner. If they don't match, the route has changed. A mismatch must persist
  for a short grace period before it counts, so that grid noise when straightening corners doesn't sound like a
  change.

## Speech

What the trace says for each event. The short version: the trace says only a direction and a step count, and only
when the direction the player should walk changes.

| Event | Speech | Key |
| --- | --- | --- |
| Guidance starts with the trace on | current stretch: "left 12 steps" | `exploration.route_leg` |
| Reaching a corner (at the speech lead distance) | the next stretch: "up 8 steps" | `exploration.route_leg` |
| Route changes and the current direction changes | the new current stretch | `exploration.route_leg` |
| Route changes, same direction | nothing (logged) | |
| Stretch changes floor | "up 8 steps, going up" | `exploration.route_leg_up` / `_down` |
| Arrival, route lost, dead end, known route | nothing from the trace; the beacon already speaks these | |
| Straightening the route fails | "Trace unavailable", once per guidance | `exploration.trace.unavailable` |

The trace uses one form for all of these. A new direction is the instruction to turn, so it isn't prefixed with
"turn". "rerouting" isn't said either: the player needs the new direction, not the fact that the route changed.
Stretches under one step aren't spoken, and consecutive stretches in the same direction are joined, as `RouteLegs`
already does. Trace speech queues and never interrupts, so combat speech takes priority. A missed stretch can be heard
again with the repeat query. Every speech the trace deliberately skips writes a `[Route trace]` log line saying why.

Repeat query: a chord of its own, mod button + R2 on the pad and Ctrl+Numpad 0 on the keyboard
(`ExplorationCommand.RepeatStretch`); Circle and Ctrl+Numpad 5 keep repeating the selected scanner entry.

## Countdown

There are evenly spaced beeps on the way to each corner, each higher in pitch than the one before, so that the last
one means "turn now" even when heard with one ear. They fire by distance, not time: if the player stops, they stop.
The sound is distinct from the beacon ping and is made with the mod's NAudio synthesis.

## Settings (`[Exploration beacon]`)

The trace's options, all in the beacon's config section and on the mod menu's beacon page. The trace is off by
default, because it's an optional mode.

| Option | Default | Meaning |
| --- | --- | --- |
| `RouteTrace` | off | speak the route stretch by stretch |
| `TraceSpeechLead` | 0 steps | how far before a corner its stretch is spoken; 0 is at the corner |
| `TraceCountdownBeeps` | to be decided when tuned by ear | beeps before each corner; 0 turns the countdown off |
| `TraceCountdownDistance` | to be decided when tuned by ear | steps before the corner that the first beep plays |

Until the countdown exists, the speech plays at the corner by default.

## Implementation (phase one: speech)

`RouteTrace` (`Exploration/RouteTrace.cs`) holds the trace's logic and uses no game types, so
`LeAccess.Exploration.Tests` compiles it directly. `TraceView` carries what it measures with: the camera's forward and
right, one step (the body width, as the scanner counts it), one floor (`NavMeshWalkability.LevelHeight`) and the lead.
`ExplorationBeacon.UpdateTrace` runs on every beacon poll, right after `BeaconState.Tick`, unless that tick released
the target. It reads the route through `BeaconState.Path`, a read-only view of the path the beacon follows, and
straightens it with `ExploredMap.Corners(path, Walkability)` only when the beacon has planned a new list (every 0.4 s
while guided). Between re-plans the trace measures the live player against the corners it holds. `RouteLegs.Phrase`
is the one-stretch wording that `RouteLegs.Describe` also uses, so the trace and the scanner say a stretch the same
way. Trace speech goes through `ScreenReader.TrySpeak(text, interrupt: false)`; every beacon release goes through
`ExplorationBeacon.Released`, which ends the trace without speech.

How it decides, in order:

- Held corners. The first plan of a guidance is taken as it is. A later plan matches when its corners after the
  player line up, within the corner tolerance, with the held corners from the same point (the same number of corners)
  or from further along (fewer corners: one was passed). A match replaces the held corners at once. A plan that does
  not match is held back until the mismatch has lasted the grace period, and dropped if a matching plan comes first.
- The due stretch. That's the stretch the player is walking, or the next one once its corner is reached. A corner is
  reached when it lies no further ahead along its stretch than the lead (at least the reach radius). Once reached it
  stays reached, so stepping back doesn't bring back the old stretch. Later stretches in the same direction are
  joined to it, as in `RouteLegs.From`.
- Speech. A stretch is known by the corner that ends its first segment. The same corner means nothing has happened.
  A new corner in the direction last spoken is passed over silently, because joined stretches and same-direction
  re-routes give the same instruction. A new corner in a new direction is spoken. Under one step is never spoken.
- A new guidance key (lock or retarget) starts over and speaks its current stretch. "Trace unavailable" is said the
  first time `Corners` throws or returns nothing in a guidance; later failures in that guidance stay silent.

Repeat query: mod button + R2 or Ctrl+Numpad 0 answers with `RouteTrace.Answer` (called by
`ExplorationBeacon.StretchNow`), the due stretch with the steps left on it ("right 8 steps"). It works whenever the
beacon is locked with a route, with the trace on or off, and straightens the beacon's current path afresh (one
`ExploredMap.Corners` call) instead of using the trace's held corners. With no lock or no route it says
`exploration.trace.no_route`; if straightening fails, `exploration.trace.unavailable`. It interrupts, being a direct
query. While the mod button is held the game's R2 binding is switched off (it is ability 5), the trigger's own
Rewired element included, because a trigger is an axis element and the button suppression skips those
(`ExplorationInput.RightTriggerElement`). Not yet confirmed in game: that the template's R2 resolves to the pad
element and that the ability stays quiet.

Settings: `RouteTrace` (default off) and `TraceSpeechLead` (0 to `RouteTrace.MaxLeadSteps`, 10; default 0) on the mod
menu's beacon page, keys `menu.option.beacon_route_trace` and `menu.option.beacon_trace_lead`. The beacon's `Volume`
doesn't affect the trace.

Log lines, all `[Route trace]`:

- `corners call=N ms=.. slowest_before=.. points=.. corners=..` times `Corners` on the first 10 calls of a session,
  then on any call slower than all before it.
- `spoke reason=start|corner|passed|reroute text=.. steps=.. rise=.. turn=x,z` for each stretch spoken. `passed`
  means the beacon's re-plan dropped the corner before the player came level with it.
- `repeat text=..` for each repeat answer.
- `spoke reason=unavailable` for the one "Trace unavailable" of a guidance.
- `held reason=mismatch`, `route changed after=..s` and `suppressed reason=mismatch-cleared after=..s` for the grace
  period.
- `suppressed reason=same-direction cause=.. direction=..`, `suppressed reason=under-one-step` and
  `suppressed reason=no-route` (once while the beacon has no route) for deliberate silences.
- `ended reason=..` when guidance ends, is retargeted (`new-guidance`) or the trace is turned off.
- `speech not accepted text=..` when the screen reader refuses a line, and `straightening failed: ..` when `Corners`
  throws.

Tests, in `tests/LeAccess.Exploration.Tests/RouteTraceTests.cs`:

- `WalkTheU` walks the Burning Forest U with a real `BeaconState` re-planning from the player, and hears down, right
  and up once each.
- `JoinedStretches`, `SameDirectionReplan`, `NewDirectionMidLeg` (one speech, after the grace period), `CornerJitter`
  (corners moved up to a cell, a sideways drift between plans and a one-plan stray route stay silent),
  `TargetSwitch`, `SpeechLead`, `FloorChange`, `Unavailable` and `Repeat`.

Not yet verified in game: whether a stretch spoken a cell before the corner feels like "at the corner" at running
speed, how `Corners` costs at the 0.4 s cadence (see the `corners` log lines), and grace-period latency after a wrong
turn.

## Decisions log

- Uses one router, the beacon's, and compares positions. A second router would follow routes the beacon had already
  dropped. Ratified 2026-12-13.
- No "turn" or "rerouting" words, because they only repeat what a new direction already says. Ratified 2026-12-13.
- Floor changes keep the existing "going up" and "going down" wording. Ratified 2026-12-13.
- The countdown ships in the same PR as the speech, because the feature doesn't work as intended without it.
  Ratified 2026-12-13.
- The cue uses a rising pitch, not panning, so it works with one ear. Ratified 2026-12-13. Defaults are unratified
  until heard.
- Corners match within 1.5 cells (`RouteTrace.CornerTolerance`, 3 units). Straightening snaps corners to cell
  centres, so grid noise moves a corner by one cell, diagonals included (2.8 units). Unratified.
- A mismatch must last 0.8 s (`MismatchGraceSeconds`, two more re-plans) before it counts as a route change. One
  re-plan is too short to ride out noise, and longer delays the new direction after a wrong turn. Unratified.
- At lead 0 a corner is reached a cell short of it (`ReachRadius`), measured along its stretch rather than in a
  straight line. `Corners` already folds a corner within a cell of the player into the next stretch. A straight-line
  radius missed corners the player rounded wide, and the U test only spoke them on the following re-plan. Unratified.
- A stretch is identified by the corner ending its first segment, not by its index or by a merged stretch's end, and
  a new corner in the direction last spoken is silent. Merging by direction can split or join stretches between
  re-plans when a segment sits on a sector boundary; position identity plus the same-direction rule keeps that
  quiet. A true turn always changes direction. Unratified.
- The repeat press answers with the trace only while the selected entry is the guidance target. Otherwise browsing
  the scanner during guidance would lose its repeat. Unratified.
