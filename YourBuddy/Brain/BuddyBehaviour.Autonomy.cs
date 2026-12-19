using System.Collections.Generic;
using System.Globalization;
using NPC.Core.World;
using NPC.Core;
using NPC.Core.Agents;
using NPC.Core.Navigation;
using Space;
using UnityEngine;

namespace YourBuddy
{
    using NavGraph = global::NPC.Core.Navigation.NavGraph;

    /// <summary>
    /// Orders and independent decisions. What the player told the buddy is kept apart from what
    /// it is doing, and the decider acts when no order holds. docs/behaviour.md
    /// </summary>
    public sealed partial class BuddyBehaviour
    {
        private float orderedAt = 0f;
        private float decideTraceAt = 0f;
        /// <summary>
        /// The mode the decider has watched uninterrupted since boutEnteredAt; null after standing down.
        /// </summary>
        private BuddyMode? boutMode = null;
        private const float DecideInterval = 3f;

        /// <summary>
        /// Following this long, counted from catching up with the player, and it goes off to wander.
        /// </summary>
        private const float FollowBoutMin = 20f;
        private const float FollowBoutMax = 45f;
        /// <summary>
        /// Wandering this long, however far it has gone, and it comes back to follow.
        /// </summary>
        private const float WanderBoutMin = 40f;
        private const float WanderBoutMax = 90f;
        private const int ShipBoutReferenceRooms = 8;
        private const float ShipBoutMinScale = 0.25f;

        // Orders, given only through BuddyCommands

        /// <summary>
        /// Records an order and carries it out, or keeps it for when a flee is over.
        /// True when it took effect now. docs/invariants.md#fear-owns-the-buddy
        /// </summary>
        public bool ApplyOrder(BuddyMode order)
        {
            if (IsDead) return false;

            LeaveAnOrderedHide(OrderName(order));
            EndAnomalyForOrder(OrderName(order));
            orderedMode = order;
            orderedAt = Time.time;
            if (order == BuddyMode.Wander) orderedSide = null;

            if (mode == BuddyMode.Flee)
            {
                modeBeforeFlee = order;
                return false;
            }
            SetMode(order);
            return true;
        }

        /// <summary>
        /// A goto order, with the plan to walk now and the goal to plan for again after a flee.
        /// </summary>
        public bool ApplyRouteOrder(NavPath plan, Vector3 goal)
        {
            if (IsDead) return false;

            LeaveAnOrderedHide("Goto");
            EndAnomalyForOrder("Goto");
            orderedMode = BuddyMode.Route;
            orderedAt = Time.time;
            routeGoal = goal;
            DropReachTask();
            if (mode == BuddyMode.Flee)
            {
                modeBeforeFlee = BuddyMode.Route;
                return false;
            }
            StartRoute(plan, goal);
            return true;
        }

        /// <summary>
        /// A hide the player asked for ends when they ask for something else. A hide a flee started
        /// does not. docs/invariants.md#fear-owns-the-buddy
        /// </summary>
        private void LeaveAnOrderedHide(string order)
        {
            if (Hiding && !hideFromFear) ForceLeaveHidingSpot("you told me to " + order);
        }

        /// <summary>
        /// "Decide for yourself" clears the order and decides at the next chance.
        /// </summary>
        public void RevokeOrder()
        {
            // An ordered hide waits for an order, and this is one. Nothing else would ever end it.
            LeaveAnOrderedHide("decide for myself");
            EndAnomalyForOrder("decide for myself");
            if (orderedMode.HasValue)
            {
                YourBuddyPlugin.Log.LogInfo("[mind] Order '" + OrderName(orderedMode.Value) + "' revoked - deciding for myself");
            }
            orderedMode = null;
            decideAt = 0f;
        }

        /// <summary>
        /// True while an order holds, which is what keeps the decider out.
        /// </summary>
        private bool OrderInForce
        {
            get
            {
                if (!orderedMode.HasValue) return false;

                if (YourBuddyPlugin.ConfigOrderPersistence.Value == OrderPersistence.UntilRevoked) return true;

                return GotoUnderway || Time.time - orderedAt < OrderExpiry;
            }
        }

