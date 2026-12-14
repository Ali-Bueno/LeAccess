using System.Numerics;
using LeAccess.Accessibility.Exploration;
using static MapTests;
using static Program;

// The route trace: the beacon's route spoken one stretch at a time (reference/route-trace.md).
internal static class RouteTraceTests
{
    private const float Step = 1f;
    private const float Level = 2f;
    private static readonly Vector3 Forward = new(0, 0, 1), Right = new(1, 0, 0);
    private static readonly TraceView View = new(Forward, Right, Step, Level, 0);

    // The test's own templates: expected speech is composed from them, never from the shipped catalogs.
    private static readonly Dictionary<string, string> Words = new()
    {
        ["exploration.steps_one"] = "<1 step>", ["exploration.steps_many"] = "<{0} steps>",
        ["exploration.route_leg"] = "[{0} {1}]",
        ["exploration.route_leg_up"] = "{0} <climbing>", ["exploration.route_leg_down"] = "{0} <descending>",
        ["exploration.trace.unavailable"] = "<trace unavailable>", ["exploration.trace.no_route"] = "<no route>",
        ["guidance.direction.up"] = "<up>", ["guidance.direction.up_right"] = "<up-right>",
        ["guidance.direction.right"] = "<right>", ["guidance.direction.down_right"] = "<down-right>",
        ["guidance.direction.down"] = "<down>", ["guidance.direction.down_left"] = "<down-left>",
        ["guidance.direction.left"] = "<left>", ["guidance.direction.up_left"] = "<up-left>",
    };
    private static readonly ExplorationText Text = (key, arguments) => string.Format(Words[key], arguments);

    internal static void Run()
    {
        WalkTheU();
        JoinedStretches();
        SameDirectionReplan();
        NewDirectionMidLeg();
        CornerJitter();
        TargetSwitch();
        SpeechLead();
        FloorChange();
        HereAtTheCrossing();
        HereAtTheLastTurn();
        NoHereOnAReroute();
        Unavailable();
        Repeat();
        ShortJogs();
        FoldedCountdown();
        RerouteJog();
        SilentBendCountdown();
        FoldHoldsAtTheJog();
        FoldOntoTheDestination();
        AnsweredStart();
        FlickeringLine();
        StraightChurn();
        ChurnWalk();
        BesideTheLine();
    }

    private static string Leg(string direction, int steps) =>
        Text("exploration.route_leg", Text($"guidance.direction.{direction}"),
            steps == 1 ? Text("exploration.steps_one") : Text("exploration.steps_many", steps));

    private static Vector3 At(float x, float z) => new(x, 0, z);

    // Burning Forest, Grael (RouteTests.Detour): the exit's route runs down, right and up. Walked with the beacon
    // re-planning from the player as it does in game, each stretch is spoken once, in order, and nothing else.
    private static void WalkTheU()
    {
        static char Tile(int x, int z) => x >= 3 && x <= 6 && z >= 2 && z <= 25 || x >= 3 && x <= 36 && z >= 2 && z <= 5 ||
            x >= 33 && x <= 36 && z >= 2 && z <= 25 ? '.' : '#';
        var grid = new FakeGrid(Rows(40, 30, Tile));
        var map = new ExploredMap { ExploreRadius = 8f };
        Vector3[] walk = { At(5, 23), At(5, 4), At(35, 4), At(35, 23) };
        for (int index = 1; index < walk.Length; index++) Walk(map, grid, walk[index - 1], walk[index]);
        var target = new ExplorationTarget("exit", "Exit", walk[^1], 1.5f);
        var router = Router(map, grid);
        var state = new BeaconState();
        Check(state.Lock(target, walk[0], 0, router) == BeaconLock.Locked, "locked on the exit");

        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        var spoken = new List<string>();
        IReadOnlyList<Vector3> traced = null;
        double now = 0;
        var player = walk[0];
        // 6 units a second, ticked every 50 ms as the beacon's poll is.
        for (int leg = 1; leg < walk.Length; leg++)
        {
            var from = walk[leg - 1];
            int moves = (int)MathF.Ceiling(Vector3.Distance(from, walk[leg]) / 0.3f);
            for (int move = 1; move <= moves; move++)
            {
                now += 0.05;
                player = Vector3.Lerp(from, walk[leg], (float)move / moves);
                var update = state.Tick(player, target, Forward, Right, now, router);
                if (update.Release != BeaconRelease.None) break;
                IReadOnlyList<Vector3> fresh = null;
                if (!ReferenceEquals(state.Path, traced)) fresh = map.Corners(traced = state.Path, grid);
                if (trace.Update(state.LockedKey, fresh, player, now, View, Text) is { } said) spoken.Add(said);
            }
        }
        string heard = string.Join(" | ", spoken);
        Check(spoken.Count == 3 && spoken[0].StartsWith("[<down>") && spoken[1].StartsWith("[<right>") &&
            spoken[2].StartsWith("[<up>"), $"the U is spoken down, right, up, once each ({heard})");
        // The corridor is 30 long; straightening cuts its corners by up to a cell at each end.
        Check(Enumerable.Range(26, 5).Any(steps => spoken[1] == Leg("right", steps)),
            $"the middle stretch is spoken whole at its corner ({spoken[1]})");
        Check(log.Count(line => line.Contains("spoke reason=")) == 3, "each spoken stretch is logged");
        Check(log.Any(line => line.Contains("reason=start")) && log.Count(line => line.Contains("spoke reason=corner")) == 2,
            $"the first is the start, the others corners ({string.Join(" / ", log.Where(line => line.Contains("spoke")))})");
    }

