using System.Text;

namespace LeAccess.Accessibility.Controls;

// The commands the Controls pages list, and the ids their text keys use.
internal static class ModCommands
{
    // Page order.
    internal static readonly ModCommand[] Bindable =
    {
        ModCommand.ModMenu, ModCommand.CategoryPrevious, ModCommand.CategoryNext, ModCommand.EntryPrevious,
        ModCommand.EntryNext, ModCommand.RepeatEntry, ModCommand.Lock, ModCommand.TraceLock, ModCommand.Vitals,
        ModCommand.Gold, ModCommand.Status, ModCommand.Minions
    };

    // The snake_case name: ModMenu is mod_menu.
    internal static string Id(ModCommand command)
    {
        var id = new StringBuilder();
        foreach (char character in command.ToString())
        {
            if (char.IsUpper(character) && id.Length > 0) id.Append('_');
            id.Append(char.ToLowerInvariant(character));
        }
        return id.ToString();
    }
}