        /// <summary>
        /// A goto runs to completion under either policy, a flee in the middle of it included.
        /// </summary>
        private bool GotoUnderway =>
            orderedMode == BuddyMode.Route &&
            (mode == BuddyMode.Route || (mode == BuddyMode.Flee && modeBeforeFlee == BuddyMode.Route));

        private static float OrderExpiry => Mathf.Max(5f, YourBuddyPlugin.ConfigOrderExpirySeconds.Value);

        /// <summary>
        /// The player never said "route", they said goto.
        /// </summary>
        private static string OrderName(BuddyMode order) => order == BuddyMode.Route ? "Goto" : order.ToString();

        /// <summary>
        /// For the HUD.
        /// </summary>
        private string DescribeOrders()
        {
            bool autonomy = YourBuddyPlugin.ConfigAutonomy.Value;
            if (!orderedMode.HasValue) return autonomy ? "none - deciding for itself" : "none (autonomy off)";

            string order = OrderName(orderedMode.Value);
            if (GotoUnderway) return order + ", until it arrives";

            if (!autonomy || YourBuddyPlugin.ConfigOrderPersistence.Value == OrderPersistence.UntilRevoked)
            {
                return order + ", until revoked";
            }
            return order + ", " + Mathf.Max(0f, OrderExpiry - (Time.time - orderedAt)).ToString("0", CultureInfo.CurrentCulture) + "s left";
        }

        // The decider

        /// <summary>
        /// Phase 3 of SlowUpdate, throttled to DecideInterval. docs/behaviour.md
        /// </summary>
        private void UpdateAutonomy(Player player)
        {
            if (IsDead || player == null || player.Controller == null) return;

            if (!YourBuddyPlugin.ConfigAutonomy.Value) return;

            ExpireOrder();
            if (!suit.Suited && lifeSupport.AirIsDangerous()) resources.Cancel("the air needs attention");
            if (TrySaveOwnLife()) return;
            if (ResumeChoice(player)) return;
            if (Time.time < decideAt) return;

            decideAt = Time.time + DecideInterval;

            string? standDown = StandDownReason(player);
            // Deadly air outranks an order. docs/invariants.md#survival-outranks-an-order
            if (standDown != null && OrderInForce && StandDownReason(player, ignoreOrder: true) == null &&
                TrySurvival())
            {
                return;
            }
            if (standDown != null)
            {
                boutMode = null;
                urgeReport = "standing down - " + standDown;
                TraceDecider("standing down: " + standDown);
                return;
            }
            // Everything it might want, weighed against everything else. docs/behaviour.md §3
            ChooseAndAct(player);
        }

        /// <summary>
        /// Starts a bout, with a fresh random length, whenever the decider finds a mode it was not watching.
        /// </summary>
        private void TrackBout()
        {
            if (boutMode == mode) return;

            boutMode = mode;
            boutEnteredAt = Time.time;
            bool wander = mode == BuddyMode.Wander;
            boutSince = wander ? Time.time : -1f;
            boutLength = wander
                ? RollWanderBout(
                    wanderOwner ?? NavGraph.NearestActiveNodeOwner(transform.position, DecideNodeOwnerRadius), out _)
                : Random.Range(FollowBoutMin, FollowBoutMax);
        }

        /// <summary>
        /// Wander bout bounds: the ship scales with its enabled rooms, stations and other owners keep full length.
        /// </summary>
        internal static (float Min, float Max) WanderBoutRange(string? owner, int shipRoomCount)
        {
            if (owner != NavGraph.ShipOwner || shipRoomCount <= 0) return (WanderBoutMin, WanderBoutMax);

            float scale = Mathf.Clamp((float)shipRoomCount / ShipBoutReferenceRooms, ShipBoutMinScale, 1f);
            return (WanderBoutMin * scale, WanderBoutMax * scale);
        }

        private static float RollWanderBout(string? owner, out int shipRooms)
        {
            shipRooms = owner == NavGraph.ShipOwner ? ShipRoomCount() : 0;
            (float min, float max) = WanderBoutRange(owner, shipRooms);
            return Random.Range(min, max);
        }

