using System;
using BepInEx.Configuration;
using Rewired;
using UnityEngine;
using static LeAccess.Accessibility.Navigation.NavigationObjectLifetime;

namespace LeAccess.Accessibility.Exploration;

// One exploration command per frame from Create (L3 on non-PlayStation pads) + right stick, the keyboard and that modifier.
// While the modifier is held in gameplay the game bindings of every button are switched off, so
// Square and Cross do not also cast or interact; each is restored once its button is up.
internal static class ExplorationInput
{
    private readonly struct Suppressed
    {
        internal readonly ActionElementMap Element;
        internal readonly Joystick Joystick;
        internal readonly int ButtonId;
        internal readonly bool IsAxis;
        internal Suppressed(ActionElementMap element, Joystick joystick, int buttonId, bool isAxis)
        { Element = element; Joystick = joystick; ButtonId = buttonId; IsAxis = isAxis; }
    }

    private struct Reading
    {
        internal bool Modifier, LeftStickPad, PlayStationPad;
        internal PadFrame Frame;
        internal string Signature;
    }

    // A trigger still pulled this far keeps its binding off after the mod button is up.
    private const float TriggerHeld = 0.2f;
    // The trigger counts as pressed when it crosses half travel, as the binding log reads it.
    private const float TriggerPull = 0.5f;

    private static ConfigEntry<bool> _scanner;
    private static ConfigEntry<bool> _modifierMenu;
    private static ConfigEntry<bool> _leftStickOnOtherPads;
    private static readonly BindingSuppression<Suppressed> Ledger = new();
    private static bool _previousModifier, _active, _minionLogged;
    private static string _suppressionSignature;
    // Each binding's key parsed once at Initialize, aligned with CommandTable.Default.Bindings (null = unbound).
    private static KeyCode?[] _keys = Array.Empty<KeyCode?>();
    // Each pad's own element behind the template's R2 (-1 when unknown), by joystick id; logged when it changes.
    private static readonly System.Collections.Generic.Dictionary<int, int> TriggerElements = new();
    private static string _controllerFailure, _suppressionFailure, _keyboardFailure;

    internal static ExplorationCommand Command { get; private set; }
    internal static bool MenuHeld { get; private set; }
    internal static bool MenuOpenedThisFrame { get; private set; }
    internal static bool LeftStickIsModifier { get; private set; }

    internal static void Initialize(ConfigFile config)
    {
        _scanner = config.Bind("Exploration", "ControllerScanner", true,
            "Drive the exploration scanner with the controller right stick while Create is held during gameplay: up/down change category, left/right change entry. Without Create the right stick stays with the game (minion commands).");
        _modifierMenu = config.Bind("Exploration", "ModifierMenu", true,
            "Hold the controller Create/Share button (L3 on other pads, see LeftStickOnOtherPads) for the exploration menu (right stick = scanner, Square = life, mana, level and experience, potions and effects, Triangle = gold, passive points, skills and zone, Cross = lock the beacon, Circle = repeat the selected scanner entry, R2 = guide to the selected scanner entry by route trace (again cancels), Circle also repeats the current stretch while tracing, R1 = next minion's life). The game button bindings are paused while it is held.");
        _leftStickOnOtherPads = config.Bind("Exploration", "LeftStickOnOtherPads", true,
            "On pads other than DualSense/DualShock 4, whose Back/View button opens the game's controller menu, L3 is the mod button instead of Create. The game's L3 overlay map is switched off on those pads during gameplay only; menus keep L3 (item comparison, forge).");
        _previousModifier = _active = false;
        _controllerFailure = _suppressionFailure = _keyboardFailure = null;
        TriggerElements.Clear();
        ParseKeys();
    }

