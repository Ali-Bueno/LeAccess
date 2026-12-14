using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using LeAccess.Accessibility.Navigation.Guidance;

namespace LeAccess.Accessibility.Exploration;

/// <summary>How the trace measures and names stretches this tick: camera axes, one step, one floor, the speech lead.</summary>
internal readonly record struct TraceView(Vector3 Forward, Vector3 Right, float StepLength, float LevelHeight, int LeadSteps);

// The beacon's route spoken one stretch at a time as the player walks it: a direction and a step count each time the
// way to walk changes. It never plans; it reads the beacon's re-planned corners. No game types, so tests compile it.
/// <remarks>See reference/route-trace.md.</remarks>
internal sealed class RouteTrace
{
    // One cell of grid noise either way, diagonals included: corners this close are the same corner.
    internal const float CornerTolerance = 1.5f * ExploredMap.DefaultCellSize;
    // A route that differs must still differ two re-plans later before it counts as changed.
    internal const double MismatchGraceSeconds = 2 * BeaconState.RouteRefreshSeconds;
    // At lead 0 a corner is reached a cell short of it along its stretch: ExploredMap.Corners folds a nearer one into
    // the next stretch anyway.
    internal const float ReachRadius = ExploredMap.DefaultCellSize;
    // A menu bound: past it the next stretch would be spoken long before its corner.
    internal const int MaxLeadSteps = 10;
    // A current stretch shorter than this is a jog: folded into the next when the line past it is clear.
    internal const int ShortStretchSteps = 4;

    private readonly List<Vector3> _corners = new();
    private readonly Action<string> _log;
    // Whether the straight line between two points is clear on the NavMesh; null never folds.
    private readonly Func<Vector3, Vector3, bool> _clear;
    private string _key, _spokenDirection, _cause;
    // The corner ending the first segment of the stretch last spoken (or passed over in silence): its identity.
    private Vector3? _spokenTurn;
    // A corner the trace has spoken past stays reached, so stepping back from it does not speak the old stretch.
    private Vector3? _reached;
    // Where the player was when the held route's next corner first became the next one: the countdown joins stretches
    // from here, so the player's bearing to a near corner does not decide whether it is a turn.
    private Vector3? _stretchFrom;
    private double? _mismatchSince;
    private bool _unavailableSaid, _waiting;
    // Fold decisions, one per short-stretch corner: made the first time its stretch is seen, kept until the route
    // changes, so a line test that flickers near a wall's end cannot alternate the speech or restart the countdown.
    private readonly List<FoldDecision> _folds = new();
    // The guidance whose current stretch the R2 answer has just said: the trace's next speech for it is dropped.
    private string _answeredKey;

    /// <summary>How often the held corners were replaced because a corner was passed, or because the route changed.</summary>
    internal int Passes { get; private set; }
    internal int Reroutes { get; private set; }

    internal RouteTrace(Action<string> log = null, Func<Vector3, Vector3, bool> clear = null)
    {
        _log = log;
        _clear = clear;
    }

    /// <summary>The guidance key the trace follows; null when idle.</summary>
    internal string Key => _key;

    /// <summary>The corners the trace holds: the beacon's last accepted route, from where the player was then.</summary>
    internal IReadOnlyList<Vector3> Corners => _corners;

    /// <summary>
    /// One beacon tick. fresh is the beacon's route straightened into corners when it re-planned this tick, else null.
    /// Returns the stretch to speak, or null.
    /// </summary>
    internal string Update(string key, IReadOnlyList<Vector3> fresh, Vector3 player, double now, TraceView view,
        ExplorationText text)
    {
        if (key == null) return null;
        if (key != _key) Start(key);
        if (fresh != null) Plan(fresh, now, view);
        string said = _corners.Count < 2 ? null : Announce(player, view, text);
        if (_answeredKey == null) return said;
        if (said != null && _answeredKey == key)
        {
            Log($"suppressed reason=said-by-r2 text={said}");
            said = null;
        }
        _answeredKey = null;
        return said;
    }

    /// <summary>
    /// The R2 answer has just spoken this guidance's current stretch: the trace's first speech is dropped, unless the
    /// beacon waits or straightening fails first, since then the stretch the trace speaks is no longer that answer.
    /// </summary>
    internal void Answered(string key) => _answeredKey = key;

    /// <summary>Straightening the route failed: said once per guidance.</summary>
    internal string Unavailable(string key, ExplorationText text)
    {
        if (key == null) return null;
        if (key != _key) Start(key);
        _answeredKey = null;
        if (_unavailableSaid) return null;
        _unavailableSaid = true;
        string said = text("exploration.trace.unavailable");
        Log($"spoke reason=unavailable text={said}; later failures in this guidance are suppressed");
        return said;
    }

