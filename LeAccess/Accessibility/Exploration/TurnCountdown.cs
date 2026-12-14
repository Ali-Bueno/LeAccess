using System;
using System.Numerics;

namespace LeAccess.Accessibility.Exploration;

// Which countdown beep is due on the way to the next turn, by distance along the stretch and never by time. It
// decides only; the sounds are played elsewhere. No game types, so tests compile it.
/// <remarks>See reference/route-trace.md.</remarks>
internal sealed class TurnCountdown
{
    /// <summary>The three sounds in the order they were made: far, near, here.</summary>
    internal const int Sounds = 3;
    internal const int MaxBeeps = Sounds;
    internal const int DefaultBeeps = 3;
    internal const int MinDistanceSteps = 1, DefaultDistanceSteps = 9, MaxDistanceSteps = 30;

    // The fastest the player is taken to run, in units a second. A corner the player reached can vanish from the route
    // at a re-plan up to one interval after the last tick that measured it, so a corner last measured within the reach
    // radius plus this travel was reached; further out it was cut early. An estimate, not yet checked in play.
    internal const float FastestWalkSpeed = 8f;
    /// <summary>How far from a corner its last measurement may be for the corner to count as reached when it vanishes.</summary>
    internal const float ReachedAtReplan = RouteTrace.ReachRadius + FastestWalkSpeed * (float)BeaconState.RouteRefreshSeconds;

    private Vector3? _corner;
    private float _ahead;
    // How many of this corner's beeps are spent: played, or passed before the corner was first seen.
    private int _spent, _beeps;
    private Skip? _skip;

    /// <summary>A countdown dropped before its last beep: the corner it counted toward and the sound that never played.</summary>
    internal readonly record struct Skip(Vector3 Corner, int Sound);

    /// <summary>A "here" beep played for a corner that left the route as the player reached it, and where it was last measured.</summary>
    internal readonly record struct Reached(Vector3 Corner, float Ahead);

    private Reached? _reached;

    /// <summary>The corner whose "here" beep the last Update returned because the corner vanished at a re-plan; null otherwise. Once.</summary>
    internal Reached? TakeReached()
    {
        var reached = _reached;
        _reached = null;
        return reached;
    }

    /// <summary>The countdown dropped since the last call, once; null when none. For the log only.</summary>
    internal Skip? TakeSkip()
    {
        var skip = _skip;
        _skip = null;
        return skip;
    }

    /// <summary>Forget the corner: guidance ended, the trace turned off or the route went away.</summary>
    internal void Reset()
    {
        NoteSkip();
        _corner = null;
    }

    /// <summary>
    /// The route no longer has a next turn: the corner the countdown followed was the last before the destination and
    /// has left it. passed says the trace found the player walked past it; a route change is never a reached corner.
    /// Returns the here sound when the corner was reached, else -1 with the countdown dropped as by Reset.
    /// </summary>
    internal int Ended(bool passed)
    {
        _reached = null;
        int sound = -1;
        if (passed && _corner is { } gone && _spent < _beeps && _ahead <= ReachedAtReplan)
        {
            sound = Sounds - 1;
            _reached = new Reached(gone, _ahead);
            _spent = _beeps;
        }
        Reset();
        return sound;
    }

    // The last beep is the only one that matters; one corner is reported once.
    private void NoteSkip()
    {
        if (_corner is { } corner && _spent < _beeps) _skip = new Skip(corner, Sounds - 1);
    }

