using System;
using NPC.Core.NativePrototype;
using UnityEngine;
using Object = UnityEngine.Object;

namespace YourBuddy.NativePrototype;

internal sealed class BuddyBody
{
    internal const string Name = "YourBuddy Buddy";
    private static readonly int Walking = Animator.StringToHash("isWalking");

    internal GameObject Root { get; }
    private readonly CharacterController _controller;
    private readonly NativeNpcRuntime _runtime;
    private readonly GroundFollower _follower;
    private readonly Animator? _animator;

    private BuddyBody(GameObject root, CharacterController controller, Animator? animator, Action<string> log)
    {
        Root = root;
        _controller = controller;
        _runtime = NativeNpcRuntime.Current ?? throw new InvalidOperationException("Native NPC.Core is unavailable.");
        _follower = _runtime.Register(controller, log);
        _animator = animator;
    }

    internal static BuddyBody Create(GameManager game, Vector3 position, Quaternion rotation, Action<string> log,
        Transform? anchor = null)
    {
        CharacterController controller = NativeWalkerBody.Create(game, Name, position, rotation, true, out Animator? animator);
        GameObject clone = controller.gameObject;
        try
        {
            if (anchor != null) clone.transform.SetParent(anchor, true);
            var body = new BuddyBody(clone, controller, animator, log);
            clone.SetActive(true);
            return body;
        }
        catch
        {
            Object.Destroy(clone);
            throw;
        }
    }

    internal void Follow(Vector3 target, float deltaTime)
    {
        bool walking = _follower.Step(target, deltaTime);
        if (_animator != null) _animator.SetBool(Walking, walking);
    }

    internal void Hold()
    {
        _follower.ClearRoute();
        if (_animator != null) _animator.SetBool(Walking, false);
    }

    internal void Release() => _runtime.Unregister(_controller);
}
