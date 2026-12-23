using System;
using System.Collections.Generic;
using NPC.Core;
using UnityEngine;

namespace YourBuddy;

/// <summary>
/// The scene sweeps NPC.Core's SceneScan leaves out: inactive objects included.
/// npc-core:docs/invariants.md#scene-sweeps-are-budgeted
/// </summary>
internal static class SceneSweeps
{
    private static readonly List<Action> Resetters = [];

    internal static void ResetScene()
    {
        foreach (Action reset in Resetters) reset();
    }

    /// <summary>
    /// One sweep per frame with inactive objects included. Read only.
    /// </summary>
    internal static T[] WithInactive<T>() where T : UnityEngine.Object => FrameArray<T>.Get();

    /// <summary>
    /// Includes inactive objects. Rescans after `rescan` seconds once SceneScan.MayRescan allows.
    /// </summary>
    internal static T[] Cached<T>(float rescan) where T : UnityEngine.Object => TimedArray<T>.Get(rescan);

    private static class FrameArray<T> where T : UnityEngine.Object
    {
        private static T[] _items = [];
        private static int _frame = -1;

        static FrameArray() => Resetters.Add(Reset);

        private static void Reset()
        {
            _items = [];
            _frame = -1;
        }

        internal static T[] Get()
        {
            if (_frame == Time.frameCount) return _items;

            _items = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            _frame = Time.frameCount;
            return _items;
        }
    }

    private static class TimedArray<T> where T : UnityEngine.Object
    {
        private static T[] _items = [];
        private static float _at = -1f;

        static TimedArray() => Resetters.Add(Reset);

        private static void Reset()
        {
            _items = [];
            _at = -1f;
        }

        internal static T[] Get(float rescan)
        {
            if ((_at > 0f && Time.time < _at) || !SceneScan.MayRescan(_at <= 0f)) return _items;

            _at = Time.time + rescan;
            _items = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            return _items;
        }
    }
}