    /// <summary>The beacon has no route this tick; the trace holds what it has and waits.</summary>
    internal void Waiting(string key)
    {
        if (key == null) return;
        if (key != _key) Start(key);
        _answeredKey = null;
        if (_waiting) return;
        _waiting = true;
        Log("suppressed reason=no-route; the beacon speaks route loss");
    }

    /// <summary>
    /// The answer to the stretch query, computed from the route as it stands: no route, corners that could not be
    /// straightened (null with a route), or the stretch to walk now and its steps left, or the next one once its corner
    /// is reached.
    /// </summary>
    internal static string Answer(bool routed, IReadOnlyList<Vector3> corners, Vector3 player, TraceView view,
        ExplorationText text, Func<Vector3, Vector3, bool> clear = null) =>
        Answer(routed, corners, player, view, text, clear, out _);

    /// <summary>The stretch query's answer; stretch says whether it is a stretch rather than no route or unavailable.</summary>
    internal static string Answer(bool routed, IReadOnlyList<Vector3> corners, Vector3 player, TraceView view,
        ExplorationText text, Func<Vector3, Vector3, bool> clear, out bool stretch)
    {
        stretch = false;
        if (!routed) return text("exploration.trace.no_route");
        if (corners == null) return text("exploration.trace.unavailable");
        var scratch = new RouteTrace(null, clear);
        scratch._corners.AddRange(corners);
        // A lone corner is the destination: the stretch runs from the player to it.
        if (scratch._corners.Count == 1) scratch._corners.Insert(0, player);
        if (scratch._corners.Count < 2 || scratch.Due(player, view, out _) is not { } due) return text("exploration.trace.no_route");
        // A route that exists never answers "no route": under one step left still reads as one step.
        int steps = Math.Max(1, ExplorationCatalog.Steps(due.Leg.Length, view.StepLength));
        stretch = true;
        return RouteLegs.Phrase(due.Leg, steps, view.LevelHeight, text);
    }

    /// <summary>
    /// The turn ending the stretch walked now, and how far it lies ahead along that stretch, for the countdown. The
    /// stretch is the one spoken: same-direction segments joined, a folded jog skipped. Its end is where the direction
    /// changes, so the last beep means "turn now". False when the stretch runs to the destination, which is no turn.
    /// It ignores the speech lead: the count runs to the corner even when its next stretch was spoken early.
    /// </summary>
    internal bool TryNextTurn(Vector3 player, TraceView view, out Vector3 corner, out float ahead)
    {
        corner = default;
        ahead = 0;
        if (_corners.Count <= 2) return false;
        // Joined from where the player was when this corner became the next one, not from the live player: walking
        // beside the line, the bearing to a near corner can fall in the next stretch's sector, which would move the
        // count to the corner after, or end it, just before the turn.
        var run = Stretch(_stretchFrom ?? _corners[0], 1, view);
        if (run.Last < 0) return false;
        int segment = 1;
        if (Folds(player, run, view, out var next))
        {
            segment = run.Last + 1;
            run = next;
        }
        if (run.Last >= _corners.Count - 1) return false;
        // Along the segment the player is on (past a silent bend between re-plans, the next), then the rest.
        ahead = Ahead(player, _corners[segment - 1], _corners[segment]);
        while (segment < run.Last && ahead <= 0)
        {
            segment++;
            ahead = Ahead(player, _corners[segment - 1], _corners[segment]);
        }
        for (int index = segment + 1; index <= run.Last; index++)
            ahead += ExploredMap.Horizontal(_corners[index - 1], _corners[index]);
        corner = _corners[run.Last];
        return true;
    }

    /// <summary>Guidance ended (arrival, release, scene change) or the trace was turned off: silent, logged.</summary>
    internal void End(string reason)
    {
        _answeredKey = null;
        if (_key == null) return;
        Log($"ended reason={reason} key={_key}");
        Clear();
        _key = null;
    }

    private void Start(string key)
    {
        if (_key != null) Log($"ended reason=new-guidance key={_key}");
        Clear();
        _key = key;
        _cause = "start";
    }

    private void Clear()
    {
        _corners.Clear();
        _spokenDirection = null;
        _spokenTurn = _reached = _stretchFrom = null;
        _mismatchSince = null;
        _unavailableSaid = _waiting = false;
        _folds.Clear();
    }

    // What a re-plan did to the held route: nothing, a corner passed, or a changed route. The counters and the fold
    // decisions follow these events; _cause is only the label the next speech is logged with.
    private enum Change { None, Passed, Rerouted }

