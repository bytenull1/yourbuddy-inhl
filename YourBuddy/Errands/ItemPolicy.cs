using System;
using System.Collections.Generic;
using UnityEngine;

namespace YourBuddy
{
    /// <summary>
    /// Categories the player may allow Buddy to clear into trash cans.
    /// Defaults to clearly disposable items only; pipes are opt-in.
    /// </summary>
    [Flags]
    public enum TidyItemFilter
    {
        None = 0,
        Trash = 1 << 0,
        EmptyPackaging = 1 << 1,
        Pipes = 1 << 2,
        Default = Trash | EmptyPackaging,
    }

    /// <summary>
    /// Categories the player may allow Buddy to carry to a sell station and sell.
    /// Defaults to compacted trash boxes only; harvests, ores, pipes and loose trash are opt-in.
    /// </summary>
    [Flags]
    public enum SellItemFilter
    {
        None = 0,
        TrashBoxes = 1 << 0,
        Trash = 1 << 1,
        EmptyPackaging = 1 << 2,
        Pipes = 1 << 3,
        PlantHarvests = 1 << 4,
        Ores = 1 << 5,
        Default = TrashBoxes,
    }

    internal enum ItemCategory
    {
        Protected,
        Trash,
        EmptyPackaging,
        TrashBox,
        Pipe,
        PlantHarvest,
        Ore,
    }

    internal enum ItemReleaseContext
    {
        PlayFloor,
        SellZone,
        TrashSlot,
        ResourceStorage,
        InterruptDrop,
    }

    internal enum ItemReleaseMode
    {
        QuickFloorDrop,
        CarefulLower,
        ReachIntoSlot,
    }

    /// <summary>
    /// Pure snapshot of a Grabbable item's game flags and consumable state, kept free of scene lookups
    /// so policy and placement rules can run directly in check harnesses.
    /// </summary>
    internal readonly struct ItemFacts
    {
        public string Signature { get; init; }
        public string Name { get; init; }
        public bool CanTrash { get; init; }
        public bool CanSell { get; init; }
        public bool HasFood { get; init; }
        public int FoodUsages { get; init; }
        public bool HasSeedPack { get; init; }
        public int Seeds { get; init; }
        public bool HasLootBox { get; init; }
        public bool LootBoxBroken { get; init; }
        public bool HasResourceContainer { get; init; }
        public int ResourceValue { get; init; }
        public bool HasConsumable { get; init; }
        public int ConsumableCharges { get; init; }
        public bool HasOxygenCandle { get; init; }
        public bool OxygenCandleActive { get; init; }
    }

    /// <summary>
    /// Pure item classification, release-mode choice and sell-station slot placement. docs/items.md
    /// </summary>
    internal static class ItemPolicy
    {
        public const string TrashSignature = "TRASH";
        public const string TrashBoxSignature = "TRASH_BOX";
        public const string HarvestedPlantSignature = "HARVESTED_PLANT";
        public const string MetalPipeSignature = "METAL_PIPE";
        public const string PipeJointSignature = "PIPE_JOINT";
        public const string OreSignature = "ORE";
        public const string RichOreSignature = "RICH_ORE";
        public const string RockSignature = "ROCK";

        /// <summary>
        /// Floor clearance matching PlayerController.GetDropPoint (itemRadius + 0.05 m).
        /// </summary>
        public const float DropFloorClearance = 0.05f;
        /// <summary>
        /// Low quick-drop release height for loose trash, avoiding slow elevator lowering.
        /// </summary>
        public const float QuickDropHeight = 0.14f;
        /// <summary>
        /// Smallest footprint edge assumed when laying out non-box items (harvests, pipes, ores) in a sell zone.
        /// </summary>
        public const float MinSellItemEdge = 0.08f;

