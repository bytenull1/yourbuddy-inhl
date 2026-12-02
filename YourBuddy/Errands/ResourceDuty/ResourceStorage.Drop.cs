using NPC.Core.Navigation;
using UnityEngine;

namespace YourBuddy
{
    internal static partial class ResourceStorage
    {
        internal static bool TryLocalDrop(Vector3 origin, Vector3 half, Transform item, out Vector3 point)
        {
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6f;
                Vector3 sample = origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .9f;
                if (!FindFloor(sample, out RaycastHit floor, shipOnly: false)) continue;

                point = floor.point + Vector3.up * (half.y + .03f);
                if (Clear(point, half, item, shipOnly: false) && NavProbe.WalkLos(origin, sample, .3f)) return true;
            }
            point = default;
            return false;
        }
    }
}