    // Fresh corners matching the held ones from the same point change nothing; from further along, a corner was
    // passed; not matching, the route changed, once the difference outlasts the grace period. Two routes match by
    // their turns, or failing that by their corners: a corner that splits a stretch without changing its spoken
    // direction is grid noise of the straightening, not a different route, and walking past it passes no turn.
    private void Plan(IReadOnlyList<Vector3> fresh, double now, TraceView view)
    {
        if (fresh.Count < 2) return;
        _waiting = false;
        if (_corners.Count == 0)
        {
            Accept(fresh, Change.None);
            return;
        }
        // By turns first, so a bend coming or going is neither a pass nor a change; by corners when a stretch on a
        // sector boundary makes a corner a turn in one plan and not the other.
        int from = MatchFrom(Turns(_corners, view), Turns(fresh, view));
        if (from < 1) from = MatchFrom(_corners, fresh);
        if (from >= 1)
        {
            if (_mismatchSince is { } since)
                Log(Invariant($"suppressed reason=mismatch-cleared after={now - since:F2}s"));
            _mismatchSince = null;
            Accept(fresh, from > 1 ? Change.Passed : Change.None);
            return;
        }
        if (_mismatchSince is not { } first)
        {
            _mismatchSince = now;
            Log(Invariant($"held reason=mismatch corners={fresh.Count} was={_corners.Count}"));
            return;
        }
        if (now - first < MismatchGraceSeconds) return;
        Log(Invariant($"route changed after={now - first:F2}s corners={fresh.Count} was={_corners.Count} held={Points(_corners)} fresh={Points(fresh)}"));
        _mismatchSince = null;
        Accept(fresh, Change.Rerouted);
    }

    private void Accept(IReadOnlyList<Vector3> fresh, Change change)
    {
        if (change == Change.Passed)
        {
            Passes++;
            _cause = "passed";
        }
        else if (change == Change.Rerouted)
        {
            Reroutes++;
            _cause = "reroute";
        }
        // A decision is kept while its stretch is still on the route, so a stretch first seen long stays unfolded
        // however near its corner the player is when the route is replaced.
        if (change != Change.None) _folds.RemoveAll(decision => !Holds(fresh, decision));
        if (_corners.Count < 2 || !Same(_corners[1], fresh[1])) _stretchFrom = fresh[0];
        _corners.Clear();
        _corners.AddRange(fresh);
    }

    // Where the fresh points after the player line up with the held ones; -1 when they do not.
    private static int MatchFrom(IReadOnlyList<Vector3> held, IReadOnlyList<Vector3> fresh)
    {
        int from = held.Count - fresh.Count + 1;
        if (from < 1) return -1;
        for (int index = 1; index < fresh.Count; index++)
            if (!Same(fresh[index], held[from + index - 1])) return -1;
        return from;
    }

    // The route's start, the corners where the spoken direction changes, and its end: corners between two segments in
    // one direction are left out, as RouteLegs.From joins those segments.
    private static List<Vector3> Turns(IReadOnlyList<Vector3> corners, TraceView view)
    {
        var turns = new List<Vector3> { corners[0] };
        string direction = null;
        for (int index = 1; index < corners.Count; index++)
        {
            string heading = GuidanceGeometry.Direction(corners[index] - corners[index - 1], view.Forward, view.Right);
            if (heading == null) continue;
            if (direction != null && heading != direction) turns.Add(corners[index - 1]);
            direction = heading;
        }
        if (corners.Count > 1) turns.Add(corners[^1]);
        return turns;
    }

    private static string Points(IReadOnlyList<Vector3> points)
    {
        var parts = new string[points.Count];
        for (int index = 0; index < points.Count; index++) parts[index] = Invariant($"{points[index].X:F1},{points[index].Z:F1}");
        return string.Join(" ", parts);
    }

    private string Announce(Vector3 player, TraceView view, ExplorationText text)
    {
        if (Due(player, view, out int end) is not { } due) return null;
        if (end == 2) _reached = _corners[1];
        if (_spokenTurn is { } spoken && Same(spoken, due.Turn))
        {
            // The same stretch: follow its corner as re-plans move it within the tolerance.
            _spokenTurn = due.Turn;
            return null;
        }
        string reason = _spokenDirection == null ? "start" : end == 2 ? "corner" : _cause;
        string where = Invariant($"turn={due.Turn.X:F1},{due.Turn.Z:F1}");
        if (_spokenDirection != null && due.Leg.Direction == _spokenDirection)
        {
            Adopt(due);
            Log($"suppressed reason=same-direction cause={reason} direction={due.Leg.Direction} {where}");
            return null;
        }
        int steps = ExplorationCatalog.Steps(due.Leg.Length, view.StepLength);
        Adopt(due);
        if (steps < 1)
        {
            Log(Invariant($"suppressed reason=under-one-step cause={reason} length={due.Leg.Length:F1} {where}"));
            return null;
        }
        string said = RouteLegs.Phrase(due.Leg, steps, view.LevelHeight, text);
        Log(Invariant($"spoke reason={reason} text={said} steps={steps} rise={due.Leg.Rise:F1} {where}"));
        return said;
    }

