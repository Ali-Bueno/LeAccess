using System;
using BepInEx.Configuration;
using LeAccess.Accessibility.Audio;
using LeAccess.Accessibility.Controls;
using LeAccess.I18n;
using UnityEngine;

namespace LeAccess.Accessibility.ModMenu;

/// <summary>The mod's own settings menu: speech only, opened anywhere with a chord (reference/mod-menu.md).</summary>
internal static class ModMenu
{
    private static ConfigFile _config;
    private static ConfigEntryBase _leftStickOnOtherPads;
    private static MenuNavigator _navigator;
    // Cross on a binding waits for the next button or key; it gives up after this many seconds.
    private const double CaptureSeconds = 5;
    private static BindingItem _capturing;
    private static MenuCapture _captureKind;
    private static double _captureDeadline;
    private static string _language, _failure;
    private static int _heldBackBefore;
    private static readonly MenuReleaseGate ReleaseGate = new();

    internal static bool IsOpen => _navigator is not null;

    internal static void Initialize(ConfigFile config)
    {
        _config = config;
    }

    /// <summary>Runs first each frame, so other speech this frame already sees whether the menu is open.</summary>
    internal static void Update()
    {
        if (_config is null) return;
        try
        {
            _leftStickOnOtherPads ??= ModMenuPages.Find(_config, "Exploration", "LeftStickOnOtherPads");
            bool leftStick = _leftStickOnOtherPads?.BoxedValue is not bool value || value;
            // The guard inside runs every frame; while a binding is being captured the chord means nothing.
            bool chord = ModMenuInput.ChordPressed(ModBindings.Set.Current, leftStick) && _capturing is null;
            if (!IsOpen)
            {
                InputBlock.EndWhenIdle();
                if (chord) Open();
                return;
            }
            InputBlock.Hold();
            if (chord) { Close(); return; }
            if (_language != ModText.Language) Rebuild();
            if (_capturing is not null) { Capture(leftStick); return; }
            // After a capture the button or key just bound may still be down; it must not also move the cursor.
            if (ReleaseGate.Blocks(Time.unscaledTimeAsDouble, ModMenuInput.AnyCommandInputHeld)) return;
            var command = ModMenuInput.ReadCommand(Time.unscaledTimeAsDouble);
            if (command == MenuCommand.None) return;
            var reply = _navigator.Handle(command);
            if (reply.Close) { Close(); return; }
            if (reply.Capture != MenuCapture.None && _navigator.Current is BindingItem binding)
            {
                _capturing = binding;
                _captureKind = reply.Capture;
                _captureDeadline = Time.unscaledTimeAsDouble + CaptureSeconds;
            }
            Say(reply.Speech);
        }
        catch (Exception ex)
        {
            string failure = $"{ex.GetType().Name}: {ex.Message}";
            if (_failure != failure) { _failure = failure; Plugin.Log.LogWarning($"Mod menu unavailable: {ex}"); }
            if (IsOpen) Close();
        }
    }

    internal static void Cleanup()
    {
        if (IsOpen) Close();
        InputBlock.End();
        MenuChordGuard.Release();
        _config = null;
    }

    private static void Open()
    {
        _navigator = new MenuNavigator(Build());
        _language = ModText.Language;
        _heldBackBefore = ScreenReader.HeldBack;
        ModMenuInput.Reset();
        InputBlock.Begin();
        ScreenReader.MenuOwnsSpeech = true;
        Say(_navigator.Opening());
        Plugin.Log.LogInfo("[Mod menu] opened");
    }

    private static void Close()
    {
        _navigator = null;
        _capturing = null;
        ReleaseGate.Clear();
        InputBlock.Close();
        SoundPreview.Stop();
        ScreenReader.MenuOwnsSpeech = false;
        ScreenReader.Speak(ModText.Get("menu.closed"));
        Plugin.Log.LogInfo($"[Mod menu] closed; other announcements held back: {ScreenReader.HeldBack - _heldBackBefore}");
    }

    private static MenuPage Build() =>
        ModMenuPages.Build(_config, () => new MenuReply(null, Close: true), section => ModMenuSoundPages.Extras(_config, section),
            ControlsPages.Build(ModBindings.Set, ModMenuInput.PadFamilyNow));

    // A language change rebuilds the labels and keeps the cursor where it was.
    private static void Rebuild()
    {
        var path = _navigator.Path;
        _navigator = new MenuNavigator(Build());
        _navigator.Follow(path);
        _language = ModText.Language;
    }

    // Escape, a mod button press or the timeout cancel; otherwise the first button or key chord is bound.
    private static void Capture(bool leftStickOnOtherPads)
    {
        var step = CaptureStep.Wait;
        string token = null;
        if (Time.unscaledTimeAsDouble >= _captureDeadline) step = CaptureStep.Cancel;
        else if (_captureKind == MenuCapture.PadButton)
        {
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            var (padStep, input) = ModMenuInput.ReadPadCapture(leftStickOnOtherPads);
            step = escape ? CaptureStep.Cancel : padStep;
            if (step == CaptureStep.Bind) token = BindingText.FormatPad(input);
        }
        else
        {
            step = ModMenuInput.ReadKeyCapture(leftStickOnOtherPads, out var chord);
            if (step == CaptureStep.Bind) token = BindingText.FormatKey(chord);
        }
        if (step == CaptureStep.Wait) return;
        var item = _capturing;
        _capturing = null;
        ReleaseGate.Arm(Time.unscaledTimeAsDouble);
        ModMenuInput.Reset();
        Say((step == CaptureStep.Bind ? item.Bind(token) : item.Cancelled()).Speech);
    }

    private static void Say(string text)
    {
        if (!string.IsNullOrEmpty(text)) ScreenReader.SpeakMenu(text);
    }
}
