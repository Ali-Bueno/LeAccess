using System;
using System.Collections.Generic;

namespace LeAccess.Accessibility.Exploration;

internal enum ExplorationCommand { None, CategoryPrevious, CategoryNext, EntryPrevious, EntryNext, Lock, Vitals, Gold, Status, RepeatEntry, TraceLock, TraceLockUnavailable, Minions }

// Pure stick logic: no Unity or Rewired types so it can be unit tested.
internal static class StickFlick
{
    // Match D2R's deliberate half-travel gesture on Rewired's normalized axes.
    internal const float PushThreshold = 0.5f;

    // Up/down step the category, left/right the entry. Only a push from neutral counts,
    // and the dominant axis decides, so one flick yields one command.
    internal static ExplorationCommand Detect(float x, float y, float previousX, float previousY)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(previousX) || !float.IsFinite(previousY))
            return ExplorationCommand.None;
        if (Math.Abs(previousX) >= PushThreshold || Math.Abs(previousY) >= PushThreshold)
            return ExplorationCommand.None;
        float ax = Math.Abs(x), ay = Math.Abs(y);
        if (Math.Max(ax, ay) < PushThreshold) return ExplorationCommand.None;
        if (ay >= ax) return y > 0 ? ExplorationCommand.CategoryPrevious : ExplorationCommand.CategoryNext;
        return x > 0 ? ExplorationCommand.EntryNext : ExplorationCommand.EntryPrevious;
    }
}

// The mod button's chords: Square vitals, Cross lock, Triangle gold and points, Circle repeats the scanner entry,
// R2 guides to the selected scanner entry by trace (and cancels it again); R2 from a pad whose trigger element is
// unknown only says the trace lock is unavailable.
internal static class FaceButtonCommand
{
    internal static ExplorationCommand For(bool square, bool cross, bool triangle, bool circle, bool rightTrigger,
        bool rightTriggerUnavailable = false) =>
        square ? ExplorationCommand.Vitals : cross ? ExplorationCommand.Lock : triangle ? ExplorationCommand.Gold
        : circle ? ExplorationCommand.RepeatEntry : rightTrigger ? ExplorationCommand.TraceLock
        : rightTriggerUnavailable ? ExplorationCommand.TraceLockUnavailable : ExplorationCommand.None;
}

// The R2 chord acts only on a pad whose own trigger element is known (element >= 0): only then is the trigger's
// binding (ability 5) switched off while the mod button is held. Otherwise one press would lock and cast.
internal static class RightTriggerChord
{
    internal static ExplorationCommand For(bool pressed, int element) =>
        !pressed ? ExplorationCommand.None
        : element >= 0 ? ExplorationCommand.TraceLock : ExplorationCommand.TraceLockUnavailable;
}

// How a guidance lock speaks and sounds: the beacon's pings (Cross), or the route trace's speech and countdown (R2).
internal enum GuidanceMode { Beacon, Trace }

internal enum TraceAction { Start, Retarget, SwitchToTrace, Cancel, Empty }

internal enum RepeatChoice { Entry, Stretch }

// What R2 does, from the selected entry's key (null when none), the locked key (null when none) and the lock's mode.
// Nothing selected is empty, as Circle says. The locked entry cancels in trace mode and switches to it from beacon mode.
internal static class TraceGuide
{
    internal static TraceAction Decide(string selectedKey, string lockedKey, GuidanceMode mode)
    {
        if (selectedKey == null) return TraceAction.Empty;
        if (selectedKey == lockedKey) return mode == GuidanceMode.Trace ? TraceAction.Cancel : TraceAction.SwitchToTrace;
        return lockedKey == null ? TraceAction.Start : TraceAction.Retarget;
    }

    // Circle: while trace speech is active for the current guidance it speaks the current stretch, else the entry.
    internal static RepeatChoice Repeat(bool locked, GuidanceMode mode, bool traceBeaconGuidance) =>
        locked && (mode == GuidanceMode.Trace || traceBeaconGuidance) ? RepeatChoice.Stretch : RepeatChoice.Entry;
}

// PlayStation pads open the game's controller menu with the touchpad, leaving Create free; on other
// pads Back/View opens that menu, so L3 (the visual-only overlay map) becomes the mod button.
internal enum ModifierButton { Back, LeftStick }

internal static class ModifierChoice
{
    internal static ModifierButton For(bool playStationPad, bool leftStickOnOtherPads) =>
        !playStationPad && leftStickOnOtherPads ? ModifierButton.LeftStick : ModifierButton.Back;
}

// Without the Create modifier the right stick belongs to the game (minion commands).
internal static class ScannerGate
{
    internal static ExplorationCommand Controller(bool modifierHeld, ExplorationCommand flick) =>
        modifierHeld ? flick : ExplorationCommand.None;
}

// Remembers exactly which bindings the mod disabled so only those are ever re-enabled.
internal sealed class BindingSuppression<T>
{
    private readonly List<T> _disabled = new();

    internal int Count => _disabled.Count;

    internal void Record(T item) => _disabled.Add(item);

    // Re-enables (via enable) every item whose own hardware is no longer held. Items still held
    // stay in the ledger for a later frame. Returns the number restored.
    internal int ReleaseWhenUp(Func<T, bool> isHeld, Action<T> enable)
    {
        int restored = 0;
        for (int i = _disabled.Count - 1; i >= 0; i--)
        {
            var item = _disabled[i];
            bool held;
            try { held = isHeld(item); }
            catch { held = false; }
            if (held) continue;
            _disabled.RemoveAt(i);
            Restore(item, enable);
            restored++;
        }
        return restored;
    }

    // Re-enables everything regardless of hardware state; the ledger is always emptied.
    internal int RestoreAll(Action<T> enable)
    {
        var items = _disabled.ToArray();
        _disabled.Clear();
        foreach (var item in items) Restore(item, enable);
        return items.Length;
    }

    private static void Restore(T item, Action<T> enable)
    {
        try { enable(item); }
        catch { /* a collected map object has nothing left to restore */ }
    }
}