        public static ItemCategory Classify(in ItemFacts item)
        {
            string sig = item.Signature ?? string.Empty;

            if (sig == TrashSignature) return ItemCategory.Trash;
            if (sig == TrashBoxSignature) return ItemCategory.TrashBox;
            if (sig is MetalPipeSignature or PipeJointSignature) return ItemCategory.Pipe;
            if (sig == HarvestedPlantSignature) return ItemCategory.PlantHarvest;
            if (sig is OreSignature or RichOreSignature) return ItemCategory.Ore;
            if (sig == RockSignature) return IsMarkedRock(item.Name) ? ItemCategory.Protected : ItemCategory.Ore;

            if (item.HasFood) return item.FoodUsages <= 0 ? ItemCategory.EmptyPackaging : ItemCategory.Protected;
            if (item.HasSeedPack) return item.Seeds <= 0 ? ItemCategory.EmptyPackaging : ItemCategory.Protected;
            if (item.HasLootBox) return item.LootBoxBroken ? ItemCategory.EmptyPackaging : ItemCategory.Protected;
            if (item.HasResourceContainer) return item.ResourceValue <= 0 ? ItemCategory.EmptyPackaging : ItemCategory.Protected;
            if (item.HasConsumable) return item.ConsumableCharges <= 0 ? ItemCategory.EmptyPackaging : ItemCategory.Protected;
            if (item.HasOxygenCandle) return !item.OxygenCandleActive ? ItemCategory.EmptyPackaging : ItemCategory.Protected;

            return ItemCategory.Protected;
        }

        /// <summary>
        /// Clearly disposable trash: literal trash or spent/empty packaging that the game marks CanTrash.
        /// </summary>
        public static bool IsDisposableTrash(in ItemFacts item) =>
            item.CanTrash && Classify(item) is ItemCategory.Trash or ItemCategory.EmptyPackaging;

        public static bool CanTidy(in ItemFacts item, TidyItemFilter filter)
        {
            if (!item.CanTrash || filter == TidyItemFilter.None) return false;

            return Classify(item) switch
            {
                ItemCategory.Trash => (filter & TidyItemFilter.Trash) != 0,
                ItemCategory.EmptyPackaging => (filter & TidyItemFilter.EmptyPackaging) != 0,
                ItemCategory.Pipe => (filter & TidyItemFilter.Pipes) != 0,
                _ => false,
            };
        }

        public static bool CanSell(in ItemFacts item, SellItemFilter filter)
        {
            if (!item.CanSell || filter == SellItemFilter.None) return false;

            return Classify(item) switch
            {
                ItemCategory.TrashBox => (filter & SellItemFilter.TrashBoxes) != 0,
                ItemCategory.Trash => (filter & SellItemFilter.Trash) != 0,
                ItemCategory.EmptyPackaging => (filter & SellItemFilter.EmptyPackaging) != 0,
                ItemCategory.Pipe => (filter & SellItemFilter.Pipes) != 0,
                ItemCategory.PlantHarvest => (filter & SellItemFilter.PlantHarvests) != 0,
                ItemCategory.Ore => (filter & SellItemFilter.Ores) != 0,
                _ => false,
            };
        }

        /// <summary>
        /// Chooses how Buddy releases a carried item. Loose disposable trash on open floor away from
        /// machines uses a quick floor drop; precise machine zones and non-trash items stay controlled.
        /// </summary>
        public static ItemReleaseMode ChooseReleaseMode(
            ItemCategory category, ItemReleaseContext context, bool nearMachine, bool floorClear)
        {
            return context switch
            {
                ItemReleaseContext.TrashSlot or ItemReleaseContext.SellZone => ItemReleaseMode.ReachIntoSlot,
                ItemReleaseContext.ResourceStorage => ItemReleaseMode.CarefulLower,
                ItemReleaseContext.InterruptDrop => ItemReleaseMode.QuickFloorDrop,
                ItemReleaseContext.PlayFloor when !nearMachine && floorClear &&
                    category is ItemCategory.Trash or ItemCategory.EmptyPackaging => ItemReleaseMode.QuickFloorDrop,
                _ => ItemReleaseMode.CarefulLower,
            };
        }

