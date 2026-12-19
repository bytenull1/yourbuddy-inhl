using System;
using System.Collections.Generic;
using UnityEngine;
using NPC.Core.Agents;
using NPC.Core.Navigation;
using Space.Enums;

// Engine boundaries for executing the production resource job without Unity.
namespace UnityEngine
{
    public readonly record struct EntityId(int Value);

    public class Component
    {
        public Transform transform = null!;
        public string name = "";
        public GameObject gameObject = new();
        public bool isActiveAndEnabled = true;
        public Dictionary<Type, object> Components = new();
        public T GetComponent<T>() => Components.TryGetValue(typeof(T), out var value) ? (T)value : default!;
        public T GetComponentInParent<T>() => GetComponent<T>();
        public bool TryGetComponent<T>(out T value) { value = GetComponent<T>(); return value is not null; }
        public EntityId GetEntityId() => new(GetHashCode());
        public List<Component> Children = [];
        public void GetComponentsInChildren<T>(bool inactive, List<T> into)
        {
            foreach (Component c in Children)
            {
                if (c is T t) into.Add(t);
            }
        }
    }
    public class Transform : Component
    {
        public Vector3 position, forward;
        public Transform() { transform = this; }
        public Vector3 TransformPoint(Vector3 v) => v + position;
        public Vector3 InverseTransformPoint(Vector3 v) => v - position;
    }
    public class GameObject { public bool activeInHierarchy = true; }
    public struct Vector3(float x, float y, float z)
    {
        public float x = x, y = y, z = z;
        public float sqrMagnitude => x * x + y * y + z * z;
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 zero => new();
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }
    public static class Time { public static float time; public static int frameCount; }
    public static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static int CeilToInt(float x) => (int)MathF.Ceiling(x);
        public static float Cos(float x) => MathF.Cos(x);
        public static float Sin(float x) => MathF.Sin(x);
    }
    public struct Bounds
    {
        public Vector3 center, size, extents;
        public bool Contains(Vector3 p) =>
            MathF.Abs(p.x - center.x) <= extents.x && MathF.Abs(p.y - center.y) <= extents.y && MathF.Abs(p.z - center.z) <= extents.z;
    }
    public class BoxCollider : Component { public Bounds bounds; }
    public struct RaycastHit { public BoxCollider collider; public Vector3 point; }
}
namespace Space { }
namespace Space.Enums { public enum ResourceType { Oxygen, Fuel, Energy } }
public class Grabbable : Component
{
    public bool IsGrabbed, restrictGrab;
    public int BuyPrice = 50;
    public Transform? Parent;
    public int Saves;
    public void SetParentRoom(Room room) { Parent = room.ContentParent; }
    public void SavePosition() { Saves++; }
}
public class ResourceContainer : Component
{
    public object? Data = new();
    public ResourceType Type;
    public int Value = 10, LoadingSpeed = 1;
}
public class RefillController : Component
{
    public bool Initialized = true, Loading;
    public ResourceContainer? Current;
    public ItemDetector? Slot;
    public int Ejections;
    public void TryTakeOut() { Ejections++; Current = null; Loading = false; }
    public void SwitchLoading() { Loading = !Loading; }
}
public class Gate : Component { }
public class Airlock : Component { }
public class ItemDetector : Component { public HashSet<Grabbable> Items = []; }
public class Room : Component { public Transform ContentParent = new(); public bool ContentEnabled = true; }
public class Shop : Component { public Grabbable[]? Items; public Transform? Outlet; public ResourceContainer? Sells; }
public class Player { public Wallet CashSystem = new(); public Control Controller = new(); }
public class Wallet { public int Cash = 1000; }
public class Control { public bool IsControlling; }
public class Reserve
{
    public int Capacity = 100, Value = 100, Calls, LastAmount;
    public bool Accept = true;
    public bool Reduce(int amount) { Calls++; LastAmount = amount; if (Accept) Value -= amount; return Accept; }
}
public class OxygenManager : Reserve { public int RemainingOxygen => Value; public bool TryReduceOxygen(int n) => Reduce(n); }
public class FuelManager : Reserve { public int Fuel => Value; public bool TryConsumeFuel(int n) => Reduce(n); }
public class EnergyManager : Reserve { public int Energy => Value; public bool TryReduceEnergy(int n) => Reduce(n); }
public class SpaceShip
{
    public RefillController? RefillController;
    public OxygenManager OxygenManager = new();
    public FuelManager FuelManager = new();
    public EnergyManager EnergyManager = new();
    public Pilot Autopilot = new();
}
public class Pilot { public string DockedStation = "station"; }
public class GameManager { public static GameManager Instance = new(); public SpaceShip? PlayerShip; }
namespace NPC.Core
{
    public static class SceneScan
    {
        public static class Snapshot<T> { public static T[] Items = []; }
        public static T[] ThisFrame<T>() => Snapshot<T>.Items;
    }
    public static class NpcRegistry
    {
        public struct ActingScope : IDisposable { public void Dispose() { } }
        public static ActingScope Acting(NpcAgent? a) => new();
    }
}
namespace NPC.Core.World
{
    public static class NpcVessels
    {
        public static Dictionary<Transform, string> Owners = new();
        public static string OwnerOfTransform(Transform t) => Owners.TryGetValue(t, out string? o) ? o : NavGraph.ShipOwner;
    }
    public static class NpcPlayer { public static Player? Pilot; }
}
namespace NPC.Core.Navigation
{
    public struct NavPath(Vector3[]? points)
    {
        public int Count => points?.Length ?? 0;
        public Vector3 this[int i] => points![i]; // Indexed below Count only.
    }
    public static class NavGraph { public const string ShipOwner = "ship"; }
    public static class NavProbe { public static bool WalkLos(Vector3 a, Vector3 b, float c) => true; }
}
namespace NPC.Core.Agents
{
    public class NpcAgent { }
    public class NpcHands
    {
        public Grabbable? Item;
        public Vector3 Extents;
        public Vector3? Placed;
        public void PutDown(Vector3 p, Vector3 r) { Item = null; Placed = p; }
        public void Release() { Item = null; }
        public bool PickUp(Grabbable item) { Item = item; return true; }
        public void ReachTo(Vector3 p) { }
        // Measured items, by GameObject; others have no collider.
        public static Dictionary<GameObject, Bounds> Measured = new();
        public static bool ColliderBounds(GameObject o, out Bounds b) => Measured.TryGetValue(o, out b);
    }
}
namespace YourBuddy
{
    internal class IErrandBody
    {
        public Transform Transform = new();
        public NpcHands Hands = new();
        public bool IsOutside;
        public ErrandLeg? Leg;
        public bool OnRoute => Leg != null;
        public bool Aboard = true;
        public bool IsAboardPlayerShip() => Aboard;
        public bool TakenByAnother(Transform t) => false;
        // Rooms whose content LoadRoomOf switches on.
        public List<Room> Rooms = [];
        public void LoadRoomOf(Transform t)
        {
            foreach (Room room in Rooms)
            {
                if (room.ContentParent == t) room.ContentEnabled = true;
            }
        }
        public void StandFacing(Vector3 p) { }
        public bool Near = true;
        // Per leg, when set: in reach, the plan's failure, and its route.
        public Func<ErrandLeg, bool>? NearAt;
        public Func<ErrandLeg, string?>? FailAt;
        public Func<ErrandLeg, Vector3[]>? RouteAt;
        public int Plans, PlannedFrame = -1;
        public bool InReach(ErrandLeg leg) => NearAt != null ? NearAt(leg) : Near;
        public bool PlannedThisFrame => PlannedFrame == Time.frameCount;
        public string? PlanReach(ErrandLeg leg, out NavPath p)
        {
            Plans++;
            PlannedFrame = Time.frameCount;
            p = new(RouteAt?.Invoke(leg));
            return FailAt?.Invoke(leg);
        }
        public void Walk(ErrandLeg leg, NavPath? p) { Leg = leg; }
        public void FinishRoute() { var old = Leg; Leg = null; old?.End(); }
        public bool StepIntoReach(ErrandLeg leg, out Vector3 move, out bool wantMove) { move = new(); wantMove = false; return true; }
    }
    internal abstract class ErrandLeg(Vector3 point, Transform own)
    {
        public Vector3 TargetPoint = point, Node, StandPoint;
        public Transform Own = own;
        public abstract string Name { get; }
        public virtual float ReachBelow => 0;
        public virtual bool StandAllowed(Vector3 point) => true;
        public virtual bool Waits => false;
        public abstract Vector3 Approach(out bool move);
        public abstract string Describe();
        public virtual void Defer(float seconds) { }
        public virtual bool Recover(string why) => false;
        public virtual void End() { }
        public virtual bool Holds(Transform t) => t == Own;
    }
    internal class SkipList { public static HashSet<Transform> Skipped = []; public void Prune() { } public bool Has(Transform t) => Skipped.Contains(t); public void Skip(Transform t, float duration) => Skipped.Add(t); }
    internal abstract class Errand(IErrandBody body)
    {
        protected IErrandBody Body = body;
        protected SkipList Skips = new();
        protected Vector3 Here => Body.Transform.position;
        public float DueAt;
        protected string? Last;
        public abstract bool Enabled { get; }
        public abstract float Interval { get; }
        public abstract float RetryDelay { get; }
        protected abstract float SkipSeconds { get; }
        protected abstract string Command { get; }
        protected abstract string Topic { get; }
        public abstract int Count(out float nearest);
        public abstract bool TryStart(out string report);
        public virtual string Describe() => "scheduled";
        public virtual bool Resuming => false;
        protected virtual string? WhyIdle => null;
        protected bool MayPlanNow => !Body.PlannedThisFrame;
        protected enum SetOffResult { InReach, Walking, NoPlan, NoPlansLeft, Later }
        protected SetOffResult SetOff<T>(T leg, Action<T, NavPath?> begin, ref int plans, int max, ref string? failure, bool onePlanPerFrame = false, bool skipOnFailure = true) where T : ErrandLeg
        {
            if (Body.InReach(leg)) { begin(leg, null); return SetOffResult.InReach; }
            if (onePlanPerFrame && !MayPlanNow) return SetOffResult.Later;
            failure = Body.PlanReach(leg, out NavPath plan);
            if (failure != null)
            {
                if (skipOnFailure) Skips.Skip(leg.Own, SkipSeconds);
                return SetOffResult.NoPlan;
            }
            begin(leg, plan);
            return SetOffResult.Walking;
        }
        protected void Begin(ErrandLeg leg, NavPath? p, float delay, string report) => Body.Walk(leg, p);
        public void Defer(Transform t, float s) { }
    }
    internal static class ResourceDuty
    {
        internal static ResourceDutySettings Settings = new();
        internal static ResourceErrand? Owner;
        internal static string Status = "waiting";
        internal static bool Enabled => !Settings.Paused && (Settings.Oxygen.Enabled || Settings.Fuel.Enabled || Settings.Energy.Enabled);
        internal static void Report(string t, string subject = "") { Status = t; }
        internal static void Trace(string t, string subject) { }
    }
    internal static class Items
    {
        internal static bool Loadable(Component c) => c.isActiveAndEnabled;
        internal static float FlatDistanceSq(Vector3 a, Vector3 b) => (a - b).sqrMagnitude;
        internal static Func<Grabbable, string?> Blocker = item => null;
        internal static string? TakeBlocker(Grabbable item, Grabbable? held) => Blocker(item);
        internal static Vector3 ItemTop(Grabbable item) => item.transform.position;
    }
    internal static class GameInternals
    {
        internal static class ResourceAccess
        {
            internal static ItemDetector? Slot(RefillController c) => c.Slot;
            internal static ResourceContainer? Current(RefillController c) => c.Current;
            internal static bool IsLoading(RefillController c) => c.Loading;
        }
        internal static class ShopAccess
        {
            internal static Grabbable[]? Stock(Shop s) => s.Items;
            internal static Transform? Outlet(Shop s) => s.Outlet;
            internal static void Buy(Shop s, int n, Player p)
            {
                if (s.Sells == null || s.Items == null) return;
                p.CashSystem.Cash -= s.Items[n].BuyPrice;
                NPC.Core.SceneScan.Snapshot<ResourceContainer>.Items = [.. NPC.Core.SceneScan.Snapshot<ResourceContainer>.Items, s.Sells];
            }
        }
    }
    internal static class ResourceScan
    {
        internal static Shop[] Shops() => NPC.Core.SceneScan.ThisFrame<Shop>();
        internal static List<ResourceContainer> Cells() => [.. NPC.Core.SceneScan.ThisFrame<ResourceContainer>()];
    }
    internal static partial class ResourceStorage
    {
        internal static string LastBlocker = "blocked";
        internal static Vector3 Clearance(Vector3 size) => size;
        // No storage unless a check sets spots, a floor under them and clearance.
        internal static List<Vector3> Spots = [];
        internal static Func<Vector3, BoxCollider?> Floor = p => null;
        internal static bool IsClear;
        // Per point, when set; the last clearance asked and the item it ignores.
        internal static Func<Vector3, Transform?, bool>? ClearAt;
        internal static Vector3 LastHalf;
        internal static Transform? LastIgnored;
        internal static int Scans, Probes = int.MaxValue;
        internal static void Candidates(Vector3 p, List<Vector3> result) { Scans++; result.Clear(); result.AddRange(Spots); }
        internal static bool MayProbe() => Probes-- > 0;
        internal static bool FindFloor(Vector3 p, out RaycastHit hit, bool shipOnly = true)
        {
            BoxCollider? floor = Floor(p);
            hit = floor != null ? new RaycastHit { collider = floor, point = p } : new();
            return floor != null;
        }
        internal static bool Clear(Vector3 p, Vector3 half, Transform? item, bool shipOnly = true)
        {
            LastHalf = half;
            LastIgnored = item;
            return ClearAt != null ? ClearAt(p, item) : IsClear;
        }
    }
    internal static class YourBuddyPlugin { internal static Logger Log = new(); internal static Setting ConfigAutonomy = new(); }
    internal class Logger { internal void LogInfo(string t) { } internal void LogWarning(string t) { } }
    internal class Setting { internal bool Value = true; }
}
