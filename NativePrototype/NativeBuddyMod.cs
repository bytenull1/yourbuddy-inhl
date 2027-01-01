using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NPC.Core.NativePrototype;
using Space;
using UnityEngine;
using Object = UnityEngine.Object;

namespace YourBuddy.NativePrototype;

public sealed class NativeBuddyMod : GameMod
{
    private const string SidecarSuffix = ".buddy-native";
    private GameManager? _game;
    private Player? _player;
    private BuddyBody? _buddy;
    private bool _waiting;
    private bool _unrestored;

    public override void OnLoad()
    {
        Context.RegisterCommand("buddy_spawn", "buddy_spawn", "Spawn a Buddy who follows you.", Spawn);
        Context.RegisterCommand("buddy_wait", "buddy_wait", "Tell Buddy to wait.", _ => SetWaiting(true));
        Context.RegisterCommand("buddy_follow", "buddy_follow", "Tell Buddy to follow.", _ => SetWaiting(false));
    }

    public override void OnGameLoaded(GameManager game)
    {
        ClearBuddy();
        _game = game;
        _player = Object.FindAnyObjectByType<Player>();
        try
        {
            BuddyState? state = Context.HasSaveData ? Context.GetSaveData<BuddyState>() : ReadLegacySidecar(game);
            if (state is not { Present: true }) return;

            Transform anchor = game.WorldAnchor;
            if (state.StationId is uint stationId)
            {
                Transform? station = NativeNpcRuntime.Current?.StationAnchor(stationId);
                if (station == null) throw new IOException($"Buddy's saved station {stationId} is unavailable.");
                anchor = station;
            }
            Vector3 position = anchor.TransformPoint(new Vector3(state.X, state.Y, state.Z));
            Quaternion rotation = anchor.rotation *
                new Quaternion(state.RotationX, state.RotationY, state.RotationZ, state.RotationW);
            _buddy = BuddyBody.Create(game, position, rotation, Log, anchor);
            _waiting = state.Waiting;
            Log($"Restored Buddy at {position}.");
        }
        catch (Exception ex)
        {
            _unrestored = true;
            Context.LogError(ex);
        }
    }

    public override void OnUpdate()
    {
        if (_waiting || _buddy == null || _buddy.Root == null || _player == null) return;
        try
        {
            _buddy.Follow(_player.transform.position, Time.deltaTime);
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
            ClearBuddy();
        }
    }

    public override void OnSave()
    {
        if (_game == null || _unrestored) return;
        if (_buddy == null || _buddy.Root == null)
        {
            // An explicit absence takes precedence over any old sidecar for this save name.
            Context.SetSaveData(new BuddyState());
            return;
        }

        Transform body = _buddy.Root.transform;
        NativeNpcRuntime? runtime = NativeNpcRuntime.Current;
        uint? stationId = runtime?.StationIdFor(body);
        Transform? stationAnchor = stationId.HasValue ? runtime?.StationAnchor(stationId.Value) : null;
        Transform anchor = stationAnchor != null ? stationAnchor : _game.WorldAnchor;
        Vector3 point = anchor.InverseTransformPoint(body.position);
        Quaternion rotation = Quaternion.Inverse(anchor.rotation) * body.rotation;
        Context.SetSaveData(new BuddyState
        {
            Present = true,
            Waiting = _waiting,
            StationId = stationAnchor != null ? stationId : null,
            X = point.x,
            Y = point.y,
            Z = point.z,
            RotationX = rotation.x,
            RotationY = rotation.y,
            RotationZ = rotation.z,
            RotationW = rotation.w
        });
        Log($"Saved Buddy at {body.position}.");
    }

    public override void OnGameUnloaded()
    {
        ClearBuddy();
        _waiting = false;
        _unrestored = false;
        _player = null;
        _game = null;
    }

    public override void OnUnload() => OnGameUnloaded();

    private string Spawn(string[] args)
    {
        if (_game == null || _player == null) return "Load a game first.";
        if (_buddy != null && _buddy.Root != null) return "Buddy is already here.";

        try
        {
            Transform player = _player.transform;
            Vector3 behind = player.position - player.forward * 1.6f;
            if (!GroundFollower.TryFloor(player.position, out Vector3 playerFloor) ||
                !GroundFollower.TryFloor(behind, out Vector3 floor) || Math.Abs(floor.y - playerFloor.y) > 0.25f)
                return "Stand on a level floor with space behind you.";

            Vector3 position = floor + Vector3.up * (player.position.y - playerFloor.y);
            Vector3 facing = new(player.forward.x, 0f, player.forward.z);
            _buddy = BuddyBody.Create(_game, position, Quaternion.LookRotation(facing, Vector3.up), Log);
            _unrestored = false;
            Log($"Spawned Buddy at {position}.");
            return "Buddy spawned.";
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
            return "Buddy could not spawn. See the player log.";
        }
    }