    // Two stretches in one direction are one: the corner between them says nothing.
    private static void JoinedStretches()
    {
        var trace = new RouteTrace();
        Vector3[] route = { At(0, 0), At(0, -5), At(0.5f, -10), At(10, -10) };
        Check(trace.Update("a", route, route[0], 0, View, Text) == Leg("down", 10), "joined stretches are spoken as one");
        var spoken = new List<string>();
        Follow(trace, "a", At(0, 0), At(0, -10), route.Skip(1).ToArray(), 0, spoken);
        Check(spoken.Count == 1 && spoken[0] == Leg("right", 10), $"only the real turn is spoken ({string.Join(" | ", spoken)})");
    }

    // The route changes ahead but the player keeps walking the same way: nothing is said, and the reason is logged.
    private static void SameDirectionReplan()
    {
        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        Check(trace.Update("a", new[] { At(0, 0), At(0, -10), At(10, -10) }, At(0, 0), 0, View, Text) == Leg("down", 10),
            "guidance starts with the current stretch");
        var spoken = new List<string>();
        for (int plan = 1; plan <= 4; plan++)
        {
            var player = At(0, -plan);
            if (trace.Update("a", new[] { player, At(0, -14), At(-10, -14) }, player, plan * 0.4, View, Text) is { } said)
                spoken.Add(said);
        }
        Check(spoken.Count == 0, $"a same-direction re-plan stays silent ({string.Join(" | ", spoken)})");
        Check(log.Any(line => line.Contains("suppressed reason=same-direction") && line.Contains("cause=reroute")),
            "the silent re-plan is logged");
        Follow(trace, "a", At(0, -4), At(0, -14), new[] { At(0, -14), At(-10, -14) }, 1.6, spoken);
        Check(spoken.Count == 1 && spoken[0] == Leg("left", 10), $"the changed route's turn is spoken ({string.Join(" | ", spoken)})");
    }

    // Mid-stretch the route turns another way: after the grace period the new stretch is spoken, once.
    private static void NewDirectionMidLeg()
    {
        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        trace.Update("a", new[] { At(0, 0), At(0, -10), At(10, -10) }, At(0, 0), 0, View, Text);
        var spoken = new List<(double Time, string Said)>();
        var player = At(0, -3);
        for (int plan = 1; plan <= 8; plan++)
        {
            double now = plan * 0.4;
            if (trace.Update("a", new[] { player, At(8, -3), At(8, -20) }, player, now, View, Text) is { } said)
                spoken.Add((now, said));
        }
        Check(spoken.Count == 1 && spoken[0].Said == Leg("right", 8), $"the new direction is spoken once ({string.Join(" | ", spoken)})");
        Check(spoken[0].Time - 0.4 >= RouteTrace.MismatchGraceSeconds - 1e-6, $"after the grace period ({spoken[0].Time})");
        Check(log.Any(line => line.Contains("held reason=mismatch")) && log.Any(line => line.Contains("spoke reason=reroute")),
            "the hold and the reroute are logged");
    }

    // Grid noise moves corners by up to a cell, and one plan may differ entirely: nothing is said.
    private static void CornerJitter()
    {
        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        trace.Update("a", new[] { At(0, 0), At(0, -10), At(10, -10) }, At(0, 0), 0, View, Text);
        Vector3[] jitter = { At(0.9f, -10.8f), At(-1, -9.2f), At(2, -12), At(-2, -8), At(0.4f, -9.6f) };
        var spoken = new List<string>();
        double now = 0;
        foreach (var corner in jitter)
        {
            now += 0.4;
            var player = At(0.3f * (float)Math.Sin(now * 7), -(float)now);
            if (trace.Update("a", new[] { player, corner, corner + At(10, 0.5f) }, player, now, View, Text) is { } said)
                spoken.Add(said);
            // Between plans the player drifts across a sector boundary of the stretch walked.
            if (trace.Update("a", null, player + At(1.2f, 0), now + 0.2, View, Text) is { } drifted) spoken.Add(drifted);
        }
        // One plan sends the route the other way, the next returns to it.
        now += 0.4;
        if (trace.Update("a", new[] { At(0, -2), At(-8, -2), At(-8, -20) }, At(0, -2), now, View, Text) is { } stray) spoken.Add(stray);
        now += 0.4;
        if (trace.Update("a", new[] { At(0, -2), At(0, -10), At(10, -10) }, At(0, -2), now, View, Text) is { } back) spoken.Add(back);
        Check(spoken.Count == 0, $"sub-cell jitter and a one-plan stray stay silent ({string.Join(" | ", spoken)})");
        Check(log.Any(line => line.Contains("suppressed reason=mismatch-cleared")), "the cleared mismatch is logged");
    }

