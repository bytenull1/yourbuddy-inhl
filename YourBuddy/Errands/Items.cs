using System;
using System.Collections.Generic;
using NPC.Core;
using NPC.Core.Agents;
using UnityEngine;
using Random = UnityEngine.Random;

namespace YourBuddy;

/// <summary>
/// What every item errand shares. How close an item is reached from, which items count as trash,
/// what is put away in a container, and opening and closing one. docs/items.md, docs/snacks.md
/// </summary>
internal static class Items
{
    /// <summary>
    /// Up close, unlike a terminal. The flat distance from the buddy to a door's face or an item's top.
    /// </summary>
    public const float ItemReachDist = 0.9f;
    public static readonly float[] ItemStandOffs = [0.55f, 0.7f, 0.85f];
    public const float ItemReachBelow = 0.3f;
    /// <summary>
    /// Loose food further than this from where it was chosen has been moved; the walk ends.
    /// </summary>
    public const float ItemMovedDist = 0.5f;
    /// <summary>
    /// The door opens over about 2 s (Door.openSpeed 0.5); the buddy looks in meanwhile.
    /// </summary>
    public const float DoorOpenSeconds = 1.5f;
    /// <summary>
    /// A container this far beyond a search radius still has its contents kept out of the loose items.
    /// </summary>
    public const float ContainerMargin = 2f;
    /// <summary>
    /// Each interval is the configured one, this much either way at random.
    /// </summary>
    public const float IntervalJitter = 0.25f;
    public const float ItemReachSeconds = 0.5f;
    public const float ItemLiftSeconds = 0.5f;
    public const float ItemAimSeconds = 0.4f;
    /// <summary>
    /// How many of the nearest candidates a task picks between at random, instead of always the
    /// first. docs/items.md
    /// </summary>
    private const int PickNearest = 3;
    /// <summary>
    /// How many parents up from a Door its container's root may be (a closet door: GameObject, then Closet).
    /// </summary>
    private const int ContainerSearchDepth = 2;

    /// <summary>
    /// Borrowed by one collector at a time, and left empty.
    /// </summary>
    private static readonly HashSet<Transform> CheckedContainers = [];
    public static readonly HashSet<Grabbable> PutAwayItems = [];
    private static readonly List<ContainerSpot> NearbyContainers = [];
    private static readonly List<Door> ContainerDoors = [];

    public static float FlatDistanceSq(Vector3 a, Vector3 b)
    {
        Vector3 flat = a - b;
        flat.y = 0f;
        return flat.sqrMagnitude;
    }

    /// <summary>
    /// Sorts `items` nearest-first around `origin` without allocating a closure or delegate when
    /// `position` is a static lambda. Main-thread only.
    /// </summary>
    public static void SortByDistance<T>(
        List<T> items,
        Vector3 origin,
        Func<T, Vector3> position,
        bool flat = true,
        bool shuffleNearest = false)
    {
        if (items.Count > 1)
        {
            DistanceComparer<T>.Sort(items, origin, position, flat);
            if (shuffleNearest) ShuffleNearest(items);
        }
    }

    private sealed class DistanceComparer<T> : IComparer<T>
    {
        private static readonly DistanceComparer<T> Instance = new();
        private Vector3 origin;
        private Func<T, Vector3>? position;
        private bool flat;

        internal static void Sort(List<T> items, Vector3 origin, Func<T, Vector3> position, bool flat)
        {
            Instance.origin = origin;
            Instance.position = position;
            Instance.flat = flat;
            try
            {
                items.Sort(Instance);
            }
            finally
            {
                Instance.position = null;
            }
        }

        public int Compare(T x, T y)
        {
            if (position == null) return 0;

            Vector3 ax = position(x);
            Vector3 ay = position(y);
            float da = flat ? FlatDistanceSq(ax, origin) : (ax - origin).sqrMagnitude;
            float db = flat ? FlatDistanceSq(ay, origin) : (ay - origin).sqrMagnitude;
            return da.CompareTo(db);
        }
    }

    /// <summary>
    /// Draws an index in `[0, count)` proportional to `weight(items[i])`, or 0 when total weight is non-positive.
    /// </summary>
    public static int WeightedPickIndex<T>(IReadOnlyList<T> items, int count, Func<T, float> weight)
    {
        float total = 0f;
        for (int i = 0; i < count; i++) total += weight(items[i]);

        if (total <= 0f) return 0;

        float roll = Random.value * total;
        for (int i = 0; i < count; i++)
        {
            roll -= weight(items[i]);
            if (roll <= 0f) return i;
        }
        return count - 1;
    }

