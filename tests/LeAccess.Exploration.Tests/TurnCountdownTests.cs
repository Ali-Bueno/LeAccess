using System.Numerics;
using LeAccess.Accessibility.Exploration;
using static Program;

// The turn countdown: which beep is due, by distance along the stretch (reference/route-trace.md).
internal static class TurnCountdownTests
{
    // A step of 2 units and a first beep 3 steps out: far at 6, near at 4, here at the reach radius (2).
    private const float Step = 2f;
    private const int Distance = 3;
    private static readonly Vector3 Corner = new(0, 0, 0);

    internal static void Run()
    {
        Thresholds();
        WalkTowardTheCorner();
        Jitter();
        CornerSwitch();
        FewerBeeps();
        Off();
        Skipped();
        ReachedAtReplan();
        Outcomes();
    }

    // Each beep logs "countdown sound=N" only when it plays; one that cannot logs why. A sound that failed to load is
    // said once a session.
    private static void Outcomes()
    {
        var log = new List<string>();
        var beeps = new CountdownBeeps(log.Add);
        Check(!beeps.Queue(0, "at=a", true, null, 100) && log.Count == 0, "a queued beep logs nothing until it plays");
        Check(beeps.Take() == 0 && log.Last() == "[Route trace] countdown sound=0 at=a" && beeps.Take() == -1, "a played beep is logged once");
        beeps.Queue(1, "at=b", true, null, 100);
        beeps.Queue(2, "at=c", true, null, 100);
        Check(log.Last() == "[Route trace] countdown not-played sound=1 reason=replaced at=b" && beeps.Take() == 2,
            "a beep replaced while waiting is logged as not played");
        Check(beeps.Queue(1, "at=d", false, "turn-near:IOException", 100), "the first unloaded sound asks for the unavailable speech");
        Check(log.Last() == "[Route trace] countdown not-played sound=1 reason=load-failed failure=turn-near:IOException at=d" &&
            beeps.Pending == -1, "an unloaded sound is logged as not played and never waits");
        Check(!beeps.Queue(2, "at=e", false, "turn-here:IOException", 100), "the unavailable speech is said once a session");
        Check(!beeps.Queue(0, "at=f", true, null, 0) && log.Last().Contains("reason=volume-off") && beeps.Pending == -1,
            "volume 0 logs not played");
        beeps.Queue(0, "at=g", true, null, 100);
        beeps.Drop("silenced");
        Check(log.Last() == "[Route trace] countdown not-played sound=0 reason=silenced at=g" && beeps.Take() == -1,
            "a silenced beep is logged as not played");
        Check(log.Count(line => line.Contains("countdown sound=")) == 2, "only played beeps log countdown sound=");
        beeps.Reset();
        Check(beeps.Queue(1, "at=h", false, null, 100), "a new session may say it again");
    }

    // Walks the stretch from 20 units out down to the corner in small moves; returns the sounds with where each fired.
    private static List<(int Sound, float Ahead)> Walk(TurnCountdown countdown, Vector3 corner, float from, float to, int beeps)
    {
        var heard = new List<(int, float)>();
        for (float ahead = from; ahead >= to; ahead -= 0.25f)
            if (countdown.Update(corner, ahead, Step, beeps, Distance) is var sound and >= 0) heard.Add((sound, ahead));
        return heard;
    }

    private static void Thresholds()
    {
        Near(6, TurnCountdown.Threshold(0, 3, Step, Distance), 1e-4, "far beep at the lead-in distance");
        Near(4, TurnCountdown.Threshold(1, 3, Step, Distance), 1e-4, "near beep halfway between");
        Near(RouteTrace.ReachRadius, TurnCountdown.Threshold(2, 3, Step, Distance), 1e-4, "here beep at the reach radius");
        Near(RouteTrace.ReachRadius, TurnCountdown.Threshold(0, 1, Step, Distance), 1e-4, "one beep is the turn itself");
        // A lead-in shorter than the reach cannot put a beep past the turn.
        Near(RouteTrace.ReachRadius, TurnCountdown.Threshold(0, 3, 0.1f, 1), 1e-4, "never later than the turn");
    }