    // Retargeting mid-route is new guidance: its current stretch is spoken even in the same direction, once.
    private static void TargetSwitch()
    {
        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        trace.Update("a", new[] { At(0, 0), At(0, -10), At(10, -10) }, At(0, 0), 0, View, Text);
        var player = At(0, -3);
        var spoken = new List<string>();
        for (int plan = 1; plan <= 4; plan++)
            if (trace.Update("b", new[] { player, At(0, -9), At(-6, -9) }, player, 1 + plan * 0.4, View, Text) is { } said)
                spoken.Add(said);
        Check(spoken.Count == 1 && spoken[0] == Leg("down", 6), $"the new target's stretch is spoken once ({string.Join(" | ", spoken)})");
        Check(log.Any(line => line.Contains("ended reason=new-guidance key=a")), "the old guidance's end is logged");
        Follow(trace, "b", player, At(0, -9), new[] { At(0, -9), At(-6, -9) }, 3, spoken);
        Check(spoken.Count == 2 && spoken[1] == Leg("left", 6), $"the new route's turn follows ({string.Join(" | ", spoken)})");
    }

    // A lead speaks the next stretch that many steps early; stepping back from the corner does not speak it again.
    private static void SpeechLead()
    {
        var trace = new RouteTrace();
        var view = View with { LeadSteps = 3 };
        trace.Update("a", new[] { At(0, 0), At(0, -10), At(10, -10) }, At(0, 0), 0, view, Text);
        Check(trace.Update("a", null, At(0, -6.5f), 0.1, view, Text) == null, "not yet 3 steps from the corner");
        Check(trace.Update("a", null, At(0, -7), 0.2, view, Text) == Leg("right", 10), "spoken 3 steps before the corner");
        Check(trace.Update("a", null, At(0, -5), 0.3, view, Text) == null, "stepping back says nothing");
        Check(trace.Update("a", new[] { At(1, -10), At(10, -10) }, At(1, -10), 0.4, view, Text) == null,
            "past the corner the stretch is already spoken");
    }

    // A stretch that climbs a floor says so.
    private static void FloorChange()
    {
        var trace = new RouteTrace();
        trace.Update("a", new[] { At(0, 0), At(0, -10), new Vector3(10, 3, -10) }, At(0, 0), 0, View, Text);
        Check(trace.Update("a", null, At(0, -9), 0.1, View, Text) == Text("exploration.route_leg_up", Leg("right", 10)),
            "the climbing stretch is spoken with the floor change");
    }

    // A straightening failure is said once per guidance.
    private static void Unavailable()
    {
        var trace = new RouteTrace();
        string said = Text("exploration.trace.unavailable");
        Check(trace.Unavailable("a", Text) == said && trace.Unavailable("a", Text) == null, "unavailable is said once");
        Check(trace.Update("a", new[] { At(0, 0), At(0, -10) }, At(0, 0), 1, View, Text) == Leg("down", 10),
            "a later straightening still speaks");
        Check(trace.Unavailable("b", Text) == said, "a new guidance can say it again");
        trace.End("arrived");
        Check(trace.Key == null && trace.Update(null, null, At(0, 0), 2, View, Text) == null, "ended guidance is silent");
    }

    // The stretch query: computed on demand from the beacon's corners, with no trace running.
    private static void Repeat()
    {
        var corners = new[] { At(0, 0), At(0, -10), At(10, -10) };
        Check(RouteTrace.Answer(false, null, At(0, 0), View, Text) == Text("exploration.trace.no_route"), "no route: no route");
        Check(RouteTrace.Answer(false, corners, At(0, 0), View, Text) == Text("exploration.trace.no_route"),
            "no route wins over leftover corners");
        Check(RouteTrace.Answer(true, null, At(0, 0), View, Text) == Text("exploration.trace.unavailable"),
            "straightening failed: unavailable");
        Check(RouteTrace.Answer(true, new[] { At(0, 0) }, At(0, 0), View, Text) == Text("exploration.trace.no_route"),
            "a route with no direction left to give: no route");
        Check(RouteTrace.Answer(true, new[] { At(0, -0.3f) }, At(0, 0), View, Text) == Leg("down", 1),
            "a lone corner under a step away still reads as one step");
        Check(RouteTrace.Answer(true, new[] { At(0, 0), At(0, -0.3f) }, At(0, 0), View, Text) == Leg("down", 1),
            "under one step left on the route reads as one step, not no route");
        Check(RouteTrace.Answer(true, corners, At(0, -4), View, Text) == Leg("down", 6), "the steps left on the current stretch");
        Check(RouteTrace.Answer(true, corners, At(0, -9), View, Text) == Leg("right", 10), "at the corner, the next stretch");
    }

    // A current stretch under four steps folds into the next only when the straight line past it is clear.
    private static void ShortJogs()
    {
        Check(TurnCountdown.DefaultDistanceSteps == 9 && TurnCountdown.MinDistanceSteps == 1 && TurnCountdown.MaxDistanceSteps == 30,
            "the countdown starts 9 steps out, 1 to 30");
        Vector3[] route = { At(0, 0), At(0, -3), At(5, -3), At(5, -12) };
        var player = At(0, 0);
        string jog = Leg("down", 3), next = Leg("right", 5);

        var log = new List<string>();
        var folding = new RouteTrace(log.Add, (_, _) => true);
        Check(folding.Update("a", route, player, 0, View, Text) == next, "a clear line folds the short start stretch");
        Check(log.Any(line => line.Contains("[Route trace] folded steps=3 reason=clear-line")), "the fold is logged");
        Check(RouteTrace.Answer(true, route, player, View, Text, (_, _) => true) == next, "the answer folds too");

        log = new List<string>();
        var keeping = new RouteTrace(log.Add, (_, _) => false);
        Check(keeping.Update("a", route, player, 0, View, Text) == jog, "a blocked line keeps and speaks the short jog");
        Check(log.Any(line => line.Contains("kept-short") && line.Contains("reason=blocked")), "the kept jog is logged");
        Check(RouteTrace.Answer(true, route, player, View, Text, (_, _) => false) == jog, "the answer keeps it too");
        Check(RouteTrace.Answer(true, route, player, View, Text) == jog, "no line test never folds");

        Vector3[] longer = { At(0, 0), At(0, -6), At(5, -6), At(5, -12) };
        Check(new RouteTrace(null, (_, _) => true).Update("a", longer, player, 0, View, Text) == Leg("down", 6),
            "a stretch of four steps or more is never folded");
        var asked = new List<Vector3>();
        new RouteTrace(null, (from, to) => { asked.Add(to); return true; }).Update("a", route, player, 0, View, Text);
        Check(asked.Count == 1 && asked[0] == At(5, -3), "the line runs to the corner after the short stretch");
    }

