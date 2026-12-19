using System.Collections.Generic;
using UnityEngine;
using Xunit;
using YourBuddy;

namespace ItemPolicyChecks
{
    public sealed class Checks
    {
        private static ItemFacts Trash() => new() { Signature = "TRASH", Name = "Trash", CanTrash = true, CanSell = true };
        private static ItemFacts TrashBox() => new() { Signature = "TRASH_BOX", Name = "TrashBox", CanTrash = false, CanSell = true };
        private static ItemFacts EmptyFood() => new() { Signature = "CEREAL_BOX", Name = "CerealBox", CanTrash = true, CanSell = true, HasFood = true, FoodUsages = 0 };
        private static ItemFacts EdibleFood() => new() { Signature = "CEREAL_BOX", Name = "CerealBox", CanTrash = true, CanSell = true, HasFood = true, FoodUsages = 2 };
        private static ItemFacts EmptySeeds() => new() { Signature = "SEED_PACK", Name = "SeedPackGreen", CanTrash = true, CanSell = true, HasSeedPack = true, Seeds = 0 };
        private static ItemFacts FullSeeds() => new() { Signature = "SEED_PACK", Name = "SeedPackGreen", CanTrash = true, CanSell = true, HasSeedPack = true, Seeds = 3 };
        private static ItemFacts BrokenBox() => new() { Signature = "CARDBOARD_BOX", Name = "CardboardBox", CanTrash = true, CanSell = true, HasLootBox = true, LootBoxBroken = true };
        private static ItemFacts IntactBox() => new() { Signature = "CARDBOARD_BOX", Name = "CardboardBox", CanTrash = false, CanSell = false, HasLootBox = true, LootBoxBroken = false };
        private static ItemFacts EmptyCell() => new() { Signature = "ENERGY_CELL", Name = "CellEnergy", CanTrash = true, CanSell = true, HasResourceContainer = true, ResourceValue = 0 };
        private static ItemFacts PartialCell() => new() { Signature = "ENERGY_CELL", Name = "CellEnergy", CanTrash = true, CanSell = true, HasResourceContainer = true, ResourceValue = 120 };
        private static ItemFacts EmptyAidKit() => new() { Signature = "FIRST_AID_KIT", Name = "FirstAidKit", CanTrash = true, CanSell = true, HasConsumable = true, ConsumableCharges = 0 };
        private static ItemFacts FullAidKit() => new() { Signature = "FIRST_AID_KIT", Name = "FirstAidKit", CanTrash = true, CanSell = true, HasConsumable = true, ConsumableCharges = 2 };
        private static ItemFacts SpentCandle() => new() { Signature = "OXYGEN_CANDLE", Name = "OxygenCandle", CanTrash = true, CanSell = true, HasOxygenCandle = true, OxygenCandleActive = false };
        private static ItemFacts UnusedCandle() => new() { Signature = "OXYGEN_CANDLE", Name = "OxygenCandle", CanTrash = true, CanSell = true, HasOxygenCandle = true, OxygenCandleActive = true };
        private static ItemFacts MetalPipe() => new() { Signature = "METAL_PIPE", Name = "MetalPipe", CanTrash = true, CanSell = true };
        private static ItemFacts PipeJoint() => new() { Signature = "PIPE_JOINT", Name = "PipeJoint", CanTrash = true, CanSell = true };
        private static ItemFacts HarvestedPlant() => new() { Signature = "HARVESTED_PLANT", Name = "HarvestedGreen", CanTrash = true, CanSell = true };
        private static ItemFacts Ore() => new() { Signature = "ORE", Name = "Ore1", CanTrash = true, CanSell = true };
        private static ItemFacts RichOre() => new() { Signature = "RICH_ORE", Name = "Ore2", CanTrash = true, CanSell = true };
        private static ItemFacts LooseRock() => new() { Signature = "ROCK", Name = "Ore0", CanTrash = true, CanSell = true };
        private static ItemFacts MarkedRock() => new() { Signature = "ROCK", Name = "MarkedRock", CanTrash = true, CanSell = true };
        private static ItemFacts Lamp() => new() { Signature = "LAMP", Name = "LampWhite", CanTrash = true, CanSell = true };
        private static ItemFacts SpaceSuit() => new() { Signature = "SPACE_SUIT", Name = "SpaceSuit", CanTrash = true, CanSell = true };

