namespace LeAccess.Accessibility.Controls;

internal enum CaptureStep { Wait, Cancel, Bind }

// Which pad input a capture takes this frame. A button that is the mod button on some pad cannot be bound, and
// pressing one cancels the capture: Back always (Create on PlayStation pads), and L3 while it is the mod button of
// the other pads (Exploration/LeftStickOnOtherPads).

internal static class PadCapture
{
    // The order decides when several inputs fire in one frame.
    private static readonly PadInput[] Order =
    {
        PadInput.FaceSouth, PadInput.FaceEast, PadInput.FaceWest, PadInput.FaceNorth,
        PadInput.LeftShoulder, PadInput.RightShoulder, PadInput.LeftTrigger, PadInput.RightTrigger,
        PadInput.DPadUp, PadInput.DPadDown, PadInput.DPadLeft, PadInput.DPadRight,
        PadInput.RightStickUp, PadInput.RightStickDown, PadInput.RightStickLeft, PadInput.RightStickRight,
        PadInput.RightStickPress, PadInput.LeftStickPress, PadInput.Start, PadInput.Back
    };

    internal static bool IsExcluded(PadInput input, bool leftStickOnOtherPads) =>
        input == PadInput.Back || input == PadInput.LeftStickPress && leftStickOnOtherPads;

    internal static (CaptureStep Step, PadInput Input) Decide(PadFrame pressed, bool leftStickOnOtherPads)
    {
        if (pressed.Has(PadInput.Back) || leftStickOnOtherPads && pressed.Has(PadInput.LeftStickPress))
            return (CaptureStep.Cancel, PadInput.None);
        foreach (var input in Order)
            if (pressed.Has(input)) return (CaptureStep.Bind, input);
        return (CaptureStep.Wait, PadInput.None);
    }
}