    // The countdown follows the fold: no beeps for the skipped corner, the turn is the spoken stretch's end.
    private static void FoldedCountdown()
    {
        Vector3[] route = { At(0, 0), At(0, -3), At(5, -3), At(5, -12) };
        var player = At(0, 0);
        var folding = new RouteTrace(null, (_, _) => true);
        folding.Update("a", route, player, 0, View, Text);
        Check(folding.TryNextTurn(player, View, out var corner, out float ahead) && corner == At(5, -3) && Math.Abs(ahead - 5) < 1e-3,
            "a folded jog counts down to the corner ending the spoken stretch");
        var keeping = new RouteTrace(null, (_, _) => false);
        keeping.Update("a", route, player, 0, View, Text);
        Check(keeping.TryNextTurn(player, View, out corner, out ahead) && corner == At(0, -3) && Math.Abs(ahead - 3) < 1e-3,
            "a kept short stretch keeps its countdown");
    }

    // Burning Forest reroutes: off the held route, the jog's end is 2 steps away yet beyond the reach radius. With a
    // clear line the jog folds and the speech is the stretch after it; blocked, the jog is spoken.
    private static void RerouteJog()
    {
        Vector3[] held = { At(0, 0), At(0, 20), At(8, 20) };
        Vector3[] fresh = { At(3, -1), At(3, -3.4f), At(19, -3.4f), At(19, -9) };
        foreach (bool clear in new[] { true, false })
        {
            var trace = new RouteTrace(null, (_, _) => clear);
            var spoken = new List<string>();
            if (trace.Update("a", held, At(0, 0), 0, View, Text) is { } first) spoken.Add(first);
            var player = At(3, -1);
            for (int tick = 1; tick <= 12; tick++)
                if (trace.Update("a", fresh, player, tick * BeaconState.RouteRefreshSeconds, View, Text) is { } said) spoken.Add(said);
            string expected = clear ? Leg("right", 16) : Leg("down", 2);
            Check(spoken.Count == 2 && spoken[1] == expected, $"a rerouted 2-step jog is {(clear ? "folded" : "kept when blocked")}");
            if (clear)
                Check(trace.TryNextTurn(player, View, out var corner, out _) && corner == At(19, -3.4f), "the reroute's countdown skips the jog");
        }
    }

    private readonly record struct Beep(int Sound, Vector3 Corner, float Ahead);

    // Walks the player through the points in small moves, as Follow does, with the countdown listening: every speech,
    // every beep with the corner it counted toward, and how close the player came to each beep's corner.
    private static (List<string> Spoken, List<Beep> Beeps) Trip(RouteTrace trace, string key, Vector3[] route,
        params Vector3[] through)
    {
        var spoken = new List<string>();
        var beeps = new List<Beep>();
        var countdown = new TurnCountdown();
        _seenPasses = _seenReroutes = 0;
        var left = route.Skip(1).ToList();
        double now = 0, plan = 0;
        var player = route[0];
        if (trace.Update(key, route, player, now, View, Text) is { } first) spoken.Add(first);
        Listen(trace, countdown, player, beeps);
        foreach (var to in through)
        {
            var from = player;
            int moves = (int)MathF.Ceiling(Vector3.Distance(from, to) / 0.3f);
            for (int move = 1; move <= moves; move++)
            {
                now += 0.05;
                player = Vector3.Lerp(from, to, (float)move / moves);
                // As ExploredMap.Corners does: a corner within the reach radius of the player is dropped.
                while (left.Count > 1 && ExploredMap.Horizontal(left[0], player) <= RouteTrace.ReachRadius) left.RemoveAt(0);
                Vector3[] fresh = null;
                if (now - plan >= BeaconState.RouteRefreshSeconds)
                {
                    plan = now;
                    fresh = left.Prepend(player).ToArray();
                }
                if (trace.Update(key, fresh, player, now, View, Text) is { } said) spoken.Add(said);
                Listen(trace, countdown, player, beeps);
            }
        }
        return (spoken, beeps);
    }

    // What the beacon has already seen of the trace's counts, as it reads them to tell a passed corner from a reroute.
    private static int _seenPasses, _seenReroutes;