    /// <summary>
    /// World-space AABB enclosing an oriented DetectionBox on `frame`.
    /// </summary>
    public static Bounds DetectionBoxBounds(Transform frame, DetectionBox box)
    {
        Vector3 center = frame.position + frame.TransformDirection(box.centerOffset);
        Vector3 right = frame.right * box.size.x;
        Vector3 up = frame.up * box.size.y;
        Vector3 forward = frame.forward * box.size.z;
        return new Bounds(center, new Vector3(
            Mathf.Abs(right.x) + Mathf.Abs(up.x) + Mathf.Abs(forward.x),
            Mathf.Abs(right.y) + Mathf.Abs(up.y) + Mathf.Abs(forward.y),
            Mathf.Abs(right.z) + Mathf.Abs(up.z) + Mathf.Abs(forward.z)));
    }

    /// <summary>
    /// Why an item at `now` is no longer the one planned for at `planned`, or null.
    /// </summary>
    public static string? MovedBlocker(Vector3 now, Vector3 planned) =>
        FlatDistanceSq(now, planned) > ItemMovedDist * ItemMovedDist ? "it has been moved" : null;

    public static bool ColliderBounds(GameObject root, out Bounds bounds) => NpcHands.ColliderBounds(root, out bounds);

    /// <summary>
    /// Within `radius` of `here`, flat, and at a height reached from `floorY`: an item's top at most
    /// ItemReachBelow under the floor, at most ReachTask.ReachHeight over it. Whose vessel is the caller's question.
    /// </summary>
    public static bool InReachBand(Vector3 point, Vector3 here, float floorY, float radius) =>
        FlatDistanceSq(point, here) <= radius * radius &&
        point.y >= floorY - ItemReachBelow && point.y <= floorY + ReachTask.ReachHeight;

    /// <summary>
    /// The top of the item's colliders, the part visible on a floor or a shelf.
    /// </summary>
    public static Vector3 ItemTop(Component item)
    {
        if (!ColliderBounds(item.gameObject, out Bounds bounds)) return item.transform.position;

        return new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
    }

    /// <summary>
    /// "Trash (2)" is "Trash".
    /// </summary>
    public static string ItemLabelOf(Grabbable item) => BaseName(item.gameObject.name);

    /// <summary>
    /// A scene copy's name without its " (n)" suffix.
    /// </summary>
    public static string BaseName(string name)
    {
        int copy = name.IndexOf(" (", StringComparison.Ordinal);
        return copy > 0 ? name[..copy] : name;
    }

    /// <summary>
    /// Why an item may not be picked up now, or null. `held` is what the buddy already has in its hands.
    /// </summary>
    public static string? TakeBlocker(Grabbable? item, Grabbable? held)
    {
        if (item == null || !item.gameObject.activeSelf) return "it is gone";

        if (!item.gameObject.activeInHierarchy) return "its room is not loaded";

        if (item.IsGrabbed) return "someone took it";

        return item.restrictGrab && item != held ? "it is held down" : null;
    }

    /// <summary>
    /// Switched off with its room's content, not gone. A sale or a trash can clears the item's own flag
    /// (Grabbable.Destroy); an unloaded room leaves it alone. docs/items.md#4-selling-trash-boxes
    /// </summary>
    public static bool InUnloadedRoom(Grabbable? item) =>
        item != null && item.gameObject.activeSelf && !item.gameObject.activeInHierarchy;

    /// <summary>
    /// Active, or off only with its room's content, which LoadRoomOf switches back on. Not on a station
    /// you are not docked at, since its interior lies in the docked one's place and its rooms cannot load.
    /// </summary>
    public static bool Loadable(Component thing)
    {
        if (thing.gameObject.activeInHierarchy) return true;

        Room? room = thing.GetComponentInParent<Room>(true);
        if (room == null || !room.gameObject.activeInHierarchy || room.ContentEnabled) return false;

        for (Transform? t = thing.transform; t != null && t != room.ContentParent; t = t.parent)
        {
            if (!t.gameObject.activeSelf) return false;
        }
        return thing.transform.IsChildOf(room.ContentParent);
    }

