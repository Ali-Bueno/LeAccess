# Route trace (turn-by-turn speech and turn countdown)

Fork issue: ATGillespie25/LeAccess#11. Status: speech (phase one) and countdown (phase two) built 2026-12-13,
covered by tests and played live that day; what was and wasn't confirmed in play is in the decisions log below.

The trace speaks the beacon's route one stretch at a time as the player walks, and an optional countdown sound marks
the approach to each turn. It's an alternative or companion to the beacon's pings. Pings carry direction mostly
through stereo panning, which tells a one-eared player almost nothing, and repeating them constantly is tiring. With
the beacon's `Volume` at 0, the trace and countdown are meant to be enough to navigate by. The trace moves nothing and
is speech and sound only.

Two ways to get it. R2 (mod button + R2, Ctrl+Numpad 0) is the trace lock: it locks the selected scanner entry in trace
mode, where the trace speaks and counts down and the beacon's pings stay off whatever its `Volume`. Cross locks in
beacon mode, where pings play as before and the trace runs only with `TraceBeaconGuidance` on.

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
- Routes are compared by their turns first: the corners where the spoken direction changes, with corners between two
  segments in one direction left out, as the speech joins those segments. So a bend that comes and goes between plans
  without changing the direction to walk is neither a route change nor a passed corner. When that comparison fails the
  corners are compared one by one, since a segment on a sector boundary can make a corner a turn in one plan and not
  the next. Only a real pass or route change counts as one; a plan that matches from the same point counts as nothing.

## Speech

What the trace says for each event. The short version: the trace says only a direction and a step count, and only
when the direction the player should walk changes.

| Event | Speech | Key |
| --- | --- | --- |
| Guidance starts with the trace on (R2 speaks it as its answer instead) | current stretch: "left 12 steps" | `exploration.route_leg` |
| Reaching a corner (at the speech lead distance) | the next stretch: "up 8 steps" | `exploration.route_leg` |
| Route changes and the current direction changes | the new current stretch | `exploration.route_leg` |
| Route changes, same direction | nothing (logged) | |
| Stretch changes floor | "up 8 steps, going up" | `exploration.route_leg_up` / `_down` |
| Arrival, route lost, dead end, known route | nothing from the trace; the beacon already speaks these | |
| Straightening the route fails (`Corners` throws, or no explored map yet) | "Trace unavailable", once per guidance | `exploration.trace.unavailable` |

The trace uses one form for all of these. A new direction is the instruction to turn, so it isn't prefixed with
"turn". "rerouting" isn't said either: the player needs the new direction, not the fact that the route changed.
Stretches under one step aren't spoken, and consecutive stretches in the same direction are joined, as `RouteLegs`
already does. Trace speech queues and never interrupts, so combat speech takes priority. A missed stretch can be heard
again with the repeat query. Every speech the trace deliberately skips writes a `[Route trace]` log line saying why.

Repeat query: Circle and Ctrl+Numpad 5 speak the current stretch with the steps left while trace speech is active for
the guidance (trace mode, or beacon mode with `TraceBeaconGuidance` on), whatever the scanner has selected; otherwise
they repeat the selected entry (`TraceGuide.Repeat`).

