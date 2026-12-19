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
            internal static GameObject? RagdollObject(PlayerController? controller) =>
                controller != null ? controller.ragdollObject : null;

            internal static Rigidbody? RagdollRigidbody(PlayerController? controller) =>
                controller != null ? controller.ragdoll : null;

            internal static Animator? ModelAnimator(PlayerController? controller) =>
                controller != null ? controller.animator : null;
        }

        /// <summary>
        /// The player prefab on GameManager that the buddy is cloned from.
        /// </summary>
        internal static class GameManagerAccess
        {
            internal static Player? PlayerPrefab(GameManager? manager) => manager != null ? manager.playerPrefab : null;
        }

        /// <summary>
        /// How the player's pod opens, replayed on the prop capsule the buddy wakes in.
        /// docs/game-model.md#the-cryo-room
        /// </summary>
        internal static class CryoPodAnimatorAccess
        {
            internal static Transform? Door(CryoPodAnimator? animator) => animator != null ? animator.door : null;

            internal static DoorMotion Motion(CryoPodAnimator? animator, float defaultSpeed, float defaultSlideRange, float defaultOpenRange) =>
                animator != null
                    ? new DoorMotion(animator.openAnimationCurve, animator.animationSpeed, animator.slideRange, animator.openRange, animator.openEvent)
                    : new DoorMotion(null, defaultSpeed, defaultSlideRange, defaultOpenRange, null);
        }

        /// <summary>
        /// The point the monster casts its sight line from. The buddy looks there to see it.
        /// docs/fear.md
        /// </summary>
        internal static class BreathlessControllerAccess
        {
            internal static Transform? RaycastPoint(BreathlessController? controller) =>
                controller != null ? controller.raycastPoint : null;
        }

        /// <summary>
        /// The Furniture detector for what moves with it, which is what a container holds. docs/snacks.md §1
        /// </summary>
        internal static class FurnitureAccess
        {
            internal static InstantItemDetector? ItemMover(Furniture? furniture) =>
                furniture != null ? furniture.itemMover : null;
        }

        /// <summary>
        /// The TrashCan trigger that takes an item in. docs/items.md §1
        /// </summary>
        internal static class TrashCanAccess
        {
            internal static ItemDestroyer? ItemDestroyer(TrashCan? bin) => bin != null ? bin.itemDestroyer : null;
        }

        /// <summary>
        /// SellStation detectors (items loaded, anyone caught inside), gate and button. docs/items.md §1
        /// </summary>
        internal static class SellStationAccess
        {
            internal static InstantItemDetector? ItemDetector(SellStation? station) =>
                station != null ? station.itemDetector : null;
            internal static InstantItemDetector? InstantDetector(SellStation? station) =>
                station != null ? station.instantDetector : null;
            internal static Gate? Gate(SellStation? station) => station != null ? station.gate : null;
            internal static Space.Button? SellButton(SellStation? station) =>
                station != null ? station.sellButton : null;
        }

        /// <summary>
        /// The player's suit equip sound, replayed when the buddy suits up. docs/eva.md
        /// </summary>
        internal static class EquipmentSystemAccess
        {
            internal static EventReference? SuitEquipEvent(EquipmentSystem? system) =>
                system != null ? system.suitEquipEvent : null;
        }

        /// <summary>
        /// The game's own sounds the buddy's anomalies borrow, read off whichever instance is in the
        /// scene. docs/anomalies.md#5-sounds
        /// </summary>
        internal static class ScareSoundAccess
        {
            internal static EventReference? Screech(Breathless? b) => b != null ? b.screechSound : null;
            internal static EventReference? Talk(AssistanceBot? bot) => bot != null ? bot.talkSound : null;
            internal static EventReference? Scream(UnsealScream? e) => e != null ? e.screamSound : null;
            internal static EventReference? Random(RandomSound? e) => e != null ? e.sound : null;
            internal static EventReference? Background(BackgroundSound? e) => e != null ? e.scarySound : null;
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
        /// The room a station's Docker opens onto: its docking corridor. docs/behaviour.md#where-a-wander-ends
        /// </summary>
        internal static class DockerAccess
        {
            internal static Room? EntryRoom(Docker? docker) => docker != null ? docker.entryRoom : null;
        }
    }
}
