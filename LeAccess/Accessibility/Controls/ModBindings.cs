using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace LeAccess.Accessibility.Controls;

// The mod's command bindings in LeAccess.cfg ([Controller bindings] and [Keyboard bindings], one entry per command) and
// the live BindingSet over them. See reference/controls-bindings.md.
internal static class ModBindings
{
    internal const string PadSection = "Controller bindings";
    internal const string KeySection = "Keyboard bindings";

    private sealed class ConfigStore : IBindingStore
    {
        internal readonly Dictionary<(ModCommand, BindingDevice), ConfigEntry<string>> Entries = new();

        public string Read(ModCommand command, BindingDevice device) =>
            Entries.TryGetValue((command, device), out var entry) ? entry.Value : null;

        public void Write(ModCommand command, BindingDevice device, string text)
        {
            if (Entries.TryGetValue((command, device), out var entry)) entry.Value = text;
        }
    }

    private static KeyCode?[] _keys = Array.Empty<KeyCode?>();
    private static int _keysVersion = -1;
    private static readonly HashSet<string> LoggedKeys = new();

    internal static BindingSet Set { get; private set; }

    internal static void Initialize(ConfigFile config)
    {
        var store = new ConfigStore();
        foreach (var command in ModCommands.Bindable)
        {
            var row = CommandTable.Default.For(command);
            string id = command.ToString();
            store.Entries[(command, BindingDevice.Pad)] = config.Bind(PadSection, id, BindingText.Default,
                $"Controller button for {id}, pressed while the mod button is held. Values: default, none, or a position: " +
                "FaceSouth, FaceEast, FaceWest, FaceNorth, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger, " +
                "Back, Start, LeftStickPress, RightStickPress, DPadUp, DPadDown, DPadLeft, DPadRight, RightStickUp, " +
                $"RightStickDown, RightStickLeft, RightStickRight. Default: {BindingText.FormatPad(row.Pad.Input)}.");
            store.Entries[(command, BindingDevice.Keyboard)] = config.Bind(KeySection, id, BindingText.Default,
                $"Keyboard shortcut for {id}. Values: default, none, or modifiers and a Unity key name joined by +, " +
                $"such as Ctrl+B, Ctrl+Shift+Keypad5 or R. The modifiers held must match exactly. Default: {BindingText.FormatKey(row.Key)}.");
        }
        Set = new BindingSet(store, CommandTable.Default, message => Plugin.Log.LogInfo(message));
        Set.Load();
        Migrate(config, store);
    }

    // Exploration/LeftStickOnOtherPads decides whether L3 can be bound; its entry is bound after this class starts, so
    // ExplorationInput hands it over and the bindings are read again under it.
    internal static void UseModifierOption(ConfigEntry<bool> leftStickOnOtherPads)
    {
        if (Set is null) return;
        Set.PadExcluded = input => PadCapture.IsExcluded(input, leftStickOnOtherPads.Value);
        Set.Load();
        // A change from the mod menu or a config editor applies at once: the exclusion moves and bindings are resolved again.
        leftStickOnOtherPads.SettingChanged += (_, _) => Set.Load();
    }

    // The options this system replaced move into the new entries once, then leave the file.
    private static void Migrate(ConfigFile config, ConfigStore store)
    {
        var reportKey = config.Bind("Vitals", "ReportKey", KeyCode.R, "Retired.");
        var reportOnPad = config.Bind("Vitals", "ReportWithControllerView", true, "Retired.");
        var openKey = config.Bind("Mod menu", "OpenKey", KeyCode.F1, "Retired.");
        var menuOnPad = config.Bind("Mod menu", "ControllerShortcut", true, "Retired.");
        bool legacy = reportKey.Value != KeyCode.R || !reportOnPad.Value || openKey.Value != KeyCode.F1 || !menuOnPad.Value;
        if (legacy)
        {
            LegacyBindings.Migrate(Set, reportKey.Value.ToString(), reportOnPad.Value, openKey.Value.ToString(), menuOnPad.Value);
            Plugin.Log.LogInfo("[Controls] carried the old Vitals and Mod menu options into the binding entries");
        }
        config.Remove(reportKey.Definition);
        config.Remove(reportOnPad.Definition);
        config.Remove(openKey.Definition);
        config.Remove(menuOnPad.Definition);
        config.Save();
    }

    internal static KeyMods HeldMods()
    {
        var held = KeyMods.None;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) held |= KeyMods.Ctrl;
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) held |= KeyMods.Shift;
        if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) held |= KeyMods.Alt;
        return held;
    }

    // The Unity key of each row of Set.Current (null when unbound or unknown), parsed again when the bindings change.
    private static KeyCode?[] Keys()
    {
        if (_keysVersion == Set.Version) return _keys;
        var bindings = Set.Current.Bindings;
        _keys = new KeyCode?[bindings.Count];
        for (int i = 0; i < bindings.Count; i++)
        {
            string name = bindings[i].Key.Key;
            if (name is null) continue;
            if (Enum.TryParse(name, true, out KeyCode code) && !int.TryParse(name, out _)) _keys[i] = code;
            else if (LoggedKeys.Add(name)) Plugin.Log.LogWarning($"[Controls] unknown key '{name}' for {bindings[i].Command}; left unbound");
        }
        _keysVersion = Set.Version;
        return _keys;
    }

    // The keyboard command whose key went down this frame with exactly the modifiers held.
    internal static ModCommand KeyboardCommand()
    {
        if (Set is null) return ModCommand.None;
        var keys = Keys();
        return Set.Current.ResolveKeyboard(i => keys[i] is { } key && Input.GetKeyDown(key), HeldMods());
    }

    // Whether this command's keyboard chord went down this frame.
    internal static bool KeyPressed(ModCommand command)
    {
        if (Set is null) return false;
        var keys = Keys();
        var bindings = Set.Current.Bindings;
        for (int i = 0; i < bindings.Count; i++)
            if (bindings[i].Command == command)
                return keys[i] is { } key && bindings[i].Key.Matches(HeldMods()) && Input.GetKeyDown(key);
        return false;
    }
}
