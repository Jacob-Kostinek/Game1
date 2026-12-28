using System;
using System.Collections.Generic;
using InfinityForge.Economy;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The player's shooting range facility: ownership, lanes, robots and unlocked targets. Plain C# with no
    /// Unity objects. Rules:
    /// - The facility is bought once (character level and money checked). It then owns the starting lanes and robots.
    /// - Each robot stands in its own lane. Empty lanes are allowed. New robots start on the default target.
    /// - Target unlocks are permanent and shared by the whole facility. Each robot picks any unlocked target.
    /// - Every purchase checks everything first and spends money LAST, so a failed request changes nothing
    ///   and costs nothing.
    /// - Lane and robot costs scale independently: the first additional purchase costs the base cost, and each
    ///   one after multiplies it (rounded to whole money).
    /// </summary>
    public sealed class ShootingRangeFacility
    {
        private readonly RangeSettings settings;
        private readonly Func<string> newId;
        private readonly List<RangeLane> lanes = new List<RangeLane>();
        private readonly List<RangeRobot> robots = new List<RangeRobot>();
        private readonly HashSet<string> unlockedTargetIds = new HashSet<string>();
        private int additionalLanesPurchased;
        private int additionalRobotsPurchased;

        public ShootingRangeFacility(RangeSettings settings, Func<string> idFactory = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            newId = idFactory ?? (() => Guid.NewGuid().ToString("N"));
        }

        public RangeSettings Settings => settings;
        public bool IsUnlocked { get; private set; }
        public IReadOnlyList<RangeLane> Lanes => lanes;
        public IReadOnlyList<RangeRobot> Robots => robots;
        public IReadOnlyCollection<string> UnlockedTargetIds => unlockedTargetIds;
        public int AdditionalLanesPurchased => additionalLanesPurchased;
        public int AdditionalRobotsPurchased => additionalRobotsPurchased;
        public int LaneCount => lanes.Count;
        public int RobotCount => robots.Count;
        public int FreeLaneCount => lanes.Count - robots.Count;

        /// <summary>Raised after any change to the facility (purchase, selection, restore, reset).</summary>
        public event Action Changed;

        // ---------- Costs ----------

        public double NextLaneCost => ScaledCost(settings.AdditionalLaneBaseCost, settings.LaneCostMultiplier, additionalLanesPurchased);
        public double NextRobotCost => ScaledCost(settings.AdditionalRobotBaseCost, settings.RobotCostMultiplier, additionalRobotsPurchased);

        /// <summary>Cost of the (purchased + 1)th additional item: base x multiplier ^ purchased, rounded to whole money.</summary>
        public static double ScaledCost(double baseCost, double multiplier, int alreadyPurchased)
            => Math.Round(baseCost * Math.Pow(multiplier, Math.Max(0, alreadyPurchased)), MidpointRounding.AwayFromZero);

        // ---------- Queries ----------

        public RangeRobot FindRobot(string robotId)
        {
            if (robotId == null) return null;
            foreach (RangeRobot robot in robots)
                if (robot.Id == robotId) return robot;
            return null;
        }

        public RangeRobot GetRobotOnLane(string laneId)
        {
            if (laneId == null) return null;
            foreach (RangeRobot robot in robots)
                if (robot.LaneId == laneId) return robot;
            return null;
        }

        /// <summary>Free targets (unlock cost 0) are always unlocked. Others once bought.</summary>
        public bool IsTargetUnlocked(TargetDefinition target)
            => target != null && !string.IsNullOrEmpty(target.id) && (target.unlockCost <= 0d || unlockedTargetIds.Contains(target.id));

        // ---------- Purchases ----------

        public RangeResult TryUnlock(int characterLevel, Wallet wallet)
        {
            if (IsUnlocked) return RangeResult.AlreadyUnlocked;
            if (characterLevel < settings.RequiredCharacterLevel) return RangeResult.CharacterLevelTooLow;
            if (wallet == null || !wallet.CanAfford(settings.UnlockCost)) return RangeResult.NotEnoughMoney;

            // Build the starting facility first, then spend, then commit (nothing below can fail).
            var newLanes = new List<RangeLane>();
            for (int i = 0; i < settings.StartingLanes; i++) newLanes.Add(new RangeLane(newId()));

            var newRobots = new List<RangeRobot>();
            for (int i = 0; i < settings.StartingRobots; i++)
                newRobots.Add(new RangeRobot(newId(), newLanes[i].Id, settings.DefaultTargetId));

            if (!wallet.TrySpend(settings.UnlockCost)) return RangeResult.NotEnoughMoney;

            lanes.AddRange(newLanes);
            robots.AddRange(newRobots);
            additionalLanesPurchased = 0;
            additionalRobotsPurchased = 0;
            IsUnlocked = true;
            Changed?.Invoke();
            return RangeResult.Success;
        }

        public RangeResult TryBuyLane(Wallet wallet)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;
            if (lanes.Count >= settings.MaxLanes) return RangeResult.AtMaxCapacity;

            double cost = NextLaneCost;
            if (wallet == null || !wallet.CanAfford(cost)) return RangeResult.NotEnoughMoney;

            var lane = new RangeLane(newId());
            if (!wallet.TrySpend(cost)) return RangeResult.NotEnoughMoney;

            lanes.Add(lane);
            additionalLanesPurchased++;
            Changed?.Invoke();
            return RangeResult.Success;
        }

        public RangeResult TryBuyRobot(Wallet wallet)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;
            if (robots.Count >= settings.MaxRobots) return RangeResult.AtMaxCapacity;

            RangeLane freeLane = null;
            foreach (RangeLane lane in lanes)
            {
                if (GetRobotOnLane(lane.Id) == null)
                {
                    freeLane = lane;
                    break;
                }
            }
            if (freeLane == null) return RangeResult.NoFreeLane;

            double cost = NextRobotCost;
            if (wallet == null || !wallet.CanAfford(cost)) return RangeResult.NotEnoughMoney;

            var robot = new RangeRobot(newId(), freeLane.Id, settings.DefaultTargetId);
            if (!wallet.TrySpend(cost)) return RangeResult.NotEnoughMoney;

            robots.Add(robot);
            additionalRobotsPurchased++;
            Changed?.Invoke();
            return RangeResult.Success;
        }

        public RangeResult TryUnlockTarget(TargetDefinition target, Wallet wallet)
        {
            if (target == null || string.IsNullOrEmpty(target.id)) return RangeResult.UnknownTarget;
            if (!IsUnlocked) return RangeResult.FacilityLocked;
            if (IsTargetUnlocked(target)) return RangeResult.TargetAlreadyUnlocked;
            if (wallet == null || !wallet.CanAfford(target.unlockCost)) return RangeResult.NotEnoughMoney;
            if (!wallet.TrySpend(target.unlockCost)) return RangeResult.NotEnoughMoney;

            unlockedTargetIds.Add(target.id);
            Changed?.Invoke();
            return RangeResult.Success;
        }

        /// <summary>Points a robot at an unlocked target. Free (no money). Selecting the current target changes nothing.</summary>
        public RangeResult TrySelectTarget(string robotId, TargetDefinition target)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;

            RangeRobot robot = FindRobot(robotId);
            if (robot == null) return RangeResult.UnknownRobot;
            if (target == null || string.IsNullOrEmpty(target.id)) return RangeResult.UnknownTarget;
            if (!IsTargetUnlocked(target)) return RangeResult.TargetNotUnlocked;

            if (robot.TargetId != target.id)
            {
                robot.TargetId = target.id;
                Changed?.Invoke();
            }
            return RangeResult.Success;
        }

        // ---------- Saving support ----------

        public FacilityState ExportState()
        {
            var state = new FacilityState
            {
                Unlocked = IsUnlocked,
                AdditionalLanesPurchased = additionalLanesPurchased,
                AdditionalRobotsPurchased = additionalRobotsPurchased
            };
            foreach (RangeLane lane in lanes) state.LaneIds.Add(lane.Id);
            foreach (RangeRobot robot in robots) state.Robots.Add(new RobotState { Id = robot.Id, LaneId = robot.LaneId, TargetId = robot.TargetId });
            foreach (string id in unlockedTargetIds) state.UnlockedTargetIds.Add(id);
            return state;
        }

        /// <summary>
        /// Replaces the facility with a saved state. Nothing is charged. The state is checked first; if it is
        /// inconsistent, the facility is left unchanged and false is returned. Saved sizes above the CURRENT
        /// capacity are accepted, because capacity can change between versions and owned items are never removed.
        /// </summary>
        public bool RestoreState(FacilityState state, out string problem)
        {
            problem = Validate(state);
            if (problem != null) return false;

            lanes.Clear();
            robots.Clear();
            unlockedTargetIds.Clear();

            IsUnlocked = state.Unlocked;
            foreach (string id in state.LaneIds) lanes.Add(new RangeLane(id));
            foreach (RobotState saved in state.Robots)
                robots.Add(new RangeRobot(saved.Id, saved.LaneId, string.IsNullOrEmpty(saved.TargetId) ? settings.DefaultTargetId : saved.TargetId));
            foreach (string id in state.UnlockedTargetIds)
                if (!string.IsNullOrEmpty(id)) unlockedTargetIds.Add(id); // unknown ids are kept so nothing is lost

            additionalLanesPurchased = Math.Max(0, state.AdditionalLanesPurchased);
            additionalRobotsPurchased = Math.Max(0, state.AdditionalRobotsPurchased);

            Changed?.Invoke();
            return true;
        }

        /// <summary>Back to a locked, empty facility (used when a save is reloaded).</summary>
        public void Reset()
        {
            lanes.Clear();
            robots.Clear();
            unlockedTargetIds.Clear();
            additionalLanesPurchased = 0;
            additionalRobotsPurchased = 0;
            IsUnlocked = false;
            Changed?.Invoke();
        }

        private static string Validate(FacilityState state)
        {
            if (state == null) return "No facility state.";
            if (state.LaneIds == null || state.Robots == null || state.UnlockedTargetIds == null) return "The facility state is incomplete.";

            if (!state.Unlocked)
                return state.LaneIds.Count > 0 || state.Robots.Count > 0
                    ? "A locked facility cannot own lanes or robots."
                    : null;

            var laneIds = new HashSet<string>();
            foreach (string id in state.LaneIds)
            {
                if (string.IsNullOrEmpty(id)) return "A lane has no id.";
                if (!laneIds.Add(id)) return $"Lane id '{id}' appears twice.";
            }

            var robotIds = new HashSet<string>();
            var usedLanes = new HashSet<string>();
            foreach (RobotState robot in state.Robots)
            {
                if (robot == null || string.IsNullOrEmpty(robot.Id)) return "A robot has no id.";
                if (!robotIds.Add(robot.Id)) return $"Robot id '{robot.Id}' appears twice.";
                if (string.IsNullOrEmpty(robot.LaneId) || !laneIds.Contains(robot.LaneId)) return $"Robot '{robot.Id}' stands in a lane that does not exist.";
                if (!usedLanes.Add(robot.LaneId)) return $"Two robots share lane '{robot.LaneId}'.";
            }
            return null;
        }
    }
}
