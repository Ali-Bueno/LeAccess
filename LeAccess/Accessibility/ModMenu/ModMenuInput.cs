using System;
using LeAccess.Accessibility.Announcements;
using LeAccess.Accessibility.Controls;
using LeAccess.Accessibility.Exploration;
using Rewired;
using UnityEngine;
using static LeAccess.Accessibility.Navigation.NavigationObjectLifetime;

namespace LeAccess.Accessibility.ModMenu;

/// <summary>The menu chord, the binding captures and the menu's own commands, read from the pad templates and the keyboard.</summary>
internal static class ModMenuInput
{
    private const double RepeatDelaySeconds = 0.4, RepeatIntervalSeconds = 0.12;
    private static MenuCommand _heldDirection;
    private static double _nextRepeat;

    /// <summary>The player the game reads; null before the game's input manager exists.</summary>
    internal static Player CurrentPlayer()
    {
        var manager = EpochInputManager.instance;
        var player = IsAlive(manager) ? manager.rewiredPlayer : null;
        return player is null || player.WasCollected ? null : player;
    }

    /// <summary>The ModMenu pad binding pressed while Create, L3 or the mod button is held, or its keyboard chord.</summary>
    internal static bool ChordPressed(CommandTable table, bool leftStickOnOtherPads)
    {
        bool pressed = ModBindings.KeyPressed(ModCommand.ModMenu);
        var bound = table.For(ModCommand.ModMenu).Pad.Input;
        var player = CurrentPlayer();
        var joysticks = player?.controllers?.Joysticks;
        var collection = joysticks?.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
        bool anyModifier = false;
        for (int index = 0; collection is not null && index < collection.Count; index++)
        {
            var joystick = joysticks[index];
            if (joystick is null || joystick.WasCollected) continue;
            var template = joystick.GetTemplate<IGamepadTemplate>();
            if (template is null || template.WasCollected) continue;
            var own = PadTemplateReader.Modifier(joystick, leftStickOnOtherPads);
            // L3 also opens the menu chord on pads where Create is the mod button, while nothing is bound to L3.
            var modifier = MenuChordRule.Modifier(own, PadTemplateReader.Down(template, own),
                PadTemplateReader.Down(template, PadInput.LeftStickPress), table);
            if (modifier == PadInput.None) continue;
            anyModifier = true;
            MenuChordGuard.Hold(player, joystick, template, bound);
            var frame = new PadFrame();
            PadTemplateReader.Pressed(template, ref frame, true);
            frame.Clear(own);
            frame.Clear(modifier);
            if (table.ResolvePad(frame, true).Command == ModCommand.ModMenu) pressed = true;
        }
        if (!anyModifier) MenuChordGuard.ReleaseWhenUp();
        return pressed;
    }

    /// <summary>One menu command per frame; held directions repeat.</summary>
    internal static MenuCommand ReadCommand(double now)
    {
        var button = ButtonCommand();
        if (button != MenuCommand.None) { _heldDirection = MenuCommand.None; return button; }
        var direction = HeldDirection();
        if (direction != _heldDirection)
        {
            _heldDirection = direction;
            _nextRepeat = now + RepeatDelaySeconds;
            return direction;
        }
        if (direction == MenuCommand.None || now < _nextRepeat) return MenuCommand.None;
        _nextRepeat = now + RepeatIntervalSeconds;
        return direction;
    }

    internal static void Reset() => _heldDirection = MenuCommand.None;

    /// <summary>Whether any key or pad input that ReadCommand looks at is still down.</summary>
    internal static bool AnyCommandInputHeld()
    {
        foreach (var key in CommandKeys)
            if (Input.GetKey(key)) return true;
        return AnyPad(template =>
            Held(template.actionBottomRow1) || Held(template.actionBottomRow2) || Held(template.actionTopRow1) ||
            Held(template.actionTopRow2) || Held(template.start) || PadDirection(template) != MenuCommand.None ||
            RightStickPushed(template));
    }

    private static readonly KeyCode[] CommandKeys =
    {
        KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space, KeyCode.Escape, KeyCode.Backspace, KeyCode.Delete, KeyCode.P,
        KeyCode.I, KeyCode.Home, KeyCode.End, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow
    };

    private static bool RightStickPushed(IGamepadTemplate template)
    {
        var stick = template.rightStick;
        if (stick is null || stick.WasCollected) return false;
        var value = stick.value;
        return Math.Max(Math.Abs(value.x), Math.Abs(value.y)) >= MenuDetailInput.PushThreshold;
    }

    /// <summary>The family of the first connected pad, for button names; PlayStation names with no pad.</summary>
    internal static PadFamily PadFamilyNow()
    {
        var joysticks = CurrentPlayer()?.controllers?.Joysticks;
        var collection = joysticks?.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
        for (int index = 0; collection is not null && index < collection.Count; index++)
        {
            var joystick = joysticks[index];
            if (joystick is not null && !joystick.WasCollected) return PadTemplateReader.Family(joystick);
        }
        return PadFamily.PlayStation;
    }

