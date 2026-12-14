using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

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
    private double? _mismatchSince;
    private bool _unavailableSaid, _waiting;
    // Where in _corners the countdown's turn lies when the stretch now due folded a short one away; -1 otherwise.
    private int _foldedTurn = -1;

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
        if (fresh != null) Plan(fresh, now);
        return _corners.Count < 2 ? null : Announce(player, view, text);
    }

    /// <summary>Straightening the route failed: said once per guidance.</summary>
    internal string Unavailable(string key, ExplorationText text)
    {
        if (key == null) return null;
        if (key != _key) Start(key);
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
        ExplorationText text, Func<Vector3, Vector3, bool> clear = null)
    {
        if (!routed) return text("exploration.trace.no_route");
        if (corners == null) return text("exploration.trace.unavailable");
        var scratch = new RouteTrace(null, clear);
        scratch._corners.AddRange(corners);
        // A lone corner is the destination: the stretch runs from the player to it.
        if (scratch._corners.Count == 1) scratch._corners.Insert(0, player);
        if (scratch._corners.Count < 2 || scratch.Due(player, view, out _) is not { } due) return text("exploration.trace.no_route");
        // A route that exists never answers "no route": under one step left still reads as one step.
        int steps = Math.Max(1, ExplorationCatalog.Steps(due.Leg.Length, view.StepLength));
        return RouteLegs.Phrase(due.Leg, steps, view.LevelHeight, text);
    }

    /// <summary>
    /// How far the next turn lies ahead along its stretch, and that turn's corner, for the countdown; false when the
    /// held route has no corner left to turn at.
    /// </summary>
    internal bool TryNextTurn(Vector3 player, out Vector3 corner, out float ahead)
    {
        corner = default;
        ahead = 0;
        if (_corners.Count <= 2) return false;
        // A folded stretch has no beeps for the corner it skipped: the countdown runs to the spoken stretch's turn.
        int turn = _foldedTurn >= 2 && _foldedTurn < _corners.Count ? _foldedTurn : 1;
        corner = _corners[turn];
        ahead = Ahead(player, _corners[turn - 1], corner);
        return true;
    }

    /// <summary>Guidance ended (arrival, release, scene change) or the trace was turned off: silent, logged.</summary>
    internal void End(string reason)
    {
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
        _spokenTurn = _reached = null;
        _mismatchSince = null;
        _unavailableSaid = _waiting = false;
        _foldedTurn = -1;
    }

    // Fresh corners matching the held ones from the same point change nothing; from further along, a corner was
    // passed; not matching, the route changed, once the difference outlasts the grace period.
    private void Plan(IReadOnlyList<Vector3> fresh, double now)
    {
        if (fresh.Count < 2) return;
        _waiting = false;
        if (_corners.Count == 0)
        {
            Accept(fresh, _cause);
            return;
        }
        int from = MatchFrom(fresh);
        if (from >= 1)
        {
            if (_mismatchSince is { } since)
                Log(Invariant($"suppressed reason=mismatch-cleared after={now - since:F2}s"));
            _mismatchSince = null;
            Accept(fresh, from > 1 ? "passed" : _cause);
            return;
        }
        if (_mismatchSince is not { } first)
        {
            _mismatchSince = now;
            Log(Invariant($"held reason=mismatch corners={fresh.Count} was={_corners.Count}"));
            return;
        }
        if (now - first < MismatchGraceSeconds) return;
        Log(Invariant($"route changed after={now - first:F2}s corners={fresh.Count} was={_corners.Count}"));
        _mismatchSince = null;
        Accept(fresh, "reroute");
    }

    private void Accept(IReadOnlyList<Vector3> fresh, string cause)
    {
        if (cause == "passed") Passes++;
        else if (cause == "reroute") Reroutes++;
        _corners.Clear();
        _corners.AddRange(fresh);
        _cause = cause;
    }

    // Where the fresh corners after the player line up with the held ones; -1 when they do not.
    private int MatchFrom(IReadOnlyList<Vector3> fresh)
    {
        int from = _corners.Count - fresh.Count + 1;
        if (from < 1) return -1;
        for (int index = 1; index < fresh.Count; index++)
            if (!Same(fresh[index], _corners[from + index - 1])) return -1;
        return from;
    }

    private string Announce(Vector3 player, TraceView view, ExplorationText text)
    {
        _foldedTurn = -1;
        if (Due(player, view, out int end) is not { } due) return null;
        if (due.FoldedTurn >= 0) _foldedTurn = due.FoldedTurn;
        if (end == 2) _reached = _corners[1];
        if (_spokenTurn is { } spoken && Same(spoken, due.Turn))
        {
            // The same stretch: follow its corner as re-plans move it within the tolerance.
            _spokenTurn = due.Turn;
            return null;
        }
        if (due.Note != null) Log(due.Note);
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

    private readonly record struct DueStretch(RouteLeg Leg, Vector3 Turn, string Note = null, int FoldedTurn = -1);

    // The stretch the player should be told now: the one walked, or the next once its corner is within the lead (or
    // already reached). Its turn is the corner ending its first segment; later segments in its direction join it.
    private DueStretch? Due(Vector3 player, TraceView view, out int end)
    {
        float lead = Math.Max(ReachRadius, view.LeadSteps * view.StepLength);
        end = 1;
        if (_corners.Count > 2 && (Ahead(player, _corners[0], _corners[1]) <= lead ||
            _reached is { } reached && Same(reached, _corners[1])))
            end = 2;
        var points = new List<Vector3>(_corners.Count - end + 2) { end == 1 ? player : _corners[end - 1] };
        for (int index = end; index < _corners.Count; index++) points.Add(_corners[index]);
        var legs = RouteLegs.From(points, view.Forward, view.Right);
        if (legs.Count == 0) return null;
        if (legs.Count < 2 || ExplorationCatalog.Steps(legs[0].Length, view.StepLength) >= ShortStretchSteps)
            return new DueStretch(legs[0], _corners[end]);
        // A short jog: it can be the way past a wall's end, so it is skipped only when the line past it is clear.
        int following = RouteLegs.FirstLegEnd(points, view.Forward, view.Right) + 1;
        if (following <= 0 || following >= points.Count) return new DueStretch(legs[0], _corners[end]);
        int steps = ExplorationCatalog.Steps(legs[0].Length, view.StepLength);
        if (_clear != null && _clear(player, points[following]))
            return new DueStretch(legs[1], points[following], Invariant($"folded steps={steps} reason=clear-line"),
                end + following - 1);
        return new DueStretch(legs[0], _corners[end], Invariant($"kept-short steps={steps} reason=blocked"));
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