        public static float QuickDropCentreY(float floorY, float extentsY) =>
            floorY + Mathf.Max(QuickDropHeight, Mathf.Max(0f, extentsY) + DropFloorClearance);

        public static float CarefulLowerCentreY(float floorY, float extentsY) =>
            floorY + Mathf.Max(0f, extentsY) + DropFloorClearance;

        /// <summary>
        /// Computes an upright, axis-aligned slot inside `zone` clear of `taken` items, lowest layer first
        /// and nearest `carrierPos` on XZ. Returns false when the item does not fit or every slot is taken.
        /// </summary>
        public static bool TryFindSellSlot(
            Bounds zone, Vector3 rawItemSize, IReadOnlyList<Bounds> taken, Vector3 carrierPos,
            float margin, float gap, float dropHeight, out Vector3 point, out float yawDegrees)
        {
            Vector3 size = new(
                Mathf.Max(MinSellItemEdge, Mathf.Abs(rawItemSize.x)),
                Mathf.Max(MinSellItemEdge, Mathf.Abs(rawItemSize.y)),
                Mathf.Max(MinSellItemEdge, Mathf.Abs(rawItemSize.z)));

            int cellsX = Mathf.FloorToInt((zone.size.x - 2f * margin + gap) / (size.x + gap));
            int cellsZ = Mathf.FloorToInt((zone.size.z - 2f * margin + gap) / (size.z + gap));
            int turnedX = Mathf.FloorToInt((zone.size.x - 2f * margin + gap) / (size.z + gap));
            int turnedZ = Mathf.FloorToInt((zone.size.z - 2f * margin + gap) / (size.x + gap));

            bool turned = turnedX * turnedZ > cellsX * cellsZ;
            yawDegrees = turned ? 90f : 0f;
            Vector3 footprint = turned ? new Vector3(size.z, size.y, size.x) : size;
            int columns = turned ? turnedX : cellsX;
            int rows = turned ? turnedZ : cellsZ;
            int layers = Mathf.FloorToInt((zone.size.y + gap) / (size.y + gap));

            point = default;
            if (columns < 1 || rows < 1 || layers < 1) return false;

            float bestReach = float.MaxValue;
            bool found = false;
            Vector3 insetSize = new(
                Mathf.Max(0.01f, footprint.x - 0.02f),
                Mathf.Max(0.01f, footprint.y - 0.02f),
                Mathf.Max(0.01f, footprint.z - 0.02f));

            for (int layer = 0; layer < layers && !found; layer++)
            {
                for (int column = 0; column < columns; column++)
                {
                    for (int row = 0; row < rows; row++)
                    {
                        Vector3 centre = new(
                            zone.center.x + (column - (columns - 1) * 0.5f) * (footprint.x + gap),
                            zone.min.y + footprint.y * 0.5f + layer * (footprint.y + gap) + dropHeight,
                            zone.center.z + (row - (rows - 1) * 0.5f) * (footprint.z + gap));
                        Bounds slot = new(centre, insetSize);

                        bool overlaps = false;
                        for (int i = 0; i < taken.Count; i++)
                        {
                            if (taken[i].Intersects(slot))
                            {
                                overlaps = true;
                                break;
                            }
                        }
                        if (overlaps) continue;

                        float dx = centre.x - carrierPos.x;
                        float dz = centre.z - carrierPos.z;
                        float reach = dx * dx + dz * dz;
                        if (reach >= bestReach) continue;

                        bestReach = reach;
                        point = centre;
                        found = true;
                    }
                }
            }
            return found;
        }

        private static bool IsMarkedRock(string? name) =>
            !string.IsNullOrEmpty(name) &&
            name!.StartsWith("Marked", StringComparison.OrdinalIgnoreCase); // Guarded by IsNullOrEmpty above.
    }
}
