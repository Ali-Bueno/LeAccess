using System.Collections.Generic;

namespace LeAccess.Accessibility.Exploration;

// With TownFullyExplored a town counts as fully explored for the scanner too: every minimap room is visited and
// every place seen, written to the same seen memory the walked-in rooms and seen places use.
// See reference/exploration-mode.md#towns-count-as-fully-explored-2026-12-13.
internal static class TownSeen
{
    // Marks every valid room as visited; returns how many were new to the memory.
    internal static int MarkRooms(IReadOnlyList<MinimapRoom> rooms, string layout, ExplorationSeenMemory memory)
    {
        if (rooms is null || memory is null) return 0;
        int added = 0;
        foreach (var room in rooms)
            if (memory.Add(RoomTracker.VisitKey(layout, room.Index))) added++;
        return added;
    }
}