        private static int ShipRoomCount()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.PlayerShip == null || gm.PlayerShip.RoomsParent == null) return 0;

            Transform rooms = gm.PlayerShip.RoomsParent;
            int count = 0;
            for (int i = 0; i < rooms.childCount; i++)
            {
                if (rooms.GetChild(i).TryGetComponent(out CustomRoom room) && room.Enabled) count++;
            }
            return count;
        }

        /// <summary>
        /// Why the decider leaves the buddy alone this round, or null when it may decide.
        /// </summary>
        private string? StandDownReason(Player player, bool ignoreOrder = false)
        {
            if (!ignoreOrder && OrderInForce) return "order '" + OrderName(orderedMode.GetValueOrDefault()) + "' in force";

            if (agent.IsBeingCaught) return "being caught";

            if (InDialog) return "being talked to";

            if (Hiding) return hideState + " " + hideName;

            // Blood is only a look. It goes about its day with it until it runs off to get clean. docs/anomalies.md#bloody
            if (anomaly.HasValue && (!AnomalyInBackground || (anomaly == AnomalyKind.Bloody && anomalyStep > 0)))
            {
                return "acting out " + Anomalies.Info(anomaly.Value).Name;
            }
            // docs/invariants.md#fear-owns-the-buddy
            if (fearState != FearState.Calm || mode == BuddyMode.Flee) return "fear is " + fearState;

            if (mode == BuddyMode.Route) return DescribeReachTask() is { } task ? task : "walking a route";
            if (Lingering) return "looking around where you sent it";
            // Follow already waits inside for a spacewalk, so there is nothing to choose. Once
            // outside, ScoreUrges still chooses between following and wandering.
            if (!agent.IsOutside && NpcAgent.IsPlayerInSpace(player)) return "the player is outside";

            return null;
        }

        private float lifeCheckAt;

        /// <summary>
        /// The air is killing the buddy now (NpcAgent.LifeInDanger). Drop any order, errand or terminal
        /// walk (the air would come back too slowly) and put a spare suit on. Checked every second, not
        /// every DecideInterval, since the death counter runs out in about six ticks.
        /// docs/invariants.md#survival-outranks-an-order
        /// </summary>
        private bool TrySaveOwnLife()
        {
            if (Time.time < lifeCheckAt) return false;

            lifeCheckAt = Time.time + 1f;
            if (!agent.LifeInDanger || suit.Suited || suit.RunActive) return false;
            // Fear owns a flee; a catch or a closet holds the body.
            if (agent.IsBeingCaught || mode == BuddyMode.Flee || Hiding || fearState != FearState.Calm) return false;
            if (!suit.SpareSuitAvailable()) return false;

            string? dropping = DescribeReachTask();
            if (mode == BuddyMode.Route) FinishRoute();
            if (!suit.TryStartSurvivalSuitUp()) return false;

            YourBuddyPlugin.Log.LogWarning("[suit] " + Name + " is suffocating - suiting up now" +
                                           (dropping != null ? " (dropped: " + dropping + ")" : ""));
            decideAt = Time.time + DecideInterval;
            return true;
        }

        /// <summary>
        /// The air aboard turned deadly during an order. Switch a terminal on, or put a spare suit on
        /// when none can be tried; these are the two urges the decider weighs first. The order resumes
        /// when the task ends (ModeAfterTask). True when one started.
        /// </summary>
        private bool TrySurvival()
        {
            if (!lifeSupport.AirIsDangerous()) return false;

            string order = OrderName(orderedMode.GetValueOrDefault());
            // Already dying, so only the suit is fast enough (TrySaveOwnLife runs first).
            if (!agent.LifeInDanger && lifeSupport.TryStart())
            {
                YourBuddyPlugin.Log.LogInfo("[mind] The air aboard is dangerous - fixing it before order '" + order + "'");
                return true;
            }
            if (!suit.Suited && suit.TryStartSurvivalSuitUp())
            {
                YourBuddyPlugin.Log.LogInfo("[mind] The air aboard is dangerous - suiting up before order '" + order + "'");
                return true;
            }
            return false;
        }

        /// <summary>
        /// `nodeOwner` is the graph owner an autonomous Wander stays on.
        /// </summary>
        private void Decide(BuddyMode next, string why, string? nodeOwner = null)
        {
            SetMode(next);
            if (next == BuddyMode.Wander) wanderOwner = nodeOwner;
            TrackBout();

            YourBuddyPlugin.Log.LogInfo("[mind] Decided: " + next + " - " + why +
                                        (nodeOwner != null ? ", on '" + nodeOwner + "'" : ""));
        }

        /// <summary>
        /// Expires policy only, and never a goto underway.
        /// </summary>
        private void ExpireOrder()
        {
            if (!orderedMode.HasValue || OrderInForce) return;

            YourBuddyPlugin.Log.LogInfo(
                $"[mind] Order '{OrderName(orderedMode.Value)}' expired after {OrderExpiry:0}s - deciding for myself again");
            orderedMode = null;
            decideAt = 0f;
        }

        /// <summary>
        /// Why the decider waits, or the bout it is timing and when it looks next. For the HUD and buddy_dev mind.
        /// </summary>
        private string DescribeMind()
        {
            if (!YourBuddyPlugin.ConfigAutonomy.Value) return "autonomy off";

            Player? player = NpcPlayer.Pilot;
            if (player == null || player.Controller == null) return "no player";

            string? standDown = StandDownReason(player);
            if (standDown != null) return "standing down - " + standDown;

            float now = Time.time;
            string next = $"; next look in {Mathf.Max(0f, decideAt - now):0}s";
            if (boutMode != mode) return mode + ", no bout started yet" + next;

            if (mode == BuddyMode.Wander) return $"Wander {now - boutSince:0}s of {boutLength:0}, Follow weighed from {boutLength * BoutReadyFrom:0}s" + next;

            if (mode != BuddyMode.Follow) return mode + " left over from an order, then Follow" + next;

            return boutSince < 0f
                ? $"Follow, catching up {now - boutEnteredAt:0}s of {DecideCatchUpSeconds:0}, then {boutLength:0}s" + next
                : $"Follow {now - boutSince:0}s of {boutLength:0}, Wander weighed from {boutLength * BoutReadyFrom:0}s" + next;
        }

        /// <summary>
        /// The [mind] lines, shared by the HUD and buddy_dev mind. Test commands: buddy_dev bout, buddy_order terminal, buddy_order snack, buddy_order tidy, buddy_order sell, buddy_order play, buddy_order fetchsuit.
        /// </summary>
        internal string DescribeTimers() =>
            AppendErrands(new System.Text.StringBuilder("Mind: ").Append(DescribeMind()).Append("\nWhy: ").Append(DescribeUrges()))
                .Append("\nAnomalies: ").Append(AnomalyDirector.Describe()).ToString();

        /// <summary>
        /// The HUD's Mind and Why lines, minus what the Mode and Orders lines already say. A stand-down
        /// for the task in Mode's brackets or for the order in force is left out. So is the Why line
        /// while the decider stands down, since it would only copy the reason. Null when there is
        /// nothing to add.
        /// </summary>
        private string? DescribeHudMind()
        {
            string mind = DescribeMind();
            const string standingDown = "standing down - ";
            if (mind.StartsWith(standingDown, System.StringComparison.Ordinal))
            {
                string reason = mind[standingDown.Length..];
                bool shownElsewhere = reason == DescribeReachTask() || reason.StartsWith("order '", System.StringComparison.Ordinal);
                return shownElsewhere ? null : "Mind: " + mind;
            }
            return "Mind: " + mind + (urgeReport.Length > 0 && !urgeReport.StartsWith(standingDown, System.StringComparison.Ordinal) ? "\nWhy: " + urgeReport : "");
        }

        /// <summary>
        /// buddy_dev bout. Ends the timed bout now, so the decider's next look switches Follow and Wander.
        /// </summary>
        internal string EndBoutNow()
        {
            if (!YourBuddyPlugin.ConfigAutonomy.Value) return "Autonomy is off - 'buddy_order auto on' first";

            Player? player = NpcPlayer.Pilot;
            if (player == null || player.Controller == null) return "No player";

            string? standDown = StandDownReason(player);
            if (standDown != null) return "The buddy is not deciding for itself now: " + standDown;

            TrackBout();
            // Catching up is skipped too.
            boutSince = Time.time - boutLength;
            decideAt = 0f;
            if (mode == BuddyMode.Wander) return "Wander over - coming back to you weighs full at its next look";

            if (mode != BuddyMode.Follow) return "It comes back to you at its next look";

            return NavGraph.NearestActiveNodeOwner(transform.position, DecideNodeOwnerRadius) != null
                ? "Follow over - wandering off weighs full at its next look, unless an errand outweighs it"
                : $"Follow over, but no nav node is within {DecideNodeOwnerRadius:0}m to wander on - it keeps following";
        }

        /// <summary>
        /// The reason a decision was not made, throttled. docs/logging.md §4
        /// </summary>
        private void TraceDecider(string line)
        {
            if (NpcLog.Level < 2 || Time.time < decideTraceAt) return;

            decideTraceAt = Time.time + 15f;
            YourBuddyPlugin.Log.LogInfo("[mind] Decider " + line);
        }

        /// <summary>
        /// Why a command cannot start a task now, or null. `whileAlert` is for hiding, the one thing
        /// worth asking for with the Breathless about; a flee still owns the buddy either way.
        /// `preemptErrand` lets a command take the buddy off a job it is already doing
        /// (docs/invariants.md#a-command-outranks-an-errand). Outside only the airlock orders
        /// (`outsideOk`) run, since every job is inside. docs/eva.md
        /// </summary>
        private string? BusyForCommand(bool whileAlert = false, bool preemptErrand = false, bool outsideOk = false)
        {
            string? busy = BusyForCommandBeforeAnomaly(whileAlert, preemptErrand, outsideOk);
            // A task given now ends what it was acting out, as an order does. docs/anomalies.md
            if (busy == null && !AnomalyInBackground) EndAnomaly("you gave me something to do");

            return busy;
        }

        private string? BusyForCommandBeforeAnomaly(bool whileAlert, bool preemptErrand, bool outsideOk)
        {
            if (IsDead) return Name + " is dead";

            if (IgnoresYou) return Name + " does not answer";

            if (Asleep || !gameObject.activeInHierarchy) return Name + " is not awake here";

            if (!outsideOk && agent.IsOutside) return Name + " is outside - that waits until it is back in";

            if (agent.IsBeingCaught || mode == BuddyMode.Flee) return Name + " is already fleeing the Breathless";

            if (!whileAlert && fearState != FearState.Calm) return Name + " is too scared for that";

            if (reachTask != null && !preemptErrand) return Name + " is busy " + DescribeReachTask();

            // A goto is the player's standing order, not the buddy's choice, so it is not an errand.
            return GotoUnderway ? Name + " is walking to a node you sent it to" : null;
        }

        // An ordered wander's side: one owner for a bout, then a side drawn afresh. docs/behaviour.md#which-owner-a-wander-stays-on
        private string? orderedSide = null;
        private float orderedSideUntil = 0f;
        private float orderedSideCheckAt = 0f;
        private readonly List<string> orderedIndoorOwners = [];

        /// <summary>
        /// The owner a wander picks its goals on. An autonomous one keeps the owner it was chosen on.
        /// An ordered one starts on the side it stands on, then every wander bout draws a side.
        /// </summary>
        private string? WanderOwnerNow()
        {
            if (orderedMode != BuddyMode.Wander) return wanderOwner;

            // Outside, the outdoor nodes are the only choice. docs/eva.md
            if (agent.IsOutside) return null;

            if (orderedSide != null && Time.time < orderedSideUntil)
            {
                // A side can go away (undocked); checked now and then, not every frame.
                if (Time.time < orderedSideCheckAt) return orderedSide;

                orderedSideCheckAt = Time.time + 2f;
                NavGraph.CollectActiveIndoorOwners(orderedIndoorOwners);
                if (orderedIndoorOwners.Contains(orderedSide)) return orderedSide;
            }

            string? previous = orderedSide;
            orderedSide = previous == null
                ? NavGraph.NearestActiveNodeOwner(transform.position, DecideNodeOwnerRadius)
                : RandomIndoorOwner();
            int shipRooms;
            orderedSideUntil = Time.time + RollWanderBout(orderedSide, out shipRooms);
            YourBuddyPlugin.Log.LogInfo(orderedSide == null
                ? "[mind] Ordered wander: no owner found, any node will do"
                : $"[mind] Ordered wander on '{orderedSide}' for {orderedSideUntil - Time.time:0}s" +
                  (previous != null && previous != orderedSide ? $", crossing over from '{previous}'" : "") +
                  (orderedSide == NavGraph.ShipOwner && shipRooms > 0
                      ? $" ({shipRooms} ship {(shipRooms == 1 ? "room" : "rooms")})" : ""));
            return orderedSide;
        }

        private string? RandomIndoorOwner()
        {
            NavGraph.CollectActiveIndoorOwners(orderedIndoorOwners);
            return orderedIndoorOwners.Count > 0
                ? orderedIndoorOwners[Random.Range(0, orderedIndoorOwners.Count)] : null;
        }

        // The docked station's docking corridor, by room name; looked up once per station.
        private System.Predicate<Vector3> inDockCorridor = null!; // set in Awake
        private System.Predicate<Vector3> nearMonsterOrCorridor = null!; // set in Awake
        private string? corridorStation = null;
        private string? corridorRoom = null;
        private float corridorTraceAt = 0f;

        /// <summary>
        /// What a wander turns down: nodes near the monster while on edge, and the docking corridor.
        /// Null when neither applies. docs/behaviour.md#where-a-wander-ends
        /// </summary>
        private System.Predicate<Vector3>? WanderAvoid()
        {
            bool docked = DockCorridorRoom() != null;
            bool onEdge = fearState != FearState.Calm;
            if (!docked && !onEdge) return null;

            return docked && onEdge ? nearMonsterOrCorridor : docked ? inDockCorridor : nearMonster;
        }

        private string? DockCorridorRoom()
        {
            GameManager gm = GameManager.Instance;
            string? station = gm != null && gm.PlayerShip != null ? gm.PlayerShip.Autopilot.DockedStation : null;
            if (string.IsNullOrEmpty(station)) return null;
            if (station == corridorStation) return corridorRoom;

            corridorStation = station;
            SpaceStation? spaceStation = StationNamed(station);
            Room? room = spaceStation != null ? GameInternals.DockerAccess.GetEntryRoom(spaceStation.Docker) : null;
            corridorRoom = room != null ? room.gameObject.name : null;
            YourBuddyPlugin.Log.LogInfo(corridorRoom != null
                ? $"[mind] Wander goals at {station} leave out its docking corridor '{corridorRoom}' ({CorridorNodes()})"
                : $"[mind] No docking corridor found at {station} - wander goals may end in it");
            return corridorRoom;
        }

        private bool InDockCorridor(Vector3 node)
        {
            if (corridorRoom == null) return false;

            foreach (StationRooms.Entry room in StationRooms.Current(out _))
            {
                if (room.Name != corridorRoom) continue;

                foreach (int index in room.Nodes)
                {
                    if ((NavGraph.GetNodeWorld(index) - node).sqrMagnitude > 0.01f) continue;

                    if (NpcLog.Level >= 2 && Time.time >= corridorTraceAt)
                    {
                        corridorTraceAt = Time.time + 10f;
                        YourBuddyPlugin.Log.LogInfo($"[mind] Wander passed over node {index} in '{corridorRoom}'");
                    }
                    return true;
                }
            }
            return false;
        }

        private string CorridorNodes()
        {
            foreach (StationRooms.Entry room in StationRooms.Current(out _))
            {
                if (room.Name == corridorRoom) return "nodes " + string.Join(" ", room.Nodes);
            }
            return "no nodes";
        }
    }
}