    private static void ParseKeys()
    {
        var bindings = CommandTable.Default.Bindings;
        _keys = new KeyCode?[bindings.Count];
        for (int i = 0; i < bindings.Count; i++)
        {
            string name = bindings[i].Key.Key;
            if (name is null) continue;
            if (Enum.TryParse(name, out KeyCode code)) _keys[i] = code;
            else Plugin.Log.LogWarning($"[Exploration input] unknown key '{name}' for {bindings[i].Command}; left unbound");
        }
    }

    internal static void Update(bool gameplay)
    {
        Command = ExplorationCommand.None;
        MenuHeld = false;
        MenuOpenedThisFrame = false;
        if (_scanner is null) return;
        try
        {
            var reading = ReadControllers(_scanner.Value, _modifierMenu.Value, _leftStickOnOtherPads.Value);
            bool wentDown = reading.Modifier && !_previousModifier;
            _previousModifier = reading.Modifier;
            LeftStickIsModifier = reading.LeftStickPad && !reading.PlayStationPad;
            if (!gameplay)
            {
                RestoreAll("left gameplay");
                LeftStickModifier.Release();
                _active = false;
                return;
            }
            if (reading.LeftStickPad) LeftStickModifier.Hold(CurrentPlayer(), reading.Signature);
            else LeftStickModifier.Release();
            if (!reading.Modifier) { _active = false; _minionLogged = false; }
            else if (wentDown)
            {
                _active = true;
                MenuOpenedThisFrame = true;
                Suppress(reading.Signature);
            }
            if (_active && reading.Signature != _suppressionSignature)
            {
                // The joystick set changed under us: give everything back; the next press starts afresh.
                RestoreAll("controllers changed");
                _active = false;
            }
            if (!_active && Ledger.Count > 0) ReleaseWhenButtonsUp();
            MenuHeld = _active;
            if (_active) BlockMinionCommand();

            var command = KeyboardCommand();
            if (command == ExplorationCommand.None) command = CommandTable.Default.ResolvePad(reading.Frame, _active);
            Command = command;
        }
        catch (Exception ex)
        {
            Command = ExplorationCommand.None;
            MenuHeld = false;
            MenuOpenedThisFrame = false;
            _active = false;
            ReportFailure("Exploration input", ex, ref _controllerFailure);
            RestoreAll("input error");
            LeftStickModifier.Release();
        }
    }

    internal static void Cleanup()
    {
        Command = ExplorationCommand.None;
        MenuHeld = false;
        MenuOpenedThisFrame = false;
        _active = false;
        RestoreAll("cleanup");
        LeftStickModifier.Release();
        TriggerElements.Clear();
    }

    private static Reading ReadControllers(bool stick, bool modifier, bool leftStickOnOtherPads)
    {
        var reading = new Reading { Signature = "" };
        bool flicked = false;
        if (!stick && !modifier) return reading;
        var player = CurrentPlayer();
        var joysticks = player?.controllers?.Joysticks;
        if (joysticks is null || joysticks.WasCollected) return reading;
        var collection = joysticks.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
        if (collection is null || collection.WasCollected) return reading;
        for (int index = 0; index < collection.Count; index++)
        {
            var joystick = joysticks[index];
            if (joystick is null || joystick.WasCollected) continue;
            reading.Signature += $"{joystick.id};";
            var template = joystick.GetTemplate<IGamepadTemplate>();
            if (template is null || template.WasCollected) continue;
            if (modifier)
            {
                bool playStation = LeftStickModifier.IsPlayStation(joystick);
                reading.PlayStationPad |= playStation;
                var button = template.back;
                if (ModifierChoice.For(playStation, leftStickOnOtherPads) == ModifierButton.LeftStick)
                {
                    reading.LeftStickPad = true;
                    var leftStick = template.leftStick;
                    button = leftStick is null || leftStick.WasCollected ? null : leftStick.press;
                }
                if (button is not null && !button.WasCollected && button.value) reading.Modifier = true;
                var frame = reading.Frame;
                foreach (var input in ButtonInputs)
                    if (JustPressed(template, input)) frame.Press(input);
                var trigger = template.rightShoulder2;
                if (trigger is not null && !trigger.WasCollected && trigger.value >= TriggerPull && trigger.valuePrev < TriggerPull)
                {
                    if (TriggerElement(joystick, refresh: false) >= 0) frame.Press(PadInput.RightTrigger);
                    else frame.PressUnguarded(PadInput.RightTrigger);
                }
                reading.Frame = frame;
            }
            if (stick && !flicked)
            {
                var rightStick = template.rightStick;
                if (rightStick is null || rightStick.WasCollected) continue;
                var value = rightStick.value;
                var previous = rightStick.valuePrev;
                var flick = StickFlick.Detect(value.x, value.y, previous.x, previous.y);
                if (flick != FlickDirection.None)
                {
                    flicked = true;
                    reading.Frame.Press(flick switch
                    {
                        FlickDirection.Up => PadInput.RightStickUp,
                        FlickDirection.Down => PadInput.RightStickDown,
                        FlickDirection.Left => PadInput.RightStickLeft,
                        _ => PadInput.RightStickRight
                    });
                }
            }
        }
        return reading;
    }

