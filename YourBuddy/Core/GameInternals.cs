using System.Collections.Generic;
using FMODUnity;
using Space;
using UnityEngine;

namespace YourBuddy
{
    /// <summary>
    /// The game's private members that YourBuddy alone needs, typed. The build references a
    /// publicized Assembly-CSharp.dll, so the compiler checks every member; the game runs the
    /// stock assembly. NPC.Core keeps its own.
    /// </summary>
    internal static class GameInternals
    {
        internal static class EquipmentHolderAccess
        {
            internal static Transform? DropPoint(EquipmentHolder holder) => holder != null ? holder.dropPoint : null;
        }

        internal static class ResourceAccess
        {
            internal static ResourceContainer? Current(RefillController controller) =>
                controller != null ? controller.currentCell : null;

            internal static ItemDetector? Slot(RefillController controller) =>
                controller != null ? controller.itemDetector : null;

            internal static bool IsLoading(RefillController controller) => controller != null && controller.loading;
        }

        internal static class ShopAccess
        {
            internal static Grabbable[]? Stock(Shop shop) => shop != null ? shop.items : null;
            internal static Transform? Outlet(Shop shop) => shop != null ? shop.spawnPoint : null;

            internal static void Buy(Shop shop, int index, Player player)
            {
                if (shop == null) return;

                int old = shop.currentItem;
                try
                {
                    shop.currentItem = index;
                    shop.TryBuyChosenItem(player);
                }
                finally { shop.currentItem = old; }
            }
        }

        /// <summary>
        /// Ragdoll parts and model of the PlayerController prefab a buddy is cloned from.
        /// </summary>
        internal static class PlayerControllerAccess
        {
            internal static GameObject? GetRagdollObject(PlayerController? controller) =>
                controller != null ? controller.ragdollObject : null;

            internal static Rigidbody? GetRagdollRigidbody(PlayerController? controller) =>
                controller != null ? controller.ragdoll : null;

            internal static Animator? GetModelAnimator(PlayerController? controller) =>
                controller != null ? controller.animator : null;
        }

        /// <summary>
        /// The player prefab on GameManager that the buddy is cloned from.
        /// </summary>
        internal static class GameManagerAccess
        {
            internal static Player? GetPlayerPrefab(GameManager? manager) => manager != null ? manager.playerPrefab : null;
        }

        /// <summary>
        /// How the player's pod opens, replayed on the prop capsule the buddy wakes in.
        /// docs/game-model.md#the-cryo-room
        /// </summary>
        internal static class CryoPodAnimatorAccess
        {
            internal static Transform? GetDoor(CryoPodAnimator? animator) => animator != null ? animator.door : null;
            internal static AnimationCurve? GetCurve(CryoPodAnimator? animator) =>
                animator != null ? animator.openAnimationCurve : null;
            internal static float? GetSpeed(CryoPodAnimator? animator) => animator != null ? animator.animationSpeed : null;
            internal static float? GetSlideRange(CryoPodAnimator? animator) => animator != null ? animator.slideRange : null;
            internal static float? GetOpenRange(CryoPodAnimator? animator) => animator != null ? animator.openRange : null;
            internal static EventReference? GetOpenEvent(CryoPodAnimator? animator) => animator != null ? animator.openEvent : null;
        }

        /// <summary>
        /// The point the monster casts its sight line from. The buddy looks there to see it.
        /// docs/fear.md
        /// </summary>
        internal static class BreathlessControllerAccess
        {
            internal static Transform? GetRaycastPoint(BreathlessController? controller) =>
                controller != null ? controller.raycastPoint : null;
        }

        /// <summary>
        /// The Furniture detector for what moves with it, which is what a container holds. docs/snacks.md §1
        /// </summary>
        internal static class FurnitureAccess
        {
            internal static InstantItemDetector? GetItemMover(Furniture? furniture) =>
                furniture != null ? furniture.itemMover : null;
        }

        /// <summary>
        /// The TrashCan trigger that takes an item in. docs/items.md §1
        /// </summary>
        internal static class TrashCanAccess
        {
            internal static ItemDestroyer? GetItemDestroyer(TrashCan? bin) => bin != null ? bin.itemDestroyer : null;
        }

        /// <summary>
        /// SellStation detectors (items loaded, anyone caught inside), gate and button. docs/items.md §1
        /// </summary>
        internal static class SellStationAccess
        {
            internal static InstantItemDetector? GetItemDetector(SellStation? station) =>
                station != null ? station.itemDetector : null;
            internal static IReadOnlyList<DetectionBox>? GetDetectionBoxes(InstantItemDetector? detector) =>
                detector != null ? detector.DetectionBoxes : null;
            internal static InstantItemDetector? GetInstantDetector(SellStation? station) =>
                station != null ? station.instantDetector : null;
            internal static Gate? GetGate(SellStation? station) => station != null ? station.gate : null;
            internal static Space.Button? GetSellButton(SellStation? station) =>
                station != null ? station.sellButton : null;
        }

        /// <summary>
        /// The player's suit equip sound, replayed when the buddy suits up. docs/eva.md
        /// </summary>
        internal static class EquipmentSystemAccess
        {
            internal static EventReference? GetSuitEquipEvent(EquipmentSystem? system) =>
                system != null ? system.suitEquipEvent : null;
        }

        /// <summary>
        /// The game's own sounds the buddy's anomalies borrow, read off whichever instance is in the
        /// scene. docs/anomalies.md#5-sounds
        /// </summary>
        internal static class ScareSoundAccess
        {
            internal static EventReference? GetScreech(Breathless? b) => b != null ? b.screechSound : null;
            internal static EventReference? GetTalk(AssistanceBot? bot) => bot != null ? bot.talkSound : null;
            internal static EventReference? GetScream(UnsealScream? e) => e != null ? e.screamSound : null;
            internal static EventReference? GetRandom(RandomSound? e) => e != null ? e.sound : null;
            internal static EventReference? GetBackground(BackgroundSound? e) => e != null ? e.scarySound : null;
        }

        /// <summary>
        /// Save id and item flags for anomaly props. They clone the game's own item and blood decal,
        /// and the save never sees them. docs/anomalies.md#meat
        /// </summary>
        internal static class PropAccess
        {
            /// <summary>
            /// A clone that kept the original's save id would share its data.
            /// </summary>
            internal static void ClearId(Grabbable item) => item.id = 0u;
            internal static void ClearId(Cleanable dirt) => dirt.id = 0u;

            internal static void SetItem(Grabbable item, string signature, bool canStore, bool canSell, bool canTrash, int price)
            {
                item.signature = signature;
                item.canStore = canStore;
                item.canSell = canSell;
                item.canTrash = canTrash;
                item.price = price;
            }

            /// <summary>
            /// The item's landing sound never plays: its last impact is put out of reach of Time.time.
            /// </summary>
            internal static void MuteImpacts(Grabbable item) => item.lastImpactTime = float.MaxValue;
        }

        /// <summary>
        /// An airlock's two doors, for the EVA run's wait in the chamber.
        /// </summary>
        internal static class AirlockAccess
        {
            internal static Gate? GetOuterDoor(Airlock? airlock) => airlock != null ? airlock.OuterDoor : null;
            internal static Gate? GetInnerDoor(Airlock? airlock) => airlock != null ? airlock.InnerDoor : null;
        }

        /// <summary>
        /// The room a station's Docker opens onto: its docking corridor. docs/behaviour.md#where-a-wander-ends
        /// </summary>
        internal static class DockerAccess
        {
            internal static Room? GetEntryRoom(Docker? docker) => docker != null ? docker.entryRoom : null;
        }
    }
}