    private static void Listen(RouteTrace trace, TurnCountdown countdown, Vector3 player, List<Beep> beeps)
    {
        bool passed = trace.Passes != _seenPasses && trace.Reroutes == _seenReroutes;
        _seenPasses = trace.Passes;
        _seenReroutes = trace.Reroutes;
        int sound;
        Vector3 corner = default;
        float ahead = 0;
        if (!trace.TryNextTurn(player, View, out corner, out ahead)) sound = countdown.Ended(passed);
        else sound = countdown.Update(corner, ahead, Step, TurnCountdown.DefaultBeeps, TurnCountdown.DefaultDistanceSteps, passed);
        if (sound < 0) return;
        // A corner reached at a re-plan sounds its here beep for itself, as the beacon logs it.
        beeps.Add(countdown.TakeReached() is { } reached ? new Beep(sound, reached.Corner, reached.Ahead) : new Beep(sound, corner, ahead));
    }

    private static bool Near(Vector3 a, Vector3 b) => ExploredMap.Horizontal(a, b) <= RouteTrace.CornerTolerance;

    private static string Heard(List<Beep> beeps) =>
        string.Join(" ", beeps.Select(beep => FormattableString.Invariant($"{beep.Sound}@{beep.Corner.X:F1},{beep.Corner.Z:F1}/{beep.Ahead:F1}")));

    // Two segments in one direction are one spoken stretch, so the countdown runs to where the direction changes and
    // stays silent at the bend between them: far, near and here once each, all for the real turn.
    private static void SilentBendCountdown()
    {
        Vector3[] route = { At(0, 0), At(0, -6), At(1.5f, -14), At(12, -14), At(12, -26) };
        var trace = new RouteTrace();
        var (spoken, beeps) = Trip(trace, "a", route, At(0, -6), At(1.5f, -14), At(12, -14), At(12, -26));
        Check(spoken.Count == 3 && spoken[0] == Leg("down", 14), $"the bend is silent, the stretch spoken whole ({string.Join(" | ", spoken)})");
        var turn = At(1.5f, -14);
        var toTurn = beeps.Where(beep => Near(beep.Corner, turn)).ToList();
        Check(toTurn.Select(beep => beep.Sound).SequenceEqual(new[] { 0, 1, 2 }), $"far, near and here for the real turn ({Heard(beeps)})");
        Check(!beeps.Any(beep => Near(beep.Corner, At(0, -6)) && !Near(beep.Corner, turn)), $"no beep counts to the silent bend ({Heard(beeps)})");
        Check(toTurn.Count == 3 && toTurn[2].Ahead <= TurnCountdown.ReachedAtReplan && toTurn[0].Ahead > 6,
            $"the first beep 9 steps out along both segments, here at the turn ({Heard(toTurn)})");
        Check(beeps.Count(beep => beep.Sound == 2) == 2, $"one here for each of the two turns ({Heard(beeps)})");
    }

    // Walking straight at a corner, the re-plan can land on the very tick the player crosses the reach radius and drop
    // the corner before the countdown's last look. Wherever the 0.4 s re-plans fall against the walk, here plays once
    // for the corner, and every beep counted toward it.
    private static void HereAtTheCrossing()
    {
        for (float length = 20; length < 22.5f; length += 0.3f)
        {
            Vector3[] route = { At(0, 0), At(0, -length), At(12, -length), At(12, -length - 14) };
            var (_, beeps) = Trip(new RouteTrace(), "a", route, At(0, -length), At(12, -length));
            var turn = At(0, -length);
            var toTurn = beeps.Where(beep => Near(beep.Corner, turn)).Select(beep => beep.Sound).ToList();
            Check(toTurn.SequenceEqual(new[] { 0, 1, 2 }), $"far, near and here for a corner crossed at a re-plan, length {length:F1} ({Heard(beeps)})");
        }
    }

    // The last turn before arrival is still a turn: its next stretch runs to the destination, so the trace has no next
    // turn once the corner is crossed, and here still plays for it.
    private static void HereAtTheLastTurn()
    {
        for (float length = 20; length < 22.5f; length += 0.3f)
        {
            Vector3[] route = { At(0, 0), At(0, -length), At(12, -length) };
            var (_, beeps) = Trip(new RouteTrace(), "a", route, At(0, -length), At(12, -length));
            var turn = At(0, -length);
            var toTurn = beeps.Where(beep => Near(beep.Corner, turn)).Select(beep => beep.Sound).ToList();
            Check(toTurn.SequenceEqual(new[] { 0, 1, 2 }), $"far, near and here for the last turn before arrival, length {length:F1} ({Heard(beeps)})");
        }
    }

    // A route that changes under a corner the player is almost at is no turn: here never plays for the old corner.
    private static void NoHereOnAReroute()
    {
        var lines = new List<string>();
        var trace = new RouteTrace(lines.Add);
        var countdown = new TurnCountdown();
        var beeps = new List<Beep>();
        _seenPasses = _seenReroutes = 0;
        Vector3[] route = { At(0, 0), At(0, -20), At(12, -20), At(12, -34) };
        double now = 0;
        trace.Update("a", route, route[0], now, View, Text);
        Listen(trace, countdown, route[0], beeps);
        // Walk to within a few units of the corner, then a new route sends the player elsewhere.
        var near = At(0, -16);
        for (float z = -2; z >= -16; z -= 0.5f)
        {
            now += 0.05;
            var player = At(0, z);
            trace.Update("a", null, player, now, View, Text);
            Listen(trace, countdown, player, beeps);
        }
        Vector3[] other = { near, At(-14, -16), At(-14, -40) };
        for (int tick = 0; tick < 4; tick++)
        {
            now += BeaconState.RouteRefreshSeconds;
            trace.Update("a", other, near, now, View, Text);
            Listen(trace, countdown, near, beeps);
        }
        Check(trace.Reroutes == 1, $"the route changed ({trace.Reroutes} reroutes)");
        Check(!beeps.Any(beep => beep.Sound == 2), $"no here for a corner that left the route by a reroute ({Heard(beeps)})");
        Check(countdown.TakeSkip() is { Sound: 2 }, "the dropped countdown is a skip, logged as a reroute by the beacon");
    }