    private static readonly PadInput[] ButtonInputs =
    {
        PadInput.FaceWest, PadInput.FaceSouth, PadInput.FaceNorth, PadInput.FaceEast, PadInput.RightShoulder
    };

    private static bool JustPressed(IGamepadTemplate template, PadInput input)
    {
        var button = input switch
        {
            PadInput.FaceWest => template.actionTopRow1,
            PadInput.FaceSouth => template.actionBottomRow1,
            PadInput.FaceNorth => template.actionTopRow2,
            PadInput.FaceEast => template.actionBottomRow2,
            PadInput.RightShoulder => template.rightShoulder1,
            _ => null
        };
        return button is not null && !button.WasCollected && button.justPressed;
    }

    private static Player CurrentPlayer()
    {
        var manager = EpochInputManager.instance;
        var player = IsAlive(manager) ? manager.rewiredPlayer : null;
        return player is null || player.WasCollected ? null : player;
    }

    private static void Suppress(string signature)
    {
        try
        {
            var player = CurrentPlayer();
            var joysticks = player?.controllers?.Joysticks;
            var collection = joysticks?.TryCast<Il2CppSystem.Collections.Generic.ICollection<Joystick>>();
            if (collection is null) return;
            _suppressionSignature = signature;
            int before = Ledger.Count;
            for (int index = 0; index < collection.Count; index++)
            {
                var joystick = joysticks[index];
                if (joystick is null || joystick.WasCollected) continue;
                int trigger = TriggerElement(joystick, refresh: true);
                var maps = player.controllers.maps.GetMaps(ControllerType.Joystick, joystick.id);
                int mapCount = maps.TryCast<Il2CppSystem.Collections.Generic.ICollection<ControllerMap>>()?.Count ?? 0;
                for (int m = 0; m < mapCount; m++)
                {
                    var map = maps[m];
                    if (map is null || map.WasCollected) continue;
                    var elements = map.AllMaps;
                    int elementCount = elements.TryCast<Il2CppSystem.Collections.Generic.ICollection<ActionElementMap>>()?.Count ?? 0;
                    for (int e = 0; e < elementCount; e++)
                    {
                        var element = elements[e];
                        if (element is null || element.WasCollected || !element.enabled) continue;
                        // The right trigger is an axis in the pad's own map; its ability must not fire under the chord.
                        bool axis = element.elementType == ControllerElementType.Axis && element.elementIdentifierId == trigger;
                        if (element.elementType != ControllerElementType.Button && !axis) continue;
                        element.enabled = false;
                        Ledger.Record(new Suppressed(element, joystick, element.elementIdentifierId, axis));
                    }
                }
            }
            Plugin.Log.LogInfo($"[Exploration input] game button bindings paused: {Ledger.Count - before}");
        }
        catch (Exception ex)
        {
            ReportFailure("Exploration suppression", ex, ref _suppressionFailure);
            RestoreAll("suppression error");
            _active = false;
        }
    }