    /// <summary>The first capturable pad input of the frame; a mod button press cancels (see PadCapture).</summary>
    internal static (CaptureStep Step, PadInput Input) ReadPadCapture(bool leftStickOnOtherPads)
    {
        var frame = new PadFrame();
        AnyPad(template => { PadTemplateReader.Pressed(template, ref frame, true); return false; });
        return PadCapture.Decide(frame, leftStickOnOtherPads);
    }

    /// <summary>A key chord for capture: any key below the mouse buttons with the modifiers held, except Escape (cancels),
    /// the modifier keys, Insert and CapsLock. A pad mod button press cancels too.</summary>
    internal static CaptureStep ReadKeyCapture(bool leftStickOnOtherPads, out KeyChord chord)
    {
        chord = default;
        if (Input.GetKeyDown(KeyCode.Escape)) return CaptureStep.Cancel;
        if (ReadPadCapture(leftStickOnOtherPads).Step == CaptureStep.Cancel) return CaptureStep.Cancel;
        if (!Input.anyKeyDown) return CaptureStep.Wait;
        foreach (KeyCode code in Enum.GetValues(typeof(KeyCode)))
        {
            if (code >= KeyCode.Mouse0 || code == KeyCode.None || code == KeyCode.Escape || code == KeyCode.Insert ||
                code == KeyCode.CapsLock || IsModifier(code) || !Input.GetKeyDown(code)) continue;
            chord = new KeyChord(code.ToString(), ModBindings.HeldMods());
            return CaptureStep.Bind;
        }
        return CaptureStep.Wait;
    }

    private static MenuCommand ButtonCommand()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            return MenuCommand.Activate;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) return MenuCommand.Back;
        if (Input.GetKeyDown(KeyCode.Delete)) return MenuCommand.Reset;
        if (Input.GetKeyDown(KeyCode.P)) return MenuCommand.Preview;
        if (Input.GetKeyDown(KeyCode.I)) return MenuCommand.Details;
        if (Input.GetKeyDown(KeyCode.Home)) return MenuCommand.First;
        if (Input.GetKeyDown(KeyCode.End)) return MenuCommand.Last;
        var command = MenuCommand.None;
        AnyPad(template =>
        {
            command = Pressed(template.actionBottomRow1) ? MenuCommand.Activate
                : Pressed(template.actionBottomRow2) ? MenuCommand.Back
                : Pressed(template.actionTopRow2) ? MenuCommand.Reset
                : Pressed(template.actionTopRow1) ? MenuCommand.Preview
                : Pressed(template.start) ? MenuCommand.Close
                : RightStickUp(template) ? MenuCommand.Details : MenuCommand.None;
            return command != MenuCommand.None;
        });
        return command;
    }

    private static MenuCommand HeldDirection()
    {
        if (Input.GetKey(KeyCode.UpArrow)) return MenuCommand.Previous;
        if (Input.GetKey(KeyCode.DownArrow)) return MenuCommand.Next;
        if (Input.GetKey(KeyCode.LeftArrow)) return MenuCommand.Decrease;
        if (Input.GetKey(KeyCode.RightArrow)) return MenuCommand.Increase;
        var direction = MenuCommand.None;
        AnyPad(template =>
        {
            direction = PadDirection(template);
            return direction != MenuCommand.None;
        });
        return direction;
    }

    private static MenuCommand PadDirection(IGamepadTemplate template)
    {
        var pad = template.dPad;
        if (pad is not null && !pad.WasCollected)
        {
            if (Held(pad.up)) return MenuCommand.Previous;
            if (Held(pad.down)) return MenuCommand.Next;
            if (Held(pad.left)) return MenuCommand.Decrease;
            if (Held(pad.right)) return MenuCommand.Increase;
        }
        var stick = template.leftStick;
        if (stick is null || stick.WasCollected) return MenuCommand.None;
        var value = stick.value;
        float x = value.x, y = value.y;
        if (Math.Max(Math.Abs(x), Math.Abs(y)) < MenuDetailInput.PushThreshold) return MenuCommand.None;
        if (Math.Abs(y) >= Math.Abs(x)) return y > 0 ? MenuCommand.Previous : MenuCommand.Next;
        return x > 0 ? MenuCommand.Increase : MenuCommand.Decrease;
    }

    private static bool RightStickUp(IGamepadTemplate template)
    {
        var stick = template.rightStick;
        if (stick is null || stick.WasCollected) return false;
        var value = stick.value;
        var previous = stick.valuePrev;
        return MenuDetailInput.IsUpPush(value.x, value.y, previous.x, previous.y);
    }

    private static bool AnyPad(Func<IGamepadTemplate, bool> test) => MenuDetailInput.AnyGamepad(test);

    private static bool Held(IControllerTemplateButton button) => button is not null && !button.WasCollected && button.value;
    private static bool Pressed(IControllerTemplateButton button) => button is not null && !button.WasCollected && button.justPressed;

    private static bool IsModifier(KeyCode code) => code is KeyCode.LeftControl or KeyCode.RightControl or KeyCode.LeftShift or
        KeyCode.RightShift or KeyCode.LeftAlt or KeyCode.RightAlt or KeyCode.LeftWindows or KeyCode.RightWindows or
        KeyCode.LeftCommand or KeyCode.RightCommand or KeyCode.AltGr;
}