    // A folded jog keeps its fold as the player reaches the jog's corner: the countdown runs to the end of the spoken
    // stretch the whole way and its here sounds there, never early at the jog.
    private static void FoldHoldsAtTheJog()
    {
        Vector3[] route = { At(0, 0), At(0, -3), At(12, -3), At(12, -16) };
        int asked = 0;
        var trace = new RouteTrace(null, (_, _) => { asked++; return true; });
        var (spoken, beeps) = Trip(trace, "a", route, At(0, -3), At(12, -3), At(12, -16));
        Check(spoken.Count == 2 && spoken[0] == Leg("right", 12) && spoken[1] == Leg("down", 13),
            $"the folded stretch, then the turn after it ({string.Join(" | ", spoken)})");
        var turn = At(12, -3);
        Check(beeps.Count == 3 && beeps.All(beep => Near(beep.Corner, turn)), $"every beep counts to the spoken stretch's end ({Heard(beeps)})");
        Check(beeps.Select(beep => beep.Sound).SequenceEqual(new[] { 0, 1, 2 }) && beeps[2].Ahead <= TurnCountdown.ReachedAtReplan,
            $"far, near, here, with here at the turn ({Heard(beeps)})");
        Check(asked == 1, $"the jog's fold is decided once ({asked} line tests)");
    }

    // A jog folded onto the route's last stretch: the stretch is spoken, and no countdown runs to the destination.
    private static void FoldOntoTheDestination()
    {
        Vector3[] route = { At(0, 0), At(0, -3), At(12, -3) };
        var trace = new RouteTrace(null, (_, _) => true);
        var (spoken, beeps) = Trip(trace, "a", route, At(0, -3), At(12, -3));
        Check(spoken.Count == 1 && spoken[0] == Leg("right", 12), $"the folded last stretch is spoken ({string.Join(" | ", spoken)})");
        Check(beeps.Count == 0, $"the destination gets no countdown ({Heard(beeps)})");
        Check(!trace.TryNextTurn(At(0, 0), View, out _, out _), "no turn to count to");
        // A silent bend before the destination is no turn either.
        var bend = new RouteTrace();
        bend.Update("a", new[] { At(0, 0), At(0, -6), At(1.5f, -14) }, At(0, 0), 0, View, Text);
        Check(!bend.TryNextTurn(At(0, 0), View, out _, out _), "a stretch running on to the destination has no turn");
    }

    // R2 answers the start stretch itself, so the trace's start is dropped; but if the beacon waits for a route or
    // straightening fails first, the stretch the trace later speaks is not that answer and is spoken.
    private static void AnsweredStart()
    {
        Vector3[] route = { At(0, 0), At(0, -10), At(10, -10) };
        var log = new List<string>();
        var trace = new RouteTrace(log.Add);
        trace.Answered("a");
        var spoken = new List<string>();
        if (trace.Update("a", route, At(0, 0), 0, View, Text) is { } start) spoken.Add(start);
        Check(spoken.Count == 0 && log.Any(line => line.Contains("suppressed reason=said-by-r2")), "the answered start is dropped and logged");
        Follow(trace, "a", At(0, 0), At(0, -10), route.Skip(1).ToArray(), 0, spoken);
        Check(spoken.Count == 1 && spoken[0] == Leg("right", 10), $"later stretches are spoken ({string.Join(" | ", spoken)})");

        // No route while the player walks on: the stretch spoken when one comes is the trace's own.
        trace = new RouteTrace();
        trace.Answered("a");
        double now = 0;
        var player = At(0, 0);
        for (int tick = 1; tick <= 20; tick++)
        {
            now += 0.05;
            player = At(0.3f * tick, 0);
            trace.Waiting("a");
        }
        Check(trace.Update("a", new[] { player, At(6, -8), At(20, -8) }, player, now, View, Text) == Leg("down", 8),
            "after waiting for a route, the first stretch is spoken");

        // Straightening failed first: likewise.
        trace = new RouteTrace();
        trace.Answered("a");
        trace.Unavailable("a", Text);
        Check(trace.Update("a", route, At(0, 0), 1, View, Text) == Leg("down", 10), "after a failed straightening, the first stretch is spoken");

        // A release before the trace starts forgets the answer.
        trace = new RouteTrace();
        trace.Answered("a");
        trace.End("cancelled");
        Check(trace.Update("a", route, At(0, 0), 2, View, Text) == Leg("down", 10), "a released answer drops nothing later");
    }