    /// <summary>
    /// Reads the game flags and consumable state of `item` into a pure value snapshot for ItemPolicy.
    /// </summary>
    private static ItemFacts ReadFacts(Grabbable item, bool includePackaging = true)
    {
        string signature = item.Signature ?? string.Empty;
        var facts = new ItemFacts
        {
            Signature = signature,
            // Only the rock rule needs the Unity name.
            Name = signature == ItemPolicy.RockSignature ? item.gameObject.name : string.Empty,
            CanTrash = item.CanTrash,
            CanSell = item.CanSell,
        };
        if (!includePackaging || ItemPolicy.ClassifySignature(signature, facts.Name).HasValue) return facts;

        // Match ItemPolicy's precedence. Only the first matching component determines the result.
        GameObject root = item.gameObject;
        if (root.TryGetComponent(out Food food))
            return facts with { HasFood = true, FoodUsages = food.Data != null ? food.Data.usages : 0 };
        if (root.TryGetComponent(out SeedPack pack))
            return facts with { HasSeedPack = true, Seeds = pack.Data != null ? pack.Seeds : 0 };
        if (root.TryGetComponent(out LootBox box))
            return facts with { HasLootBox = true, LootBoxBroken = box.Broken };
        if (root.TryGetComponent(out ResourceContainer resource))
            return facts with { HasResourceContainer = true, ResourceValue = resource.Data != null ? resource.Value : 0 };
        if (root.TryGetComponent(out Consumable consumable))
            return facts with { HasConsumable = true, ConsumableCharges = consumable.Data != null ? consumable.Data.value : 0 };
        if (root.TryGetComponent(out OxygenCandle candle))
            return facts with { HasOxygenCandle = true, OxygenCandleActive = candle.Data != null && candle.Data.active };

        return facts;
    }


    /// <summary>
    /// Clearly disposable trash: literal trash or spent/empty packaging. docs/items.md §1
    /// </summary>
    public static bool IsTrash(Grabbable item) => item.CanTrash && ItemPolicy.IsDisposableTrash(ReadFacts(item));

    /// <summary>
    /// Whether Buddy is allowed to tidy `item` under the current tidy filter. docs/items.md §3
    /// </summary>
    public static bool IsTidyTarget(Grabbable item)
    {
        TidyItemFilter filter = YourBuddyPlugin.ItemSettings.Tidy;
        return item.CanTrash && filter != TidyItemFilter.None && ItemPolicy.CanTidy(ReadFacts(item), filter);
    }

    /// <summary>
    /// Whether Buddy is allowed to sell `item` under the current sell filter. docs/items.md §4
    /// </summary>
    public static bool IsSellTarget(Grabbable item)
    {
        SellItemFilter filter = YourBuddyPlugin.ItemSettings.Sell;
        return item.CanSell && filter != SellItemFilter.None &&
               ItemPolicy.CanSell(ReadFacts(item, includePackaging: false), filter);
    }

    /// <summary>
    /// What idle play may pick up. Disposable trash, or any loose item with ItemPlayAnything. docs/items.md §5
    /// </summary>
    public static bool IsPlaything(Grabbable item) =>
        YourBuddyPlugin.ConfigItemPlayAnything.Value || IsTrash(item);

    /// <summary>
    /// Nearest first is the right order; always taking the very nearest is what makes the buddy
    /// look mechanical. Shuffles the head of an already sorted candidate list. docs/items.md
    /// </summary>
    public static void ShuffleNearest<T>(List<T> sorted)
    {
        for (int i = Mathf.Min(PickNearest, sorted.Count) - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (sorted[i], sorted[j]) = (sorted[j], sorted[i]);
        }
    }

    /// <summary>
    /// Collects into PutAwayItems what sits in a fridge, cabinet, closet, chest or locker within
    /// `radius` of `here`, flat. Those items are never loose. docs/items.md §1
    /// </summary>
    public static void CollectContainerContents(Vector3 here, float radius)
    {
        CheckedContainers.Clear();
        foreach (Door door in SceneScan.ThisFrame<Door>())
        {
            Transform? root = ContainerOf(door, out InstantItemDetector? contents);
            if (root == null || !CheckedContainers.Add(root) || FlatDistanceSq(root.position, here) > radius * radius) continue;

            // Both were found together.
            PutAwayItems.UnionWith(contents!.GetItemsInZone());
        }
        CheckedContainers.Clear();
    }

    /// <summary>
    /// A fridge, cabinet, closet, chest or locker near the buddy: what holds its contents, its doors,
    /// and the face between them it is walked up to.
    /// </summary>
    public readonly struct ContainerSpot(Transform root, InstantItemDetector contents, Vector3 face)
    {
        public readonly Transform Root = root;
        public readonly InstantItemDetector Contents = contents;
        public readonly Vector3 Face = face;

        /// <summary>
        /// In a custom room whose structure is switched off.
        /// </summary>
        public bool StructureOff()
        {
            CustomRoom room = Root.GetComponentInParent<CustomRoom>(true);
            return room != null && !room.Enabled;
        }
    }

