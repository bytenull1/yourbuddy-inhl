using NPC.Core;
using UnityEngine;

namespace YourBuddy;

/// <summary>
/// The scene sweeps NPC.Core's SceneScan leaves out: inactive objects included.
/// npc-core:docs/invariants.md#scene-sweeps-are-budgeted
/// </summary>
internal static class SceneSweeps
{
    internal static void ResetScene()
    {
        FrameArray<EquipmentHolder>.Reset();
        FrameArray<Grabbable>.Reset();
        FrameArray<ItemDetector>.Reset();
        FrameArray<Suit>.Reset();
        FrameArray<TrashCan>.Reset();
    }

    /// <summary>
    /// One sweep per frame with inactive objects included. Read only.
    /// </summary>
    internal static T[] WithInactive<T>() where T : Object => FrameArray<T>.Get();

    /// <summary>
    /// Includes inactive objects. Rescans after `rescan` seconds once SceneScan.MayRescan allows.
    /// </summary>
    internal static T[] Cached<T>(ref T[] items, ref float at, float rescan) where T : Object
    {
        if ((at > 0f && Time.time < at) || !SceneScan.MayRescan(at <= 0f)) return items;

        at = Time.time + rescan;
        items = Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        return items;
    }

    private static class FrameArray<T> where T : Object
    {
        private static T[] _items = [];
        private static int _frame = -1;

        internal static void Reset()
        {
            _items = [];
            _frame = -1;
        }

        internal static T[] Get()
        {
            if (_frame == Time.frameCount) return _items;

            _items = Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            _frame = Time.frameCount;
            return _items;
        }
    }
}