    private static void WalkTowardTheCorner()
    {
        var heard = Walk(new TurnCountdown(), Corner, 20, -1, 3);
        Check(heard.Count == 3, $"three beeps on the way to the corner, heard {heard.Count}");
        Check(heard[0].Sound == 0 && heard[1].Sound == 1 && heard[2].Sound == 2, "far, near, here in order");
        Near(6, heard[0].Ahead, 0.25, "far fires at three steps");
        Near(4, heard[1].Ahead, 0.25, "near fires halfway");
        Near(RouteTrace.ReachRadius, heard[2].Ahead, 0.25, "here fires at the turn");
    }

    private static void Jitter()
    {
        var countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 5, 3);
        // Backward and forward across the near threshold: nothing already heard sounds again.
        int again = 0;
        foreach (float ahead in new[] { 7f, 3.9f, 4.2f, 3.8f, 6.5f, 5.9f, 4.1f, 3.9f })
            if (countdown.Update(Corner, ahead, Step, 3, Distance) >= 0) again++;
        Check(again == 1, $"jitter refires nothing it already played (only the near beep, once, was new): {again}");
        var corner = new Vector3(0.5f, 0, 0.5f);
        Check(countdown.Update(corner, 1.5f, Step, 3, Distance) == 2, "here sounds once, the corner drifting within the tolerance");
        Check(countdown.Update(corner, 3f, Step, 3, Distance) < 0 && countdown.Update(corner, 1.5f, Step, 3, Distance) < 0,
            "stepping back and forth at the turn is silent");
    }

    private static void CornerSwitch()
    {
        var countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 8, 3);
        // The route now has another next corner, 8 units out: its countdown starts afresh.
        var other = new Vector3(30, 0, 0);
        Check(countdown.Update(other, 8, Step, 3, Distance) < 0, "a new corner is silent when first seen");
        var heard = Walk(countdown, other, 8, -1, 3);
        Check(heard.Count == 3 && heard[0].Sound == 0 && heard[2].Sound == 2, "the new corner counts down from the start");
        // A corner first seen already inside the far and near distances: those do not play late, only here.
        var late = new Vector3(60, 0, 0);
        Check(countdown.Update(late, 3, Step, 3, Distance) < 0, "beeps already passed for a new corner do not play late");
        var rest = Walk(countdown, late, 3, -1, 3);
        Check(rest.Count == 1 && rest[0].Sound == 2, "only the beep still ahead sounds for it");
        // Reset forgets the corner, so the same one counts down again.
        countdown.Reset();
        Check(countdown.Update(late, 3, Step, 3, Distance) < 0 && Walk(countdown, late, 3, -1, 3).Count == 1,
            "after a reset the corner is new again: seen inside the range, only here is left");
    }

    private static void Skipped()
    {
        var countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 8, 3);
        Check(countdown.TakeSkip() is null, "a countdown still running reports no skip");
        // The corner is dropped before the here beep: reported once, with the corner and the here sound.
        var other = new Vector3(30, 0, 0);
        countdown.Update(other, 8, Step, 3, Distance);
        var skip = countdown.TakeSkip();
        Check(skip is { Sound: 2 } && skip.Value.Corner == Corner, "a corner switch before here reports the dropped corner and sound 2");
        Check(countdown.TakeSkip() is null, "a skip is reported once");
        // A countdown that finished, or a corner jitter, reports nothing.
        Walk(countdown, other, 8, -1, 3);
        countdown.Update(new Vector3(60, 0, 0), 20, Step, 3, Distance);
        Check(countdown.TakeSkip() is null, "a countdown that played its here beep is not a skip");
        // Reset mid-count (route ended) reports; turning the beeps off does not.
        countdown.Update(new Vector3(60, 0, 0), 5, Step, 3, Distance);
        countdown.Reset();
        Check(countdown.TakeSkip() is { Sound: 2 }, "a reset mid-count reports the skip");
        countdown.Update(Corner, 20, Step, 3, Distance);
        countdown.Update(Corner, 20, Step, 0, Distance);
        Check(countdown.TakeSkip() is null, "turning the beeps off is not a skip");
    }

    // A corner that leaves the route with the player within the reach radius plus one re-plan's travel was reached: its
    // here beep sounds with the corner's own position, and it is no skip. One cut well early is still a skip.
    private static void ReachedAtReplan()
    {
        var other = new Vector3(30, 0, 0);
        var countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 3, 3);
        countdown.Update(Corner, TurnCountdown.ReachedAtReplan - 0.1f, Step, 3, Distance);
        int sound = countdown.Update(other, 20, Step, 3, Distance, cornerPassed: true);
        Check(sound == 2 && countdown.TakeReached() is { } reached && reached.Corner == Corner, "a corner last seen within the margin sounds here when it vanishes");
        Check(countdown.TakeSkip() is null && countdown.TakeReached() is null, "a reached corner is no skip, and reported once");

        countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 3, 3);
        countdown.Update(Corner, TurnCountdown.ReachedAtReplan + 1f, Step, 3, Distance);
        Check(countdown.Update(other, 20, Step, 3, Distance, cornerPassed: true) < 0 && countdown.TakeReached() is null, "a corner cut well early stays silent");
        Check(countdown.TakeSkip() is { Sound: 2 }, "a corner cut well early is a skip");

        countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, -1, 3);
        Check(countdown.Update(other, 20, Step, 3, Distance, cornerPassed: true) < 0 && countdown.TakeSkip() is null, "a corner whose here already played sounds nothing more");

        // A corner that left by a reroute is never reached, however near it was.
        countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 3, 3);
        countdown.Update(Corner, 4f, Step, 3, Distance);
        Check(countdown.Update(other, 20, Step, 3, Distance, cornerPassed: false) < 0 && countdown.TakeReached() is null, "a corner that left by a reroute plays no here");
        Check(countdown.TakeSkip() is { Sound: 2 }, "a corner that left by a reroute is a skip");

        // The last turn before arrival: no next turn remains, and a passed corner still sounds here.
        countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 3, 3);
        countdown.Update(Corner, 4f, Step, 3, Distance);
        Check(countdown.Ended(passed: true) == 2 && countdown.TakeReached() is { } last && last.Corner == Corner, "the last turn sounds here when passed");
        Check(countdown.TakeSkip() is null, "the last turn passed is no skip");
        countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 3, 3);
        countdown.Update(Corner, 4f, Step, 3, Distance);
        Check(countdown.Ended(passed: false) < 0 && countdown.TakeReached() is null && countdown.TakeSkip() is { Sound: 2 }, "the last turn lost by a reroute plays no here and is a skip");
    }

    private static void FewerBeeps()
    {
        var two = Walk(new TurnCountdown(), Corner, 20, -1, 2);
        Check(two.Count == 2 && two[0].Sound == 1 && two[1].Sound == 2, "two beeps use near then here");
        Near(Distance * Step, two[0].Ahead, 0.25, "two beeps: the first at the lead-in distance");
        var one = Walk(new TurnCountdown(), Corner, 20, -1, 1);
        Check(one.Count == 1 && one[0].Sound == 2, "one beep is here");
        Near(RouteTrace.ReachRadius, one[0].Ahead, 0.25, "one beep sounds at the turn");
    }

    private static void Off()
    {
        Check(Walk(new TurnCountdown(), Corner, 20, -1, 0).Count == 0, "zero beeps is silent");
        var countdown = new TurnCountdown();
        Walk(countdown, Corner, 20, 7, 3);
        Check(countdown.Update(Corner, 3, Step, 0, Distance) < 0, "turned off mid-walk: silent");
        // Turned on again, the corner counts as new: what is already passed stays silent, then here sounds.
        Check(countdown.Update(Corner, 3, Step, 3, Distance) < 0, "turned back on, passed beeps do not play late");
        Check(countdown.Update(Corner, 1.5f, Step, 3, Distance) == 2, "and here still sounds at the turn");
    }
}
