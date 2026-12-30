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
    private readonly GroundFollower _follower;
    private readonly Animator _animator;

    private BuddyBody(GameObject root, CharacterController controller, Animator animator, Action<string> log)
    {
        Root = root;
        _follower = new GroundFollower(controller, log);
        _animator = animator;
    }

    internal static BuddyBody Create(GameManager game, Vector3 position, Quaternion rotation, Action<string> log)
    {
        var prefab = GameInternals.PlayerPrefab(game);
        if (prefab == null) throw new InvalidOperationException("The player prefab is unavailable.");

        GameObject staging = new("Buddy Spawn");
        staging.SetActive(false);
        GameObject? clone = null;
        try
        {
            clone = Object.Instantiate(prefab.gameObject, staging.transform);
            clone.name = Name;
            clone.SetActive(false);

            Animator animator = GameInternals.ModelAnimator(clone.GetComponent<PlayerController>());
            foreach (MonoBehaviour component in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component != null) Object.DestroyImmediate(component);
            }
            foreach (Camera camera in clone.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
            foreach (Light light in clone.GetComponentsInChildren<Light>(true)) light.enabled = false;
            foreach (Rigidbody rigidbody in clone.GetComponentsInChildren<Rigidbody>(true))
            {
                rigidbody.isKinematic = true;
            }

            CharacterController controller = clone.GetComponent<CharacterController>();
            if (controller == null) throw new InvalidOperationException("Buddy has no character controller.");
            foreach (Collider collider in clone.GetComponentsInChildren<Collider>(true))
            {
                if (collider != controller) collider.enabled = false;
            }

            foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is not SkinnedMeshRenderer mesh) continue;
                mesh.gameObject.layer = 0;
                if (!mesh.gameObject.activeInHierarchy && mesh.transform.parent.gameObject.activeSelf)
                    mesh.gameObject.SetActive(true);
                mesh.enabled = mesh.name != "Avatar";
            }

            clone.transform.SetParent(game.WorldAnchor, false);
            clone.transform.SetPositionAndRotation(position, rotation);
            clone.SetActive(true);
            return new BuddyBody(clone, controller, animator, log);
        }
        catch
        {
            if (clone != null) Object.Destroy(clone);
            throw;
        }
        finally
        {
            Object.Destroy(staging);
        }
    }

    internal void Follow(Vector3 target, float deltaTime)
    {
        bool walking = _follower.Step(target, deltaTime);
        if (_animator != null) _animator.SetBool(Walking, walking);
    }
}