    // A line test that flickers, as it can near a wall's end: the jog's fold is decided once, so its stretch and the
    // next are not spoken by turns and the countdown keeps its corner. A long stretch walked up to its corner never
    // becomes a jog, so the next stretch is still spoken at the corner.
    private static void FlickeringLine()
    {
        int asked = 0;
        Func<Vector3, Vector3, bool> flicker = (_, _) => asked++ % 2 == 0;
        Vector3[] jog = { At(0, 0), At(0, -2.5f), At(12, -2.5f), At(12, -16) };
        var trace = new RouteTrace(null, flicker);
        var (spoken, beeps) = Trip(trace, "a", jog, At(0, -0.5f), At(0, -1), At(0, -0.5f), At(0, -1.2f), At(0, -2.5f),
            At(12, -2.5f), At(12, -16));
        Check(spoken.Count == 2 && spoken[0] == Leg("right", 12) && spoken[1] == Leg("down", 14),
            $"the jog is decided once and the speech does not alternate ({string.Join(" | ", spoken)})");
        Check(asked == 1, $"one line test for the jog ({asked})");
        Check(beeps.Where(beep => beep.Sound >= 0).Select(beep => beep.Corner).Distinct().Count() == 1 &&
            Near(beeps[0].Corner, At(12, -2.5f)), $"the countdown keeps its corner ({Heard(beeps)})");

        asked = 0;
        Vector3[] corner = { At(0, 0), At(0, -12), At(12, -12), At(12, -24) };
        var walk = new RouteTrace(null, flicker);
        var heardAt = new List<float>();
        walk.Update("a", corner, At(0, 0), 0, View, Text);
        for (float z = 0; z >= -12; z -= 0.25f)
            if (walk.Update("a", null, At(0, z), 0.1, View, Text) != null) heardAt.Add(12 + z);
        Check(heardAt.Count == 1 && heardAt[0] <= RouteTrace.ReachRadius, $"the next stretch is spoken at the corner, not 4 steps out ({string.Join(",", heardAt)})");
        Check(asked == 0, $"a stretch first seen long is never line-tested ({asked})");
    }

    // A replayed walk: the player moves through the points in 0.3-unit moves every 50 ms, and every 0.4 s the beacon's
    // straightened route is the route left ahead (a corner within the reach radius dropped, as Corners does), switched
    // to another route from plan rerouteAt, with whatever churn makes of it. Collects the speech with its logged reason,
    // every beep and every dropped countdown.
    private sealed record Replayed(List<string> Spoken, List<string> Reasons, List<Beep> Beeps, List<Vector3> Skips, List<string> Log, RouteTrace Trace);

    private static Replayed Replay(Func<Vector3, Vector3, bool> clear, Vector3[] route, Vector3[] reroute, int rerouteAt,
        Func<int, Vector3, List<Vector3>, List<Vector3>> churn, params Vector3[] through)
    {
        var log = new List<string>();
        var trace = new RouteTrace(log.Add, clear);
        var result = new Replayed(new List<string>(), new List<string>(), new List<Beep>(), new List<Vector3>(), log, trace);
        var countdown = new TurnCountdown();
        _seenPasses = _seenReroutes = 0;
        var left = route.Skip(1).ToList();
        double now = 0, planned = 0;
        int plans = 0;
        var player = route[0];
        void Look(IReadOnlyList<Vector3> fresh)
        {
            if (trace.Update("a", fresh, player, now, View, Text) is { } said)
            {
                result.Spoken.Add(said);
                string line = log.Last(entry => entry.Contains("spoke reason="));
                result.Reasons.Add(line.Substring(line.IndexOf("reason=") + 7).Split(' ')[0]);
            }
            Listen(trace, countdown, player, result.Beeps);
            if (countdown.TakeSkip() is { } skip) result.Skips.Add(skip.Corner);
        }
        Look(route);
        foreach (var to in through)
        {
            var from = player;
            int moves = (int)MathF.Ceiling(Vector3.Distance(from, to) / 0.3f);
            for (int move = 1; move <= moves; move++)
            {
                now += 0.05;
                player = Vector3.Lerp(from, to, (float)move / moves);
                while (left.Count > 1 && ExploredMap.Horizontal(left[0], player) <= RouteTrace.ReachRadius) left.RemoveAt(0);
                List<Vector3> fresh = null;
                if (now - planned >= BeaconState.RouteRefreshSeconds - 1e-9)
                {
                    planned = now;
                    if (reroute != null && plans == rerouteAt) left = reroute.ToList();
                    fresh = churn(plans++, player, left.Prepend(player).ToList());
                }
                Look(fresh);
            }
        }
        return result;
    }

    // The line test for corners whose inside is open ground: the line past a corner clears once the player is within
    // 4.5 units of it, so a stretch walked up to its corner would become a jog if it were decided again there.
    private static Func<Vector3, Vector3, bool> OpenCorners(Vector3[] route) => (player, to) =>
    {
        int index = Array.FindIndex(route, corner => Near(corner, to));
        return index >= 2 && ExploredMap.Horizontal(player, route[index - 1]) <= 4.5f;
    };

