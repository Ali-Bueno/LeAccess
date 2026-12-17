using System;
using LeAccess.Accessibility.Exploration;
using Rewired;

namespace LeAccess.Accessibility.Controls;

// Reads PadInput positions through a pad's gamepad template, which reads the hardware whatever the controller maps say.
internal static class PadTemplateReader
{
    // The trigger counts as pressed when it crosses half travel, as the binding log reads it.
    private const float TriggerPull = 0.5f;

    internal static bool IsTrigger(PadInput input) => input is PadInput.LeftTrigger or PadInput.RightTrigger;

    // Adds every input that went down this frame; rightStick also reads the right stick flicks. Triggers are added as
    // guarded; the caller moves one to the unguarded set when its game element is unknown.
    internal static void Pressed(IGamepadTemplate template, ref PadFrame frame, bool rightStick)
    {
        foreach (var input in ButtonInputs)
        {
            var button = Button(template, input);
            if (button is not null && !button.WasCollected && button.justPressed) frame.Press(input);
        }
        var left = template.leftShoulder2;
        if (left is not null && !left.WasCollected && Crossed(left.value, left.valuePrev)) frame.Press(PadInput.LeftTrigger);
        var right = template.rightShoulder2;
        if (right is not null && !right.WasCollected && Crossed(right.value, right.valuePrev)) frame.Press(PadInput.RightTrigger);
        if (!rightStick) return;
        var stick = template.rightStick;
        if (stick is null || stick.WasCollected) return;
        var value = stick.value;
        var previous = stick.valuePrev;
        var flick = StickFlick.Detect(value.x, value.y, previous.x, previous.y);
        if (flick == FlickDirection.None) return;
        frame.Press(flick switch
        {
            FlickDirection.Up => PadInput.RightStickUp,
            FlickDirection.Down => PadInput.RightStickDown,
            FlickDirection.Left => PadInput.RightStickLeft,
            _ => PadInput.RightStickRight
        });
    }

    private static bool Crossed(float value, float previous) => value >= TriggerPull && previous < TriggerPull;

    private static readonly PadInput[] ButtonInputs =
    {
        PadInput.FaceSouth, PadInput.FaceEast, PadInput.FaceWest, PadInput.FaceNorth, PadInput.LeftShoulder,
        PadInput.RightShoulder, PadInput.Back, PadInput.Start, PadInput.LeftStickPress, PadInput.RightStickPress,
        PadInput.DPadUp, PadInput.DPadDown, PadInput.DPadLeft, PadInput.DPadRight
    };

    // The template's button for a button-type input; null for triggers, stick directions and a missing part.
    internal static IControllerTemplateButton Button(IGamepadTemplate template, PadInput input)
    {
        switch (input)
        {
            case PadInput.LeftStickPress: { var stick = template.leftStick; return stick is null || stick.WasCollected ? null : stick.press; }
            case PadInput.RightStickPress: { var stick = template.rightStick; return stick is null || stick.WasCollected ? null : stick.press; }
            case PadInput.DPadUp or PadInput.DPadDown or PadInput.DPadLeft or PadInput.DPadRight:
            {
                var pad = template.dPad;
                if (pad is null || pad.WasCollected) return null;
                return input switch
                {
                    PadInput.DPadUp => pad.up,
                    PadInput.DPadDown => pad.down,
                    PadInput.DPadLeft => pad.left,
                    _ => pad.right
                };
            }
            default:
                return input switch
                {
                    PadInput.FaceSouth => template.actionBottomRow1,
                    PadInput.FaceEast => template.actionBottomRow2,
                    PadInput.FaceWest => template.actionTopRow1,
                    PadInput.FaceNorth => template.actionTopRow2,
                    PadInput.LeftShoulder => template.leftShoulder1,
                    PadInput.RightShoulder => template.rightShoulder1,
                    PadInput.Back => template.back,
                    PadInput.Start => template.start,
                    _ => null
                };
        }
    }

    internal static bool Down(IGamepadTemplate template, PadInput input)
    {
        var button = Button(template, input);
        return button is not null && !button.WasCollected && button.value;
    }

    // The pad's own mod button: Back (Create on PlayStation pads) or L3 on other pads (reference/exploration-mode.md).
    internal static PadInput Modifier(Joystick joystick, bool leftStickOnOtherPads) =>
        ModifierChoice.For(LeftStickModifier.IsPlayStation(joystick), leftStickOnOtherPads) == ModifierButton.LeftStick
            ? PadInput.LeftStickPress : PadInput.Back;

    internal static PadFamily Family(Joystick joystick) =>
        LeftStickModifier.IsPlayStation(joystick) ? PadFamily.PlayStation : PadFamily.Xbox;

    // The pad's own element id behind a button-type input, or -1 when the template does not say.
    internal static int ButtonElement(IGamepadTemplate template, PadInput input)
    {
        var button = Button(template, input);
        if (button is null || button.WasCollected) return -1;
        var target = button.source?.TryCast<IControllerTemplateButtonSource>()?.target;
        return target is not null && target.hasTarget ? target.elementIdentifierId : -1;
    }

    // The pad's own axis element behind a trigger, or -1 with the reason when the template does not say.
    internal static int TriggerElement(IGamepadTemplate template, PadInput input, out string reason)
    {
        reason = null;
        string name = input == PadInput.LeftTrigger ? "left" : "right";
        var trigger = input == PadInput.LeftTrigger ? template?.leftShoulder2 : template?.rightShoulder2;
        var source = trigger?.source;
        var target = source?.fullTarget;
        if (target is null || !target.hasTarget) target = source?.positiveTarget;
        if (target is not null && target.hasTarget) return target.elementIdentifierId;
        reason = template is null ? "no gamepad template" : trigger is null ? $"template has no {name} trigger"
            : source is null ? $"{name} trigger has no source" : $"{name} trigger source has no target";
        return -1;
    }
}