    /// <summary>
    /// The sound (0 far, 1 near, 2 here) to play now, or -1. corner is the next turn and ahead how far it lies along
    /// its stretch. A corner not seen before starts a fresh countdown, and beeps already passed for it stay silent.
    /// Each beep fires once per corner, however the distance jitters. cornerPassed says the trace found the player walked
    /// past the old corner since the last look; only then can a corner that vanished count as reached, never on a reroute.
    /// </summary>
    internal int Update(Vector3 corner, float ahead, float stepLength, int beeps, int distanceSteps, bool cornerPassed = false)
    {
        beeps = Math.Clamp(beeps, 0, MaxBeeps);
        if (beeps == 0 || !(stepLength > 0) || !float.IsFinite(ahead))
        {
            _corner = null;
            return -1;
        }
        _reached = null;
        bool fresh = _corner is not { } known || ExploredMap.Horizontal(known, corner) > RouteTrace.CornerTolerance;
        int arrived = -1;
        if (fresh && cornerPassed && _corner is { } gone && _spent < _beeps && _ahead <= ReachedAtReplan)
        {
            // The old corner left the route with the player at it: reached, so its last beep sounds now.
            arrived = Sounds - 1;
            _reached = new Reached(gone, _ahead);
            _spent = _beeps;
        }
        if (fresh) NoteSkip();
        // Jitter within the tolerance is the same corner: follow it without starting over.
        _corner = corner;
        _ahead = ahead;
        _beeps = beeps;
        if (fresh) _spent = 0;
        int due = -1, passed = 0;
        for (int beep = 0; beep < beeps; beep++)
        {
            if (ahead > Threshold(beep, beeps, stepLength, distanceSteps)) break;
            passed = beep + 1;
            if (beep >= _spent) due = beep;
        }
        // When walking fast crosses several thresholds in one look, only the latest sounds.
        if (passed > _spent) _spent = passed;
        if (fresh) return arrived;
        return due < 0 ? -1 : Sounds - beeps + due;
    }

    /// <summary>The distance at which beep (0 first) of beeps sounds: here at the turn, the rest evenly back to the lead-in.</summary>
    internal static float Threshold(int beep, int beeps, float stepLength, int distanceSteps)
    {
        float reach = RouteTrace.ReachRadius;
        float far = Math.Max(reach, Math.Clamp(distanceSteps, MinDistanceSteps, MaxDistanceSteps) * stepLength);
        return beeps <= 1 ? reach : reach + (far - reach) * (beeps - 1 - beep) / (beeps - 1);
    }
}

// What became of each countdown beep, for the log: "countdown sound=N" only for a beep that played, "not-played" with
// the reason for one that did not. A sound that failed to load is also said once a session. No game types.
/// <remarks>See reference/route-trace.md.</remarks>
internal sealed class CountdownBeeps
{
    private readonly Action<string> _log;
    private int _pending = -1;
    private string _where;
    private bool _unavailableSaid;

    internal CountdownBeeps(Action<string> log) => _log = log;

    /// <summary>The beep waiting for the output, or -1.</summary>
    internal int Pending => _pending;

    /// <summary>
    /// A beep is due. It waits for the output unless its sound failed to load or the volume is 0; a newer beep
    /// replaces one still waiting. True the first time this session a beep cannot play because its sound failed to load.
    /// </summary>
    internal bool Queue(int sound, string where, bool loaded, string failure, int volume)
    {
        if (!loaded)
        {
            NotPlayed(sound, where, $"load-failed failure={failure ?? "unknown"}");
            if (_unavailableSaid) return false;
            _unavailableSaid = true;
            return true;
        }
        if (volume <= 0)
        {
            NotPlayed(sound, where, "volume-off");
            return false;
        }
        Drop("replaced");
        _pending = sound;
        _where = where;
        return false;
    }

    /// <summary>The output is free: the waiting beep, logged as played, or -1.</summary>
    internal int Take()
    {
        int sound = _pending;
        if (sound < 0) return -1;
        _pending = -1;
        _log?.Invoke($"[Route trace] countdown sound={sound} {_where}");
        return sound;
    }

    /// <summary>The waiting beep will not play (silenced or replaced): logged with the reason.</summary>
    internal void Drop(string reason)
    {
        if (_pending < 0) return;
        NotPlayed(_pending, _where, reason);
        _pending = -1;
    }

    /// <summary>A new session: the unavailable speech may be said again.</summary>
    internal void Reset()
    {
        _pending = -1;
        _unavailableSaid = false;
    }

    private void NotPlayed(int sound, string where, string reason) =>
        _log?.Invoke($"[Route trace] countdown not-played sound={sound} reason={reason} {where}");
}
