using LeAccess.Accessibility.Controls;
using LeAccess.Accessibility.Exploration;

namespace LeAccess.Accessibility.Vitals;

internal static class VitalsInput
{
    // ExplorationInput already resolved this frame's command from the bound pad input or key.
    internal static bool ReportPressed() => ExplorationInput.Command == ModCommand.Vitals;

    internal static bool GoldPressed() => ExplorationInput.Command == ModCommand.Gold;

    internal static bool MinionsPressed() => ExplorationInput.Command == ModCommand.Minions;
}
