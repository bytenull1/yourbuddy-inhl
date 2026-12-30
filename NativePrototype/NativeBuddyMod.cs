using System;
using System.IO;
using Newtonsoft.Json;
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
    private bool _savingCurrentGame;

    public override void OnLoad()
    {
        Context.RegisterCommand("buddy_spawn", "buddy_spawn", "Spawn a Buddy who follows you.", Spawn);
        SaveParser.OnFileSaveInitiated.AddListener(ResetPendingSave);
        SaveParser.OnFileSaved.AddListener(SaveBuddy);
    }

    public override void OnGameLoaded(GameManager game)
    {
        ClearBuddy();
        _game = game;
        _player = Object.FindAnyObjectByType<Player>();
        try
        {
            string? path = SidecarPath();
            if (path == null || !File.Exists(path)) return;
            BuddyState? state = JsonConvert.DeserializeObject<BuddyState>(File.ReadAllText(path));
            if (state == null) return;

            Transform anchor = game.WorldAnchor;
            Vector3 position = anchor.TransformPoint(new Vector3(state.X, state.Y, state.Z));
            Quaternion rotation = anchor.rotation * new Quaternion(0f, state.RotationY, 0f, state.RotationW);
            _buddy = BuddyBody.Create(game, position, rotation, Log);
            Log($"Restored Buddy at {position}.");
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
        }
    }

    public override void OnUpdate()
    {
        if (_buddy == null || _buddy.Root == null || _player == null) return;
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

    public override void OnSave() => _savingCurrentGame = true;

    public override void OnGameUnloaded()
    {
        ClearBuddy();
        _player = null;
        _game = null;
        ResetPendingSave();
    }

    public override void OnUnload()
    {
        SaveParser.OnFileSaveInitiated.RemoveListener(ResetPendingSave);
        SaveParser.OnFileSaved.RemoveListener(SaveBuddy);
        OnGameUnloaded();
    }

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
            Log($"Spawned Buddy at {position}.");
            return "Buddy spawned.";
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
            return "Buddy could not spawn. See the player log.";
        }
    }

    private void ResetPendingSave() => _savingCurrentGame = false;

    private void SaveBuddy()
    {
        if (!_savingCurrentGame) return;
        ResetPendingSave();
        if (_game == null || _buddy == null || _buddy.Root == null) return;
        try
        {
            string? path = SidecarPath();
            if (path == null) return;
            Transform body = _buddy.Root.transform;
            Vector3 point = body.localPosition;
            Quaternion rotation = body.localRotation;
            BuddyState state = new()
            {
                X = point.x,
                Y = point.y,
                Z = point.z,
                RotationY = rotation.y,
                RotationW = rotation.w
            };
            File.WriteAllText(path, JsonConvert.SerializeObject(state));
            Log($"Saved Buddy at {body.position}.");
        }
        catch (Exception ex)
        {
            Context.LogError(ex);
        }
    }

    private static string? SidecarPath()
    {
        SceneLoader scene = SceneLoader.Instance;
        string? name = scene == null ? null : scene.SaveData?.fileName;
        return string.IsNullOrEmpty(name) || name != Path.GetFileName(name)
            ? null
            : Path.Combine(SaveParser.SaveFilesPath, name + SidecarSuffix);
    }

    private void ClearBuddy()
    {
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
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float RotationY { get; set; }
        public float RotationW { get; set; } = 1f;
    }
}
