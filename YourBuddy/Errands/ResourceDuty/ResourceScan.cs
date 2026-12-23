using System.Collections.Generic;
using NPC.Core;

namespace YourBuddy;

// Shops and cells in switched-off rooms too; Items.Loadable decides, LoadRoomOf switches them on.
// docs/resources.md#scans-and-storage
internal static class ResourceScan
{
    private const float Rescan = 5f;
    private static readonly List<ResourceContainer> Merged = [];

    internal static void ResetScene() => Merged.Clear();

    internal static Shop[] Shops() => SceneSweeps.Cached<Shop>(Rescan);

    // Active cells from this frame's sweep, so a cell just bought counts; switched-off ones from the cache.
    internal static List<ResourceContainer> Cells()
    {
        Merged.Clear();
        Merged.AddRange(SceneScan.ThisFrame<ResourceContainer>());
        foreach (ResourceContainer cell in SceneSweeps.Cached<ResourceContainer>(Rescan))
        {
            if (cell != null && !cell.gameObject.activeInHierarchy) Merged.Add(cell);
        }
        return Merged;
    }
}