    // The live churn (route-trace.md, the third live session): a straight route gains and loses a corner that splits
    // it without changing its direction, every few plans, while the player walks it. That is the same route: no route
    // change, no speech after the start, nothing counted as a reroute or a pass.
    private static void StraightChurn()
    {
        Vector3[] route = { At(0, 0), At(0, -40) };
        var replay = Replay(null, route, null, 0, (plan, player, fresh) =>
        {
            // Bursts of four plans outlast the grace period, as the live "corners=3 was=2" pairs did.
            if (plan / 4 % 2 == 1 && player.Z > -21) fresh.Insert(1, At(0.8f, -25));
            return fresh;
        }, At(0, -38));
        Check(replay.Trace.Reroutes == 0 && !replay.Log.Any(line => line.Contains("route changed")),
            $"a same-direction corner coming and going is no route change ({string.Join(" / ", replay.Log.Where(line => line.Contains("route changed")))})");
        Check(replay.Spoken.Count == 1, $"nothing is spoken after the start ({string.Join(" | ", replay.Spoken)})");
        Check(replay.Trace.Passes == 0, $"a churn corner is never a passed corner ({replay.Trace.Passes} passes)");
    }

    // The live session's walk, replayed: the route changes once early on, then the stretch to the first turn gains and
    // loses a same-direction corner while the player walks it, and the line past each turn clears 4.5 units before it
    // (open ground, as in town). Each turn is spoken at its corner, counted far, near and here, and its fold decided
    // once. Before the fix every re-plan after the route change counted as another reroute: the fold was decided anew
    // on each, the turn folded 4 steps early and was spoken as a reroute, and its here beep was dropped.
    private static void ChurnWalk()
    {
        Vector3[] first = { At(0, 0), At(-14, -2), At(-14, -30) };
        Vector3[] route = { At(0, -2), At(0, -24), At(14, -24), At(14, -40) };
        var replay = Replay(OpenCorners(route), first, route.Skip(1).ToArray(), 1, (plan, player, fresh) =>
        {
            // From the second plan the beacon routes the other way; the stretch down gains and loses a corner.
            if (plan / 4 % 2 == 1 && player.Z > -9 && player.X < 1) fresh.Insert(1, At(0.8f, -14));
            return fresh;
        }, At(0, -2), At(0, -24), At(14, -24), At(14, -40));
        var reasons = string.Join(" ", replay.Reasons.Zip(replay.Spoken, (reason, said) => $"{reason}:{said}"));
        Check(replay.Trace.Reroutes == 1, $"one route change, however long the churn ({replay.Trace.Reroutes} reroutes)");
        Check(replay.Spoken.Count == 4 && replay.Reasons[1] == "reroute" && replay.Spoken[2] == Leg("right", 14) && replay.Spoken[3] == Leg("down", 16),
            $"the start, the changed route, then each turn once ({reasons})");
        Check(replay.Reasons.Skip(2).All(reason => reason == "corner"), $"both turns are spoken at their corners ({reasons})");
        foreach (var turn in new[] { route[1], route[2] })
            Check(replay.Beeps.Where(beep => Near(beep.Corner, turn)).Select(beep => beep.Sound).SequenceEqual(new[] { 0, 1, 2 }),
                $"far, near and here for the turn at {turn.X},{turn.Z} ({Heard(replay.Beeps)})");
        Check(!replay.Skips.Any(skip => Near(skip, route[1]) || Near(skip, route[2])), $"no countdown to a turn is dropped ({replay.Skips.Count} skips)");
        Check(replay.Log.Count(line => line.Contains("kept-short") || line.Contains("folded")) == 0,
            $"no stretch walked up to its corner is decided again as a jog ({string.Join(" / ", replay.Log.Where(line => line.Contains("kept-short") || line.Contains("folded")))})");
    }

    // Walking a body width beside the line toward a 45-degree turn, the player's own bearing to the corner falls in the
    // next stretch's sector a few steps out. The countdown still counts to that corner: far, near and here, none dropped.
    private static void BesideTheLine()
    {
        Vector3[] route = { At(0, 0), At(0, -24), At(10, -34), At(10, -50) };
        var replay = Replay(null, route, null, 0, (_, _, fresh) => fresh, At(-1.2f, -2), At(-1.2f, -23.5f), At(10, -34), At(10, -50));
        var turn = route[1];
        Check(replay.Beeps.Where(beep => Near(beep.Corner, turn)).Select(beep => beep.Sound).SequenceEqual(new[] { 0, 1, 2 }),
            $"far, near and here for the turn walked beside ({Heard(replay.Beeps)})");
        Check(!replay.Skips.Any(skip => Near(skip, turn)), "its countdown is not dropped");
        Check(replay.Spoken.Count == 3 && replay.Reasons[1] == "corner", $"the turn is spoken at its corner ({string.Join(" | ", replay.Reasons)})");
    }

    // Walks the player in small moves, re-planning every 0.4 s as the beacon does: from the player to the corners ahead.
    private static void Follow(RouteTrace trace, string key, Vector3 from, Vector3 to, Vector3[] ahead, double start,
        List<string> spoken)
    {
        int moves = (int)MathF.Ceiling(Vector3.Distance(from, to) / 0.3f);
        double now = start, plan = start;
        var left = ahead.ToList();
        for (int move = 1; move <= moves; move++)
        {
            now += 0.05;
            var player = Vector3.Lerp(from, to, (float)move / moves);
            // The beacon's straightening folds a corner within a cell of the player into the next stretch.
            while (left.Count > 1 && ExploredMap.Horizontal(left[0], player) < ExploredMap.DefaultCellSize) left.RemoveAt(0);
            Vector3[] fresh = null;
            if (now - plan >= 0.4)
            {
                plan = now;
                fresh = left.Prepend(player).ToArray();
            }
            if (trace.Update(key, fresh, player, now, View, Text) is { } said) spoken.Add(said);
        }
    }
}