        [Fact]
        public void DefaultTidyFilters()
        {
            TidyItemFilter defaults = TidyItemFilter.Default;

            Assert.True(ItemPolicy.CanTidy(Trash(), defaults));
            Assert.True(ItemPolicy.CanTidy(EmptyFood(), defaults));
            Assert.True(ItemPolicy.CanTidy(EmptySeeds(), defaults));
            Assert.True(ItemPolicy.CanTidy(BrokenBox(), defaults));
            Assert.True(ItemPolicy.CanTidy(EmptyCell(), defaults));
            Assert.True(ItemPolicy.CanTidy(EmptyAidKit(), defaults));
            Assert.True(ItemPolicy.CanTidy(SpentCandle(), defaults));

            // Opt-in categories stay off by default.
            Assert.False(ItemPolicy.CanTidy(MetalPipe(), defaults));
            Assert.False(ItemPolicy.CanTidy(PipeJoint(), defaults));
            Assert.False(ItemPolicy.CanTidy(HarvestedPlant(), defaults));
            Assert.False(ItemPolicy.CanTidy(Ore(), defaults));
            Assert.False(ItemPolicy.CanTidy(RichOre(), defaults));
            Assert.False(ItemPolicy.CanTidy(LooseRock(), defaults));
            Assert.False(ItemPolicy.CanTidy(EdibleFood(), defaults));
            Assert.False(ItemPolicy.CanTidy(FullSeeds(), defaults));
            Assert.False(ItemPolicy.CanTidy(PartialCell(), defaults));
            Assert.False(ItemPolicy.CanTidy(FullAidKit(), defaults));
            Assert.False(ItemPolicy.CanTidy(UnusedCandle(), defaults));

            // Protected items and trash boxes are never tidied.
            Assert.False(ItemPolicy.CanTidy(TrashBox(), defaults));
            Assert.False(ItemPolicy.CanTidy(IntactBox(), defaults));
            Assert.False(ItemPolicy.CanTidy(MarkedRock(), defaults));
            Assert.False(ItemPolicy.CanTidy(Lamp(), defaults));
            Assert.False(ItemPolicy.CanTidy(SpaceSuit(), defaults));
        }