    private string SetWaiting(bool waiting)
    {
        if (_buddy == null || _buddy.Root == null) return "Buddy is unavailable.";
        _waiting = waiting;
        if (waiting) _buddy.Hold();
        return waiting ? "Buddy is waiting." : "Buddy is following.";
    }

    private static BuddyState? ReadLegacySidecar(GameManager game)
    {
        SceneLoader scene = SceneLoader.Instance;
        string? name = scene == null ? null : scene.SaveData?.fileName;
        if (string.IsNullOrEmpty(name) || name != Path.GetFileName(name)) return null;
        string path = Path.Combine(SaveParser.SaveFilesPath, name + SidecarSuffix);
        if (File.Exists(path))
        {
            BuddyState? state = JsonConvert.DeserializeObject<BuddyState>(File.ReadAllText(path));
            if (state != null) state.Present = true;
            return state;
        }

        path = Path.Combine(SaveParser.SaveFilesPath, name + ".buddy");
        if (!File.Exists(path)) return null;
        JObject data = JObject.Parse(File.ReadAllText(path));
        JToken? saved = data["Buddies"] is JArray buddies
            ? buddies.Count == 1 ? buddies[0] : null
            : (bool?)data["Exists"] == true ? data : null;
        if (saved == null)
        {
            if (data["Buddies"] is JArray { Count: > 1 })
                throw new IOException("This native version can import one Buddy.");
            return null;
        }
        if ((bool?)saved["Alive"] != true || (bool?)saved["Outside"] == true ||
            !string.IsNullOrEmpty((string?)saved["SleepingCapsule"]) || ((uint?)saved["SuitId"] ?? 0) != 0)
            throw new IOException("The saved Buddy requires legacy life-state or equipment support.");
        if ((string?)saved["Owner"] is string owner && owner != "ship" && owner != "world")
            throw new IOException("The saved Buddy requires legacy station anchoring.");

        Vector3? ship = ReadPosition(saved["ShipLocalPosition"]);
        Vector3? world = ReadPosition(saved["WorldPosition"]);
        Vector3? local = ReadPosition(saved["OwnerLocalPosition"]);
        Vector3? feet = ((string?)saved["Owner"] == "world" && local.HasValue)
            ? game.WorldObjects.TransformPoint(local.Value)
            : ship.HasValue ? game.PlayerShip.transform.TransformPoint(ship.Value) : world;
        if (!feet.HasValue) throw new IOException("The saved Buddy has no valid position.");

        Quaternion rotation = Quaternion.identity;
        if (saved["Rotation"] is JArray { Count: 4 } pose)
            rotation = new Quaternion((float)pose[0], (float)pose[1], (float)pose[2], (float)pose[3]);

        Transform anchor = game.WorldAnchor;
        Vector3 point = anchor.InverseTransformPoint(feet.Value);
        Quaternion orientation = Quaternion.Inverse(anchor.rotation) * rotation;
        return new BuddyState
        {
            Present = true,
            X = point.x,
            Y = point.y,
            Z = point.z,
            RotationX = orientation.x,
            RotationY = orientation.y,
            RotationZ = orientation.z,
            RotationW = orientation.w
        };

        static Vector3? ReadPosition(JToken? token) => token is JArray { Count: 3 } point
            ? new Vector3((float)point[0], (float)point[1], (float)point[2])
            : null;
    }

    private void ClearBuddy()
    {
        _buddy?.Release();
        if (_buddy != null && _buddy.Root != null)
        {
            _buddy.Root.SetActive(false);
            Object.Destroy(_buddy.Root);
            Log("Removed Buddy.");
        }
        _buddy = null;
    }

    private void Log(string message) => Context.Log(message);

    private sealed class BuddyState
    {
        public bool Present { get; set; }
        public bool Waiting { get; set; }
        public uint? StationId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float RotationX { get; set; }
        public float RotationY { get; set; }
        public float RotationZ { get; set; }
        public float RotationW { get; set; } = 1f;
    }
}
