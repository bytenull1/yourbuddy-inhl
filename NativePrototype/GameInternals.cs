using Space;
using UnityEngine;

namespace YourBuddy.NativePrototype;

internal static class GameInternals
{
    internal static Animator ModelAnimator(PlayerController controller) => controller.animator;

    internal static Player PlayerPrefab(GameManager game) => game.playerPrefab;
}