    // The pad's R2 element: looked up afresh when the mod button goes down (refresh), else the last lookup for the pad.
    // Logged per pad when it changes; a pad with none gets a warning, as R2 cannot be held back there.
    private static int TriggerElement(Joystick joystick, bool refresh)
    {
        int id = joystick.id;
        if (!refresh && TriggerElements.TryGetValue(id, out int known)) return known;
        int element = RightTriggerElement(joystick, out string reason);
        if (TriggerElements.TryGetValue(id, out int previous) && previous == element) return element;
        TriggerElements[id] = element;
        if (element >= 0)
            Plugin.Log.LogInfo($"[Exploration input] right trigger element pad={id} element={element}");
        else
            Plugin.Log.LogWarning($"[Exploration input] R2 trace lock unavailable on pad={id}: {reason}; its ability cannot be held back, so R2 does nothing under the mod button there");
        return element;
    }

    // The pad's own element behind the template's R2, or -1 with the reason when the template does not say.
    private static int RightTriggerElement(Joystick joystick, out string reason)
    {
        reason = null;
        try
        {
            var template = joystick.GetTemplate<IGamepadTemplate>();
            var trigger = template?.rightShoulder2;
            var source = trigger?.source;
            var target = source?.fullTarget;
            if (target is null || !target.hasTarget) target = source?.positiveTarget;
            if (target is not null && target.hasTarget) return target.elementIdentifierId;
            reason = template is null ? "no gamepad template" : trigger is null ? "template has no right trigger"
                : source is null ? "right trigger has no source" : "right trigger source has no target";
            return -1;
        }
        catch (Exception ex)
        {
            ReportFailure("Exploration trigger lookup", ex, ref _suppressionFailure);
            reason = $"lookup failed: {ex.GetType().Name}";
            return -1;
        }
    }

    // The game fires a minion command when the right stick leaves rest; keeping its flag down gives the stick to the scanner.
    private static void BlockMinionCommand()
    {
        var manager = EpochInputManager.instance;
        if (!IsAlive(manager)) return;
        if (manager.canControllerMinionCommand && !_minionLogged)
            Plugin.Log.LogInfo("[Exploration input] game minion command held back while Create is down");
        _minionLogged = manager.canControllerMinionCommand || _minionLogged;
        manager.canControllerMinionCommand = false;
    }

    private static void ReleaseWhenButtonsUp()
    {
        Ledger.ReleaseWhenUp(item => !item.Joystick.WasCollected && (item.IsAxis
                ? Math.Abs(item.Joystick.GetAxisById(item.ButtonId)) > TriggerHeld
                : item.Joystick.GetButtonById(item.ButtonId)),
            item => item.Element.enabled = true);
        if (Ledger.Count == 0) Plugin.Log.LogInfo("[Exploration input] game button bindings restored");
    }

    private static void RestoreAll(string reason)
    {
        if (Ledger.Count == 0) return;
        int count = Ledger.RestoreAll(item => item.Element.enabled = true);
        Plugin.Log.LogInfo($"[Exploration input] game button bindings restored ({reason}): {count}");
    }

    private static ExplorationCommand KeyboardCommand()
    {
        try
        {
            var held = KeyMods.None;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) held |= KeyMods.Ctrl;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) held |= KeyMods.Shift;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) held |= KeyMods.Alt;
            return CommandTable.Default.ResolveKeyboard(i => _keys[i] is { } key && Input.GetKeyDown(key), held);
        }
        catch (Exception ex) { ReportFailure("Exploration keyboard", ex, ref _keyboardFailure); }
        return ExplorationCommand.None;
    }

    private static void ReportFailure(string source, Exception exception, ref string previous)
    {
        string failure = $"{exception.GetType().Name}: {exception.Message}";
        if (previous == failure) return;
        previous = failure;
        Plugin.Log.LogWarning($"{source} unavailable: {failure}");
    }
}
