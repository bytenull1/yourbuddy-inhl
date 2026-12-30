using System;
using NPC.Core.NativePrototype;
using Space;
using UnityEngine;
using Object = UnityEngine.Object;

namespace YourBuddy.NativePrototype;

public sealed class NativeBuddyMod : GameMod
{
    private const float GateSearchRadius = 6f;
    private DoorwayWalk? _walk;

    public override void OnLoad()
    {
        Context.RegisterCommand("buddy_probe_door", "buddy_probe_door",
            "Walk a test body through the nearest open gate.", WalkThroughDoor);
    }

    public override void OnUpdate()
    {
        if (_walk == null) return;
        string? result = _walk.Step(Time.deltaTime);
        if (result == null) return;

        StopWalk();
        Context.Log(result);
    }

    public override void OnGameUnloaded() => StopWalk();

    public override void OnUnload() => StopWalk();

    private string WalkThroughDoor(string[] args)
    {
        if (GameManager.Instance == null) return "Load a game first.";
        Player player = Object.FindAnyObjectByType<Player>();
        if (player == null) return "No player body is available.";

        Vector3 origin = player.transform.position;
        Gate? nearest = null;
        float nearestDistance = GateSearchRadius * GateSearchRadius;
        foreach (Gate gate in Object.FindObjectsByType<Gate>())
        {
            if (!gate.FullyOpened) continue;
            float distance = (gate.transform.position - origin).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearest = gate;
            nearestDistance = distance;
        }

        if (nearest == null) return $"Stand within {GateSearchRadius:F0} m of a fully open gate.";
        StopWalk();
        try
        {
            _walk = DoorwayWalk.TryStart(nearest, origin, out string reason);
            return _walk == null ? reason : $"Walking through {nearest.name}.";
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
            return "The doorway test could not start. See the player log.";
        }
    }

    private void StopWalk()
    {
        _walk?.Dispose();
        _walk = null;
    }
}