        [Fact]
        public void SellFiltersAndHarvests()
        {
            SellItemFilter defaults = SellItemFilter.Default;
            Assert.True(ItemPolicy.CanSell(TrashBox(), defaults));
            Assert.False(ItemPolicy.CanSell(HarvestedPlant(), defaults));
            Assert.False(ItemPolicy.CanSell(Ore(), defaults));
            Assert.False(ItemPolicy.CanSell(RichOre(), defaults));
            Assert.False(ItemPolicy.CanSell(LooseRock(), defaults));
            Assert.False(ItemPolicy.CanSell(MetalPipe(), defaults));
            Assert.False(ItemPolicy.CanSell(PipeJoint(), defaults));
            Assert.False(ItemPolicy.CanSell(Trash(), defaults));
            Assert.False(ItemPolicy.CanSell(EmptyFood(), defaults));
            Assert.False(ItemPolicy.CanSell(PartialCell(), defaults));

            // Enabling PlantHarvests makes harvested plants sellable while keeping ores, pipes and protected gear safe.
            SellItemFilter withHarvests = SellItemFilter.Default | SellItemFilter.PlantHarvests;
            Assert.True(ItemPolicy.CanSell(TrashBox(), withHarvests));
            Assert.True(ItemPolicy.CanSell(HarvestedPlant(), withHarvests));
            Assert.False(ItemPolicy.CanSell(Ore(), withHarvests));
            Assert.False(ItemPolicy.CanSell(MetalPipe(), withHarvests));
            Assert.False(ItemPolicy.CanSell(Lamp(), withHarvests));
            Assert.False(ItemPolicy.CanSell(SpaceSuit(), withHarvests));

            // Enabling Ores and Pipes unlocks them while MarkedRock and protected items stay off limits.
            SellItemFilter withOresAndPipes = withHarvests | SellItemFilter.Ores | SellItemFilter.Pipes;
            Assert.True(ItemPolicy.CanSell(Ore(), withOresAndPipes));
            Assert.True(ItemPolicy.CanSell(RichOre(), withOresAndPipes));
            Assert.True(ItemPolicy.CanSell(LooseRock(), withOresAndPipes));
            Assert.True(ItemPolicy.CanSell(MetalPipe(), withOresAndPipes));
            Assert.True(ItemPolicy.CanSell(PipeJoint(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(MarkedRock(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(SpaceSuit(), withOresAndPipes));

            // Useful supplies and tidy-only trash stay unsellable even with all sell flags enabled, and CanSell is respected.
            Assert.False(ItemPolicy.CanSell(Trash(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(EmptyFood(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(PartialCell(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(EdibleFood(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(Lamp(), withOresAndPipes));
            Assert.False(ItemPolicy.CanSell(HarvestedPlant() with { CanSell = false }, withOresAndPipes));
        }

        [Fact]
        public void TidyHonorsEligibilityAndFlags()
        {
            Assert.False(ItemPolicy.CanTidy(Trash() with { CanTrash = false }, TidyItemFilter.Default));

            // Turning off Trash keeps only EmptyPackaging.
            Assert.False(ItemPolicy.CanTidy(Trash(), TidyItemFilter.EmptyPackaging));
            Assert.True(ItemPolicy.CanTidy(EmptyFood(), TidyItemFilter.EmptyPackaging));
        }

        [Fact]
        public void QuickFloorDropPolicy()
        {
            Assert.Equal(
                ItemReleaseMode.QuickFloorDrop,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.PlayFloor, nearMachine: false, floorClear: true));

            // Near a machine or without confirmed clear floor falls back to careful lower.
            Assert.Equal(
                ItemReleaseMode.CarefulLower,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.PlayFloor, nearMachine: true, floorClear: true));
            Assert.Equal(
                ItemReleaseMode.CarefulLower,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.PlayFloor, nearMachine: false, floorClear: false));

            Assert.Equal(
                ItemReleaseMode.ReachIntoSlot,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.TrashSlot, nearMachine: false, floorClear: true));
            Assert.Equal(
                ItemReleaseMode.ReachIntoSlot,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.SellZone, nearMachine: false, floorClear: true));
            Assert.Equal(
                ItemReleaseMode.CarefulLower,
                ItemPolicy.ChooseReleaseMode(ItemReleaseContext.ResourceStorage, nearMachine: false, floorClear: true));

            // Floor clearance always keeps the item collider above the deck.
            Assert.True(ItemPolicy.QuickDropCentreY(1.0f, 0.04f) >= 1.0f + 0.04f + ItemPolicy.DropFloorClearance);
            Assert.True(ItemPolicy.QuickDropCentreY(1.0f, 0.20f) >= 1.0f + 0.20f + ItemPolicy.DropFloorClearance);
            Assert.Equal(1.0f + 0.12f + ItemPolicy.DropFloorClearance, ItemPolicy.CarefulLowerCentreY(1.0f, 0.12f), 4);
        }

        [Fact]
        public void SellSlotPlacement()
        {
            // Transit sell station: 0.5 m cube, trash box 0.375 x 0.1875 x 0.25 m -> 2 stacked boxes.
            Bounds transitZone = new(new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f));
            Vector3 trashBoxSize = new(0.375f, 0.1875f, 0.25f);
            List<Bounds> taken = [];

            Assert.True(ItemPolicy.TryFindSellSlot(
                transitZone, trashBoxSize, taken, new Vector3(0f, 0f, -1.5f),
                0.02f, 0.02f, 0.03f, out Vector3 first, out float yaw1));
            Assert.Equal(0f, yaw1);
            Assert.InRange(first.y, 0.12f, 0.13f); // min.y (0) + 0.09375 + 0.03 = 0.12375

            taken.Add(new Bounds(first, trashBoxSize));
            Assert.True(ItemPolicy.TryFindSellSlot(
                transitZone, trashBoxSize, taken, new Vector3(0f, 0f, -1.5f),
                0.02f, 0.02f, 0.03f, out Vector3 second, out _));
            Assert.True(second.y > first.y + 0.18f);

            taken.Add(new Bounds(second, trashBoxSize));
            Assert.False(ItemPolicy.TryFindSellSlot(
                transitZone, trashBoxSize, taken, new Vector3(0f, 0f, -1.5f),
                0.02f, 0.02f, 0.03f, out _, out _));

            // Rectangular zone rotates item 90 deg when that increases slot capacity.
            Bounds narrowZone = new(new Vector3(0f, 0.25f, 0f), new Vector3(0.60f, 0.5f, 0.45f));
            Assert.True(ItemPolicy.TryFindSellSlot(
                narrowZone, trashBoxSize, [], new Vector3(1f, 0f, 0f),
                0.02f, 0.02f, 0.03f, out Vector3 nearCarrier, out float turnedYaw));
            Assert.Equal(90f, turnedYaw);
            Assert.True(nearCarrier.x > 0f); // Picked the column nearer carrierPos (+1, 0, 0).

            // Small non-box item (harvested plant) lays out cleanly without crashing or leaving the zone.
            Assert.True(ItemPolicy.TryFindSellSlot(
                transitZone, new Vector3(0.02f, 0.02f, 0.02f), [], new Vector3(0f, 0f, -1.5f),
                0.02f, 0.02f, 0.03f, out Vector3 harvestPos, out _));
            Assert.True(harvestPos.x >= transitZone.min.x && harvestPos.x <= transitZone.max.x);
            Assert.True(harvestPos.z >= transitZone.min.z && harvestPos.z <= transitZone.max.z);

            // Oversized item is rejected cleanly.
            Assert.False(ItemPolicy.TryFindSellSlot(
                transitZone, new Vector3(0.9f, 0.2f, 0.9f), [], Vector3.zero,
                0.02f, 0.02f, 0.03f, out _, out _));
        }

        [Fact]
        public void ItemsMenuTogglesAndResets()
        {
            ItemPolicySettings settings = new();
            ItemPolicyMenu menu = new(settings);

            // Closed: appends Items to the main command list.
            Assert.Contains("Items", menu.Commands(["Follow", "Tidy"]));
            Assert.False(menu.Open);

            // Opening shows all toggle rows and keeps the page open.
            Assert.NotNull(menu.Answer("Items"));
            Assert.True(menu.Open);
            Assert.True(menu.KeepPage);

            var rows = menu.Commands([]);
            Assert.Contains("Tidy trash: on", rows);
            Assert.Contains("Tidy packaging: on", rows);
            Assert.Contains("Sell trash boxes: on", rows);
            Assert.Contains("Sell pipes: off", rows);
            Assert.Contains("Sell harvests: off", rows);
            Assert.Contains("Sell ores: off", rows);

            // Toggle Sell harvests on and Tidy trash off.
            Assert.Equal("Sell harvests on.", menu.Answer("Sell harvests: off"));
            Assert.True((settings.Sell & SellItemFilter.PlantHarvests) != 0);

            menu.Commands([]);
            Assert.Equal("Tidy trash off.", menu.Answer("Tidy trash: on"));
            Assert.True((settings.Tidy & TidyItemFilter.Trash) == 0);

            // Defaults resets both back to safe defaults.
            menu.Commands([]);
            Assert.NotNull(menu.Answer("Defaults"));
            Assert.Equal(TidyItemFilter.Default, settings.Tidy);
            Assert.Equal(SellItemFilter.Default, settings.Sell);

            Assert.DoesNotContain("Orders", menu.Commands(["Follow"]));
        }

        [Fact]
        public void BrokenTabletsAreTidyTrashOnly()
        {
            ItemFacts broken = new() { Signature = "BROKEN_TABLET", CanTrash = true, CanSell = true };

            Assert.True(ItemPolicy.CanTidy(broken, TidyItemFilter.Trash));
            Assert.False(ItemPolicy.CanTidy(broken, TidyItemFilter.EmptyPackaging));
            Assert.False(ItemPolicy.CanTidy(broken with { CanTrash = false }, TidyItemFilter.Default));
            Assert.False(ItemPolicy.CanTidy(broken with { Signature = "TABLET" }, TidyItemFilter.Default));
            Assert.False(ItemPolicy.CanSell(broken, SellItemFilter.TrashBoxes | SellItemFilter.Pipes |
                SellItemFilter.PlantHarvests | SellItemFilter.Ores));
        }

        [Fact]
        public void AnotherSaveResetsItemFilters()
        {
            ItemPolicySettings settings = new();
            ItemPolicySettings saved = new() { Tidy = TidyItemFilter.None, Sell = SellItemFilter.Pipes };
            ItemPolicyMenu menu = new(settings);
            menu.Answer("Items");

            settings.Load(saved);
            Assert.Contains("Tidy trash: off", menu.Commands([]));
            Assert.Contains("Sell pipes: on", menu.Commands([]));
            Assert.NotNull(menu.Answer("Sell pipes: on"));
            Assert.Equal(SellItemFilter.Pipes, saved.Sell);

            settings.Load(null);
            Assert.Contains("Tidy trash: on", menu.Commands([]));
            Assert.Contains("Sell trash boxes: on", menu.Commands([]));
            Assert.Contains("Sell pipes: off", menu.Commands([]));
        }
    }
}