R2 lock (`ModCommand.TraceLock`, decided by `TraceGuide.Decide`): an entry that isn't locked is locked in trace
mode (`ExplorationBeacon.Lock(..., GuidanceMode.Trace)`, the same router, ways, arrival, route loss and retargeting as
Cross) and only its first stretch is spoken, not the "Guiding to" line; the entry locked in beacon mode switches to
trace mode and speaks its current stretch; the entry locked in trace mode cancels ("Guidance cancelled"); nothing
selected says `exploration.scanner.empty`; a refused lock says `exploration.trace.no_route`, logged with the reason.
Cross is unchanged: the same entry cancels in either mode and another entry retargets in beacon mode. Mode changes log
`[Route trace] mode=trace|beacon key=..`, and the first trace speech after an R2 start is dropped because R2 already
said it (`suppressed reason=said-by-r2`). That holds only when the R2 answer was a stretch (not "No route" or "Trace
unavailable") and the trace's next update for that guidance speaks: if the beacon waits for a route or straightening
fails first, or the guidance is released, the drop is forgotten and the trace speaks its own first stretch
(`RouteTrace.Answered`).

## Countdown

Up to three beeps on the way to each corner, each higher in pitch than the one before, so that the last one means
"turn now" even when heard with one ear. They fire by distance, not time: if the player stops, they stop. The sounds
are three bundled one-shots, `turn-far.wav`, `turn-near.wav` and `turn-here.wav` (0.1 s, mono, 48 kHz, 16-bit,
original recordings from a modular synthesizer, provenance in `Sounds/provenance.json`), played centred through the
mod's NAudio output.

- Which corner. The countdown counts to the end of the stretch that is spoken: the corner where the direction
  changes, with same-direction segments joined and a folded jog skipped, so it is silent at bends the speech passes
  over and its last beep means "turn now". The segments are joined from where the player was when the corner became
  the next one, not from the live player: walking beside the line, the bearing to a near corner can fall in the next
  stretch's sector, which moved the count to the corner after (or ended it) just before the turn. When that stretch runs to the destination there is no countdown: the
  destination is not a turn. The last turn before arrival is a turn, though: its count runs as any other, and its
  here beep sounds under the reached rule below when the corner leaves the route. It ignores the speech lead, so with a lead the next stretch is spoken early and the count
  still runs to the corner.
- Distance. How far that corner lies ahead along the stretch: along the segment the player is on (the same
  `RouteTrace.Ahead` the speech uses, from the trace's held corners), plus the segments after it up to the corner.
  The last beep, "here", fires at the reach radius, the same reach the speech uses at lead 0. The earlier ones are
  spaced evenly back from it to `TraceCountdownDistance` steps (never closer than the reach radius).
- Which files. With three beeps all three play: far, near, here. With fewer the last files are used, so the final
  beep is always `turn-here`: two beeps are near and here, one beep is here.
- Once per corner. Each beep fires once for a corner, so distance jitter backward never refires it. A corner is the
  same corner while it stays within the trace's corner tolerance, so re-plans that nudge it keep the count. A corner
  the countdown has not seen before starts a fresh count, and the beeps whose distance is already behind it count as
  spent and do not play late. Walking fast across several distances in one look plays only the latest beep.
- Reached at a re-plan. `Corners` drops a corner within one cell of the player, which is also the reach radius, so
  the corner can leave the route on the tick the player crosses it, before the countdown's last look. The cause comes
  from the trace's own matching, never from distance: the beacon tells the countdown the corner was passed only when
  `RouteTrace.Passes` advanced and `Reroutes` did not, meaning the fresh corners matched the held tail from further
  along. Then a corner that vanishes unplayed counts as reached when its last measured distance was within
  `TurnCountdown.ReachedAtReplan`: the reach radius plus the travel of one 0.4 s re-plan at `FastestWalkSpeed` (8
  units a second, an estimate not yet checked in play). Its here beep sounds, and the next stretch is spoken as
  usual. This holds when the corner's next stretch runs to the destination too (`TurnCountdown.Ended`). Passed but
  last measured further out, the player cut the corner early and the countdown is dropped as `passed-early`. A route
  change, a mismatch that outlasted the grace period, never plays here, however near the corner was: the old
  corner's countdown is dropped and logged `reason=reroute`, since a turn-now for a corner no longer on the route is
  a false instruction.
- Resets. Turning the trace off, losing the route, a release or a new guidance, or turning the beeps to 0, forgets the
  corner. After that the next corner seen is new.

## Short stretches (folding)

After a reroute the trace sometimes spoke a tiny current stretch ("up 2 steps", "up and left 2 steps") and then the real
one straight after. A current stretch under `ShortStretchSteps` (4) is now folded into the next: the next stretch is
spoken instead. It folds only when the straight line from the player to the corner after the short stretch is clear on
the NavMesh, the same `Clear` test the route straightening uses (`ExploredMap.StraightClear`, passed into `RouteTrace`
as a delegate so the file stays game-free). When that line is blocked the short stretch is kept and spoken, because a
short jog can be what gets you past a wall's end. The start stretch, the trace and `RouteTrace.Answer` (Circle and R2)
share one decision, so all three agree. Logged once per decision as `[Route trace] folded steps=N reason=clear-line
corner=x,z` and `[Route trace] kept-short steps=N reason=blocked corner=x,z`. A route's last stretch is never folded,
as nothing follows it. The countdown follows the fold: a folded jog's corner gets no beeps, and the count runs to the
end of the stretch that is actually spoken. A kept (blocked) short stretch keeps its countdown.

The decision is made once per stretch, the first time it is seen, and kept by its corner (the corner ending the
stretch and the one after it, matched within the corner tolerance) for as long as that stretch is on the route, across
passed corners and route changes alike; a new guidance forgets them all. So a line test that flickers near a wall's end cannot speak the jog and the next stretch by turns, and
the fold holds when the player reaches the jog's corner. A stretch first seen four steps or longer is recorded as not
folding, so walking up to an ordinary corner does not turn it into a jog: its next stretch is still spoken at the
corner and its countdown keeps the "here" beep. Reroutes are covered: the player is off the held
route, so the jog's end can lie more than the reach radius away although the jog is 2 steps, and the same decision
folds it when the line is clear (test `RerouteJog`). The earlier log predates folding, so it shows the unfolded
behaviour (`reroute text=up 2 steps` then `corner text=up and right 16 steps`); check for `folded` lines after the next
live session.

Evidence, first live session: the countdown beeps fired at 2.9, 2.5 and 2.0 units before the corner, so the whole
countdown spanned about a unit; `TraceCountdownDistance` now defaults to 9 steps (1 to 30). The tiny current stretches
after reroutes were the folding case above.

## Settings (`[Exploration beacon]`)

The trace's options, all in the beacon's config section and on the mod menu's beacon page. Beacon-mode tracing is off
by default, because it's an optional mode; R2 guidance always traces.

| Option | Default | Meaning |
| --- | --- | --- |
| `TraceBeaconGuidance` | off | also trace guidance started with Cross (R2 guidance always traces) |
| `TraceSpeechLead` | 0 steps | how far before a corner its stretch is spoken; 0 is at the corner |
| `TraceCountdownBeeps` | 3 (0 to 3) | beeps before each corner; 0 turns the countdown off |
| `TraceCountdownDistance` | 9 steps (1 to 30) | steps before the corner that the first beep plays |
| `TraceCountdownVolume` | 100 (0 to 200) | percent of the beeps' own volume |

The countdown runs only while trace speech is active. Its volume and its output are its own: the beacon's `Volume` at 0
leaves it audible. It is scaled by the master volume at the output like every mod sound, and the three sounds have
glossary entries (`TurnFar`, `TurnNear`, `TurnHere`) with "Listen" previews on the beacon page, played at the
countdown volume. The volume's default is untuned.

## Implementation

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
  first time straightening fails in a guidance: `Corners` throws, or there is no explored map to straighten with
  (`ExploredMap.Corners` never returns null or an empty list for a non-empty path). A result with fewer than two
  corners is ignored and the trace keeps what it holds. Later failures in that guidance stay silent.

Stretch query: Circle or Ctrl+Numpad 5 while tracing (and the R2 start) answer with `RouteTrace.Answer` (called by
`ExplorationBeacon.StretchNow`), the due stretch with the steps left on it ("right 8 steps"), never fewer than one
("right 1 step"). It works whenever the
beacon is locked with a route, and straightens the beacon's current path afresh (one
`ExploredMap.Corners` call) instead of using the trace's held corners. With no lock or no route it says
`exploration.trace.no_route` (also when the route has no direction to give at all, such as a lone corner under the player); if straightening fails, `exploration.trace.unavailable`. It interrupts, being a direct
query. While the mod button is held the game's R2 binding is switched off (it is ability 5), the trigger's own
Rewired element included, because a trigger is an axis element and the button suppression skips those
(`PadTemplateReader.TriggerElement`, for both triggers). Each pad's element is looked up when the mod button goes down and logged
when it changes (`[Exploration input] RightTrigger element pad=N element=N`). A pad whose template gives no R2
element can't have the ability held back, so a command on that trigger under the mod button does nothing there except say "Route trace unavailable on this pad" (`controls.unavailable`); the pad gets one warning with the reason (`[Exploration input] RightTrigger unavailable on pad=N: ..`). The keyboard chord is unaffected. `PadResolution.Unguarded` carries it.

Settings: `TraceBeaconGuidance` (default off) and `TraceSpeechLead` (0 to `RouteTrace.MaxLeadSteps`, 10; default 0) on the mod
menu's beacon page, keys `menu.option.beacon_trace_guidance` and `menu.option.beacon_trace_lead`. The beacon's `Volume`
doesn't affect the trace; in trace mode pings are off whatever it is. The countdown's keys are `menu.option.beacon_trace_beeps`, `beacon_trace_distance` and
`beacon_trace_volume`, with `menu.value.beeps_off` for 0 beeps and `sound.TurnFar`, `sound.TurnNear` and
`sound.TurnHere`.

Countdown code. `TurnCountdown` (`Exploration/TurnCountdown.cs`, no game types) decides which beep is due:
`Update(corner, ahead, stepLength, beeps, distanceSteps)` returns the sound index (0 far, 1 near, 2 here) or -1.
`RouteTrace.TryNextTurn` gives it the held route's next turn and its distance. `TurnCountdownAudio` loads the three
embedded one-shots (`Sounds\*.wav` is embedded by the project, resource names `LeAccess.Sounds.turn-*.wav`), builds
centred stereo at the volume and plays it on its own `RadarAudioOutput` ("Turn countdown"); the beacon queues a beep
from `UpdateTrace` and the audio plays it each frame next to `BeaconAudio.Play`. A newer beep replaces one still
waiting. `CountdownBeeps` (in `TurnCountdown.cs`, no game types) tracks what became of each beep: it logs
`[Route trace] countdown sound=N ahead=.. turn=x,z` only when the beep plays, and `[Route trace] countdown not-played
sound=N reason=load-failed|volume-off|replaced|silenced ..` when it does not. The first time in a session a beep can't
play because its sound failed to load, "Countdown sounds unavailable" is said
(`exploration.trace.countdown_unavailable`).

Log lines, all `[Route trace]`:

- `corners call=N ms=.. slowest_before=.. points=.. corners=..` times `Corners` on the first 10 calls of a session,
  then on any call slower than all before it.
- `spoke reason=start|corner|passed|reroute text=.. steps=.. rise=.. turn=x,z` for each stretch spoken. `passed`
  means the beacon's re-plan dropped the corner before the player came level with it.
- `repeat text=..` for each repeat answer.
- `spoke reason=unavailable` for the one "Trace unavailable" of a guidance.
- `held reason=mismatch`, `route changed after=..s corners=N was=N held=x,z .. fresh=x,z ..` and
  `suppressed reason=mismatch-cleared after=..s` for the grace period. `held` and `fresh` list the held and the new
  corners, so a log shows what changed.
- `suppressed reason=same-direction cause=.. direction=..`, `suppressed reason=under-one-step` and
  `suppressed reason=no-route` (once while the beacon has no route) for deliberate silences.
- `ended reason=..` when guidance ends, is retargeted (`new-guidance`) or the trace is turned off.
- `speech not accepted text=..` when the screen reader refuses a line, and `straightening failed: ..` when `Corners`
  throws.
- `countdown sound=N ..` for a beep that played, `countdown not-played sound=N reason=..` for one that did not.
- `folded steps=N reason=clear-line corner=x,z` and `kept-short steps=N reason=blocked corner=x,z`, once per fold
  decision.
- A here beep played for a corner that vanished as the player reached it adds `reason=reached-at-replan` to the
  `countdown sound=2` line, with that corner and its last measured distance.
- `countdown skipped sound=2 reason=.. turn=x,z` when a countdown is dropped before its last beep. Log only, no
  sound. `TurnCountdown.TakeSkip` reports it; the beacon names the reason from `RouteTrace.Passes` and `Reroutes`.

Tests, in `tests/LeAccess.Exploration.Tests/RouteTraceTests.cs`:

- `WalkTheU` walks the Burning Forest U with a real `BeaconState` re-planning from the player, and hears down, right
  and up once each.
- `TurnCountdownTests.cs` walks toward a corner and hears far, near and here once each at the right distances; jitter
  and a drifting corner refire nothing; a corner switch resets the count and beeps already passed don't play late;
  two and one beeps use the last files; zero beeps is silent; a dropped countdown reports one skip; a corner that
  vanishes within the margin sounds here and is no skip, one cut well early is still a skip.
- `HereAtTheCrossing` walks straight at a corner with the re-plan landing on every tick near the crossing in turn,
  and hears far, near and here once each. `Trip` drops corners at a full cell, as `Corners` does.
- `JoinedStretches`, `SameDirectionReplan`, `NewDirectionMidLeg` (one speech, after the grace period), `CornerJitter`
  (corners moved up to a cell, a sideways drift between plans and a one-plan stray route stay silent),
  `TargetSwitch`, `SpeechLead`, `FloorChange`, `Unavailable` and `Repeat`.
- Walks with the countdown listening (`Trip`): `SilentBendCountdown` (the count runs past a silent bend to the real
  turn), `FoldHoldsAtTheJog` (the fold and its countdown hold at the jog's corner, one line test),
  `FoldOntoTheDestination` (no countdown to the destination), `FlickeringLine` (a flickering line test is decided
  once; a long stretch walked up to its corner is never line-tested) and `AnsweredStart` (the R2 drop is forgotten
  after waiting, a failed straightening or a release).
- `TurnCountdownTests.Outcomes`: played and not-played beeps and the once-a-session unavailable speech.
- Replays of the third live session (`Replay`): `StraightChurn` (a straight route gains and loses a same-direction
  corner every four plans while it is walked: no route change, no pass, nothing spoken), `ChurnWalk` (a route change,
  then churn on the stretch to a turn whose line clears 4.5 units out, as on open ground: one reroute counted, each turn
  spoken at its corner with far, near and here, no fold decided on the approach) and `BesideTheLine` (walking a body
  width beside the line toward a 45-degree turn: far, near and here, none dropped).

Not yet verified in game: whether the countdown's distances and default of three beeps feel right at running speed,
whether the 0.1 s sounds are loud enough at 100 against combat audio, whether a stretch spoken a cell before the corner feels like "at the corner" at running
speed, how `Corners` costs at the 0.4 s cadence (see the `corners` log lines), and grace-period latency after a wrong
turn.

## Decisions log

- Uses one router, the beacon's, and compares positions. A second router would follow routes the beacon had already
  dropped. Decided 2026-12-13.
- No "turn" or "rerouting" words, because they only repeat what a new direction already says. Decided 2026-12-13.
- Floor changes keep the existing "going up" and "going down" wording. Decided 2026-12-13.
- The countdown ships in the same PR as the speech, because the feature doesn't work as intended without it.
  Decided 2026-12-13.
- The cue uses a rising pitch, not panning, so it works with one ear. Decided 2026-12-13. Defaults heard in play the
  same day (see the countdown entry below).
- Corners match within 1.5 cells (`RouteTrace.CornerTolerance`, 3 units). Straightening snaps corners to cell
  centres, so grid noise moves a corner by one cell, diagonals included (2.8 units). Confirmed in play 2026-12-13
  (two live sessions, played without objection).
- A mismatch must last 0.8 s (`MismatchGraceSeconds`, two more re-plans) before it counts as a route change. One
  re-plan is too short to ride out noise, and longer delays the new direction after a wrong turn. Confirmed in
  play 2026-12-13 (two live sessions, played without objection).
- At lead 0 a corner is reached a cell short of it (`ReachRadius`), measured along its stretch rather than in a
  straight line. `Corners` already folds a corner within a cell of the player into the next stretch. A straight-line
  radius missed corners the player rounded wide, and the U test only spoke them on the following re-plan. Confirmed in play 2026-12-13 (two live sessions, played
  without objection).
- A stretch is identified by the corner ending its first segment, not by its index or by a merged stretch's end, and
  a new corner in the direction last spoken is silent. Merging by direction can split or join stretches between
  re-plans when a segment sits on a sector boundary; position identity plus the same-direction rule keeps that
  quiet. A true turn always changes direction. Confirmed in play 2026-12-13 (two live
  sessions, no repeated or missed stretch reported).
- The countdown has its own volume and output, because the beacon's `Volume` at 0 is the setup the trace is meant for.
  The beep distances are spaced between the reach radius and `TraceCountdownDistance` steps. The default of 3 beeps
  over 9 steps was confirmed in play 2026-12-13: the log shows beeps at about 8.9, 5.2 and 1.9 units and the player
  reported it working. The separate output was confirmed in the same play (beeps heard in trace mode, where pings
  are off). The volume setting's default is untuned.
- R2 starts trace-mode guidance. Decided 2026-12-13 and confirmed in play that day: it is the trace lock, working like
  Cross (the same entry cancels), with Circle repeating the current stretch while tracing. `RouteTrace` became `TraceBeaconGuidance`; unreleased, so no
  migration.
- The repeat query never says "no route" when a route exists; under one step left it reads as one step.
  Decided 2026-12-13.
- Superseded 2026-12-13: the first version had Circle answer with the trace only while the selected scanner entry was
  the guidance target. Browsing the scanner then silently changed what Circle answered. Circle now repeats the
  current stretch whenever trace speech is active, as in the R2 entry above.
- Short stretches fold only when the line past them is clear. Decided 2026-12-13. A current stretch under four steps is
  skipped in favour of the next when the straight NavMesh line from the player to the corner after it is clear, and
  spoken when blocked, since some short jogs are what get you past a wall's end.
- Short jogs whose line is blocked are kept and spoken. Confirmed in play 2026-12-13: two `kept-short reason=blocked`
  lines in live play, no objection. Folding itself (the clear-line case) is covered by tests. Not yet seen in play:
  no `folded` line has appeared in a live log.
- Holding the mod button suppresses the game's R2 (ability 5), the trigger's Rewired element included. Confirmed in
  play 2026-12-13: the player confirmed mod button + R2 does not cast ability 5. A pad whose R2 element can't be
  found gets no R2 trace lock (it says "Route trace unavailable on this pad"), because there the chord would also cast ability 5.
  Decided 2026-12-13.
- A countdown dropped before its last beep (the player passed the corner early, the route changed or ended) logs
  `[Route trace] countdown skipped sound=2 reason=passed-early|reroute|corner-switch|route-ended|ended turn=x,z`, and
  nothing is played or spoken, so a missing "here" beep can be told from a countdown that never ran.
- The fold is decided once per jog corner, the first time its stretch is seen, and kept until the route changes. A
  stretch first seen four steps or longer never folds. Re-deciding every tick let a flickering line test alternate
  the speech and moved the countdown's corner, and let a corner walked up to become a jog, speaking its next stretch
  about four steps early and losing its "here" beep. Decided 2026-12-13. Not yet seen in play.
- The countdown counts to the end of the spoken stretch (where the direction changes, after folding), never to the
  destination, and independently of the speech lead. Decided 2026-12-13. Not yet seen in play.
- Third live session, 2026-12-13 (town and one zone after the three review fixes): no turn was spoken as `corner`,
  `route changed` came ten times in short walks (mostly `corners=3 was=2` and back), `kept-short` for one corner was
  logged nine times in a row, and countdowns started at near or here. Causes found and fixed the same day:
  - Every plan matching from the same point re-applied the last speech label as an event, so after one reroute every
    0.4 s plan counted as another reroute (after a pass, as another pass). The label is old; 54e36b9 made it clear the
    fold decisions on each "reroute" and a73c568 made it gate the reached-at-replan here beep. After one route change
    the fold was decided again every plan, so a stretch walked up to an open corner folded about four steps out and its
    turn was spoken early as `reroute`; the nine `kept-short` lines; and `passed` never held, so no here played after a
    reroute. Now a plan counts only as nothing, a pass or a route change, and the label changes only with an event.
  - The churn was a bend coming and going. Routes are now compared by their turns first (see Routing), so a
    same-direction bend is no route change.
  - 54e36b9 joined the countdown's stretch from the live player, whose bearing to a near corner can fall in the next
    stretch's sector when walking beside the line; the count jumped to the next corner or ended (`countdown skipped
    reason=route-ended` straight after a reroute in the log) and its here beep was dropped. It now joins from where
    the player was when the corner became the next one.
  - Fold decisions now survive a route change for as long as their stretch is on the route, instead of all being
    cleared.
  Replayed on the earlier commits: the early `reroute` speech of a turn after a route change was there at 980016e too
  (it re-decided the fold every tick, so an open corner folded on the approach with or without churn), and the counter
  inflation was there since phase one, harmless until 54e36b9 used it. The dropped here beside the line came with
  54e36b9; a73c568 hid it (it sounded here for any vanished corner) and 0c5457e brought it back. Not yet heard in
  play.
- Re-guidance while off the line: when the player moves off the route, for example while fighting, the fresh route
  keeps the same tail beyond the next corner but gains a short lead-in back to it, and the trace speaks that new
  direction. Considered 2026-12-13: stay silent while only a short lead-in changes, and speak once the player is about
  the countdown distance off the route. Not adopted: the current behaviour was judged fine in play (28 route changes
  in one session, most of them this case), and Circle answers on demand either way.
