using System;
using System.Collections.Generic;
using LeAccess.Accessibility.Controls;
using LeAccess.I18n;

namespace LeAccess.Accessibility.ModMenu;

/// <summary>One command's binding on one device: Cross waits for the next button or key, Square clears it, Triangle
/// restores the default (reference/controls-bindings.md).</summary>
internal sealed class BindingItem : MenuItem
{
    private readonly BindingSet _set;
    private readonly ModCommand _command;
    private readonly BindingDevice _device;
    private readonly Func<PadFamily> _family;

    internal BindingItem(BindingSet set, ModCommand command, BindingDevice device, Func<PadFamily> family)
    { _set = set; _command = command; _device = device; _family = family; }

    internal ModCommand Command => _command;
    internal BindingDevice Device => _device;

    internal override string Label => Name(_command);

    internal override string Value => Chord(_set.Current.For(_command));

    internal override string Details => string.Join(" ",
        ModText.Get($"controls.command.{ModCommands.Id(_command)}.details"),
        ModText.Format("menu.default", Chord(CommandTable.Default.For(_command))),
        ModText.Get(_device == BindingDevice.Pad ? "controls.pad_hint" : "controls.key_hint"));

    internal override MenuReply Activate() => _device == BindingDevice.Pad
        ? new MenuReply(ModText.Get("controls.press_button"), Capture: MenuCapture.PadButton)
        : new MenuReply(ModText.Get("controls.press_key"), Capture: MenuCapture.KeyChord);

    /// <summary>Binds a captured chord (a BindingText token).</summary>
    internal MenuReply Bind(string token) => Say(_set.Assign(_command, _device, token));

    internal MenuReply Cancelled() => new(ModText.Format("menu.capture_cancelled", Value));

    internal override MenuReply Alternate() => Say(_set.Assign(_command, _device, BindingText.None));

    internal override MenuReply Restore() => Say(_set.Assign(_command, _device, BindingText.Default));

    private MenuReply Say(BindingResult result) => new(result.Outcome switch
    {
        BindingOutcome.Refused => ModText.Get("controls.refused_last"),
        BindingOutcome.Changed when result.Displaced != ModCommand.None =>
            ModText.Format("controls.moved", Value, Name(result.Displaced)),
        _ => Value
    });

    private static string Name(ModCommand command) => ModText.Get($"controls.command.{ModCommands.Id(command)}");

    private string Chord(CommandBinding binding) => _device == BindingDevice.Pad
        ? ChordNames.Pad(binding.Pad.Input, _family())
        : ChordNames.Key(binding.Key);
}

/// <summary>The Controls group: a controller page and a keyboard page listing every bindable command.</summary>
internal static class ControlsPages
{
    internal static PageItem Build(BindingSet set, Func<PadFamily> family)
    {
        var pages = new List<MenuItem>
        {
            Page("controls.page.pad", set, BindingDevice.Pad, family),
            Page("controls.page.keyboard", set, BindingDevice.Keyboard, family)
        };
        return new PageItem(new MenuPage(ModText.Get("menu.group.controls"), pages));
    }

    private static PageItem Page(string title, BindingSet set, BindingDevice device, Func<PadFamily> family)
    {
        var items = new List<MenuItem>();
        foreach (var command in ModCommands.Bindable) items.Add(new BindingItem(set, command, device, family));
        return new PageItem(new MenuPage(ModText.Get(title), items));
    }
}
