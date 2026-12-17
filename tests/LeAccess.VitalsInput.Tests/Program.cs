using LeAccess.Accessibility.Controls;
using LeAccess.Accessibility.Exploration;
using LeAccess.Accessibility.Navigation;
using LeAccess.Accessibility.Vitals;
using Rewired;
using UnityEngine;

int checks = 0;
void Check(bool condition, string label) { checks++; if (!condition) throw new Exception(label); }
Joystick Reset()
{
    Input.Held.Clear(); Input.Down.Clear(); Input.Throw = false; Input.Reads = 0;
    LeAccess.Plugin.Log.Warnings.Clear();
    ExplorationInput.Command = ModCommand.None; GameplayInputState.Owns = false;
    var joystick = new Joystick { Template = new IGamepadTemplate { back = new IControllerTemplateButton() } };
    var list = new Il2CppSystem.Collections.Generic.IList<Joystick>(); list.Items.Add(joystick);
    EpochInputManager.instance = new EpochInputManager
    { rewiredPlayer = new Player { controllers = new Player.ControllerHelper { Joysticks = list } } };
    return joystick;
}
ExplorationInput.Command = ModCommand.Vitals;
Check(VitalsInput.ReportPressed(), "The vitals command reports vitals");
Check(!VitalsInput.GoldPressed() && !VitalsInput.MinionsPressed(), "The vitals command does not read gold or minions");
foreach (var other in new[] { ModCommand.None, ModCommand.ModMenu, ModCommand.Lock, ModCommand.EntryNext, ModCommand.CategoryPrevious,
    ModCommand.Gold, ModCommand.Status, ModCommand.Minions })
{
    ExplorationInput.Command = other;
    Check(!VitalsInput.ReportPressed(), $"{other} does not report vitals");
    Check(VitalsInput.GoldPressed() == (other == ModCommand.Gold), $"{other} reads gold only for the gold command");
    Check(VitalsInput.MinionsPressed() == (other == ModCommand.Minions), $"{other} reads minions only for the minion command");
}
ExplorationInput.Command = ModCommand.None;
var device = Reset(); device.Template.back.justPressed = true;
Check(!VitalsInput.ReportPressed() && device.Reads == 0 && Input.Reads == 0, "Raw hardware never reports and VitalsInput reads none");
device = Reset();
device.Template.rightStick = new IControllerTemplateThumbStick { value = new() { y = 1 } };
Check(LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Right stick up requests current menu details");
device.Template.rightStick.valuePrev = new() { y = 1 };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Holding stick cannot repeat details");
device.Template.rightStick.valuePrev = new() { x = 1 };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Rotating a held stick requires neutral before another detail request");
device.Template.rightStick.valuePrev = new();
device.Template.rightStick.value = new() { y = 0.1f };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Small stick drift cannot request details");
device.Template.rightStick.value = new() { x = 1, y = 0.6f };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Horizontal dominant gestures retain their normal behavior");
device.Template.rightStick.value = new() { y = -1 };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Down is not the detail gesture");
device.Template.rightStick.value = new() { y = 1 };
Application.isFocused = false;
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Inactive game ignores detail gesture");
Application.isFocused = true; LE.UI.LoadingScreen.IsVisible = true;
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Loading ignores detail gesture");
LE.UI.LoadingScreen.IsVisible = false;
device.Template.rightStick.WasCollected = true;
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Collected stick is safely ignored");
GameplayInputState.Owns = true; device.Template.rightStick.WasCollected = false; device.Template.rightStick.value = new() { y = 1 };
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.ReadRequested(), "Right stick up no longer reads details in gameplay");
bool OnlyReaderKeys(params KeyCode[] keys) => LeAccess.Accessibility.Navigation.ControllerModeKeys.OnlyScreenReaderKeys(keys);
Check(OnlyReaderKeys(KeyCode.LeftControl) && OnlyReaderKeys(KeyCode.RightControl) && OnlyReaderKeys(KeyCode.LeftShift, KeyCode.Insert) &&
    OnlyReaderKeys(KeyCode.CapsLock) && OnlyReaderKeys(KeyCode.LeftAlt, KeyCode.AltGr), "Silencing, pausing and reader-modifier keys keep controller mode");
Check(!OnlyReaderKeys(KeyCode.R) && !OnlyReaderKeys(KeyCode.LeftControl, KeyCode.R) && !OnlyReaderKeys(KeyCode.Tab) &&
    !OnlyReaderKeys(KeyCode.Keypad0), "Any other key, alone or with a modifier, still switches to the keyboard");
Check(!OnlyReaderKeys(), "No key activity leaves the game's own verdict alone");
Check(LeAccess.Accessibility.Announcements.MenuDetailInput.IsPush(-1, 0, 0, 0) && LeAccess.Accessibility.Announcements.MenuDetailInput.IsPush(0, -0.6f, 0.1f, 0.1f),
    "A stick leaving rest toward any direction is a push");
Check(!LeAccess.Accessibility.Announcements.MenuDetailInput.IsPush(1, 0, 0, 1) && !LeAccess.Accessibility.Announcements.MenuDetailInput.IsPush(0.2f, 0.1f, 0, 0),
    "A held stick or drift is not a push");
Console.WriteLine($"Vitals/menu detail input tests passed: {checks} checks.");
