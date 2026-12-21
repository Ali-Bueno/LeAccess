namespace LeAccess.Accessibility.ModMenu;

/// <summary>After a binding capture ends, the menu ignores its commands until every input it reads is up, so the
/// button or key just bound is not also read as a cursor move. A cap keeps a stuck or vanished input from locking the
/// menu (reference/controls-bindings.md).</summary>
internal sealed class MenuReleaseGate
{
    internal const double MaxSeconds = 2;
    private bool _armed;
    private double _armedAt;

    internal void Arm(double now) { _armed = true; _armedAt = now; }

    internal void Clear() => _armed = false;

    /// <summary>True while commands must be ignored; anyHeld is asked only while armed.</summary>
    internal bool Blocks(double now, System.Func<bool> anyHeld)
    {
        if (!_armed) return false;
        if (now - _armedAt >= MaxSeconds || !anyHeld()) { _armed = false; return false; }
        return true;
    }
}