    private void Adopt(DueStretch due)
    {
        _spokenTurn = due.Turn;
        _spokenDirection = due.Leg.Direction;
    }

    private readonly record struct DueStretch(RouteLeg Leg, Vector3 Turn);

    // One stretch as spoken: consecutive segments in one direction joined, ending at _corners[Last].
    private readonly record struct Run(RouteLeg Leg, int Last);

    private readonly record struct FoldDecision(Vector3 Corner, Vector3 After, bool Fold);

    // The stretch the player should be told now: the one walked, or the next once its corner is within the lead (or
    // already reached). Its turn is the corner ending its first segment; later segments in its direction join it.
    private DueStretch? Due(Vector3 player, TraceView view, out int end)
    {
        float lead = Math.Max(ReachRadius, view.LeadSteps * view.StepLength);
        end = 1;
        if (_corners.Count > 2 && (Ahead(player, _corners[0], _corners[1]) <= lead ||
            _reached is { } reached && Same(reached, _corners[1])))
            end = 2;
        var run = Stretch(end == 1 ? player : _corners[end - 1], end, view);
        if (run.Last < 0) return null;
        return Folds(player, run, view, out var next)
            ? new DueStretch(next.Leg, _corners[run.Last + 1])
            : new DueStretch(run.Leg, _corners[end]);
    }

    // The stretch from origin through _corners[from] onward, as RouteLegs.From joins it; Last is -1 when no segment
    // has a direction.
    private Run Stretch(Vector3 origin, int from, TraceView view)
    {
        string direction = null;
        float length = 0, rise = 0;
        int last = -1;
        var previous = origin;
        for (int index = from; index < _corners.Count; index++)
        {
            var delta = _corners[index] - previous;
            previous = _corners[index];
            string heading = GuidanceGeometry.Direction(delta, view.Forward, view.Right);
            if (heading == null) continue;
            if (direction == null) direction = heading;
            else if (heading != direction) break;
            length += new Vector2(delta.X, delta.Z).Length();
            rise += delta.Y;
            last = index;
        }
        return new Run(new RouteLeg(direction, length, rise), last);
    }

    // Whether run is a short jog skipped in favour of the stretch after it (next). A jog can be the way past a wall's
    // end, so it folds only when the line from the player past it is clear. Decided once per jog corner, the first
    // time its stretch is seen: a stretch first seen four steps or longer never folds, so walking up to a corner does
    // not turn it into a jog. A route's last stretch never folds, as nothing follows it.
    private bool Folds(Vector3 player, Run run, TraceView view, out Run next)
    {
        next = default;
        if (run.Last >= _corners.Count - 1) return false;
        var corner = _corners[run.Last];
        var after = _corners[run.Last + 1];
        next = Stretch(corner, run.Last + 1, view);
        if (next.Last < 0) return false;
        if (Decided(corner, after) is { } known) return known;
        int steps = ExplorationCatalog.Steps(run.Leg.Length, view.StepLength);
        bool fold = false;
        if (steps < ShortStretchSteps)
        {
            fold = _clear != null && _clear(player, after);
            Log(Invariant($"{(fold ? "folded" : "kept-short")} steps={steps} reason={(fold ? "clear-line" : "blocked")} corner={corner.X:F1},{corner.Z:F1}"));
        }
        _folds.Add(new FoldDecision(corner, after, fold));
        return fold;
    }

    private bool? Decided(Vector3 corner, Vector3 after)
    {
        foreach (var decision in _folds)
            if (Same(decision.Corner, corner) && Same(decision.After, after)) return decision.Fold;
        return null;
    }

    // Whether the stretch a decision was made for is still on the route: its corner, and later the one after it (a
    // bend may have come between them).
    private static bool Holds(IReadOnlyList<Vector3> corners, FoldDecision decision)
    {
        int corner = -1;
        for (int index = 1; index < corners.Count; index++)
        {
            if (corner < 0 && Same(corners[index], decision.Corner)) corner = index;
            else if (corner > 0 && Same(corners[index], decision.After)) return true;
        }
        return false;
    }

    // How far the corner still lies ahead along its stretch: a player walking beside the straightened line, or
    // rounding the corner wide, still reaches it level with it.
    internal static float Ahead(Vector3 player, Vector3 start, Vector3 corner)
    {
        var line = new Vector2(corner.X - start.X, corner.Z - start.Z);
        var left = new Vector2(corner.X - player.X, corner.Z - player.Z);
        float length = line.Length();
        return length > 0 ? Vector2.Dot(left, line) / length : left.Length();
    }

    private static bool Same(Vector3 a, Vector3 b) => ExploredMap.Horizontal(a, b) <= CornerTolerance;

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private void Log(string line) => _log?.Invoke("[Route trace] " + line);
}