    /// <summary>
    /// Every container whose doors' face is within `radius` of `here`, flat, once each (a closet has two
    /// doors). The list is shared, so one collector at a time. docs/snacks.md §1
    /// </summary>
    public static List<ContainerSpot> ContainersNear(Vector3 here, float radius)
    {
        NearbyContainers.Clear();
        CheckedContainers.Clear();
        float coarseSq = (radius + 3f) * (radius + 3f);
        float radiusSq = radius * radius;
        foreach (Door door in SceneScan.ThisFrame<Door>())
        {
            Transform? root = ContainerOf(door, out InstantItemDetector? contents);
            if (root == null || !CheckedContainers.Add(root) || FlatDistanceSq(root.position, here) > coarseSq) continue;

            root.GetComponentsInChildren(false, ContainerDoors);
            Vector3 face = DoorFacePoint(ContainerDoors);
            // Both were found together.
            if (FlatDistanceSq(face, here) <= radiusSq) NearbyContainers.Add(new ContainerSpot(root, contents!, face));
        }
        ContainerDoors.Clear();
        CheckedContainers.Clear();
        return NearbyContainers;
    }

    /// <summary>
    /// The object a furniture door belongs to, the nearest ancestor with a Furniture child that
    /// has an itemMover. In the scene that is every fridge, closet, chest and locker. docs/snacks.md §1
    /// </summary>
    public static Transform? ContainerOf(Door door, out InstantItemDetector? contents)
    {
        contents = null;
        Transform parent = door.transform.parent;
        for (int depth = 0; parent != null && depth < ContainerSearchDepth; depth++, parent = parent.parent)
        {
            for (int i = 0, count = parent.childCount; i < count; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.TryGetComponent(out Furniture furniture)) continue;

                contents = GameInternals.FurnitureAccess.ItemMover(furniture);
                if (contents != null) return parent;
            }
        }
        return null;
    }

    /// <summary>
    /// Between the closed doors' colliders, the face the buddy walks up to.
    /// </summary>
    public static Vector3 DoorFacePoint(IReadOnlyList<Door> doors)
    {
        Vector3 sum = Vector3.zero;
        for (int i = 0; i < doors.Count; i++)
        {
            Door door = doors[i];
            sum += ColliderBounds(door.gameObject, out Bounds bounds) ? bounds.center : door.transform.position;
        }
        return sum / doors.Count;
    }

    public static string ContainerKind(Transform container)
    {
        string name = container.name;
        if (name.Contains("Fridge", StringComparison.Ordinal)) return "fridge";

        if (name.Contains("Closet", StringComparison.Ordinal) || name.Contains("Cabinet", StringComparison.Ordinal)) return "cabinet";

        if (name.Contains("Chest", StringComparison.Ordinal)) return "chest";

        return name.Contains("Locker", StringComparison.Ordinal) ? "locker" : "container";
    }

    /// <summary>
    /// Door.Open, which the player's Door.Switch calls. Plays the sound and animation and fires the
    /// scene's OnOpen wiring (fridge light and freezer, hiding spot). docs/snacks.md §1
    /// </summary>
    public static void OpenContainerDoors(IReadOnlyList<Door> doors, List<Door> opened, string name)
    {
        for (int i = 0; i < doors.Count; i++)
        {
            Door door = doors[i];
            if (door == null || door.Opened) continue;

            door.Open();
            opened.Add(door);
        }
        YourBuddyPlugin.Log.LogInfo(opened.Count > 0
            ? $"[ai] Opened {name}"
            : $"[ai] Looking into {name} - it was already open");
    }

    /// <summary>
    /// However a snack or tidying ended. Not while the player hides inside, since that is their door.
    /// docs/invariants.md#a-snack-closes-what-it-opened
    /// </summary>
    public static void CloseOpenedDoors(List<Door> opened, HidingSpot? hideout, string name)
    {
        if (opened.Count == 0) return;

        bool hiding = hideout != null && hideout.CurrentInteractor != null;
        int closed = 0;
        foreach (Door door in opened)
        {
            if (hiding || door == null || !door.Opened) continue;

            door.Close();
            closed++;
        }
        opened.Clear();
        if (closed > 0) YourBuddyPlugin.Log.LogInfo($"[ai] Closed {name}");
    }
}
