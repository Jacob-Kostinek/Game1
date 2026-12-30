using System;
using System.Collections.Generic;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Weapons;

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
        private readonly FacilityUpgrades upgrades;

        public ShootingRangeFacility(RangeSettings settings, Func<string> idFactory = null)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            newId = idFactory ?? (() => Guid.NewGuid().ToString("N"));
            upgrades = new FacilityUpgrades(settings);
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

        // ---------- Upgrades (Task 6.7B) ----------

        public FacilityUpgrades Upgrades => upgrades;

        /// <summary>Current maximum lanes / robots: the configured base capacity plus the capacity upgrades.</summary>
        public int MaxLanes => settings.MaxLanes + upgrades.ExtraLanes;
        public int MaxRobots => settings.MaxRobots + upgrades.ExtraRobots;

        /// <summary>The Basic Training Bot's base hit chance (no upgrades). The calculator adds the accuracy upgrade through Modifiers.</summary>
        public double BaseAccuracy => settings.RobotAccuracy;

        /// <summary>The hit chance robots really have (base + accuracy upgrade, never above the cap). For display.</summary>
        public double EffectiveAccuracy => upgrades.EffectiveAccuracy;

        /// <summary>The upgrade bonuses for the production calculator (rewards, respawn, accuracy, fire rate).</summary>
        public ProductionModifiers Modifiers => Combine(upgrades.Modifiers);

        /// <summary>Modifiers after buying one more level of an upgrade, INCLUDING the character automation bonuses (previews use this, never the upgrades alone).</summary>
        public ProductionModifiers ModifiersAfterPurchase(UpgradeKind kind) => Combine(upgrades.ModifiersAfterPurchase(kind));

        /// <summary>Preview: the modifiers if the character's automation bonuses were these instead (attribute and talent previews). Changes nothing.</summary>
        public ProductionModifiers ModifiersWithBonus(ExternalProductionBonus bonus) => upgrades.Modifiers.WithExternal(bonus, settings.AccuracyCap - settings.RobotAccuracy);

        /// <summary>Supplies the character's automation bonuses (Engineering, skills, talents). Null = none. Set once by the progression binder.</summary>
        public Func<ExternalProductionBonus> ExternalBonusSource { get; set; }

        /// <summary>Call when the character's automation bonuses changed. Raises Changed so production settles the time so far at the OLD rate first.</summary>
        public void NotifyExternalBonusesChanged() => Changed?.Invoke();

        private ProductionModifiers Combine(ProductionModifiers fromUpgrades)
        {
            if (ExternalBonusSource == null) return fromUpgrades;
            return fromUpgrades.WithExternal(ExternalBonusSource(), settings.AccuracyCap - settings.RobotAccuracy);
        }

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

        /// <summary>The robot currently holding this weapon, or null.</summary>
        public RangeRobot FindRobotWithWeapon(string weaponId)
        {
            if (weaponId == null) return null;
            foreach (RangeRobot robot in robots)
                if (robot.Weapon != null && robot.Weapon.Id == weaponId) return robot;
            return null;
        }

        public int AssignedWeaponCount
        {
            get
            {
                int count = 0;
                foreach (RangeRobot robot in robots) if (robot.Weapon != null) count++;
                return count;
            }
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
            if (lanes.Count >= MaxLanes) return RangeResult.AtMaxCapacity;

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
            if (robots.Count >= MaxRobots) return RangeResult.AtMaxCapacity;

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

        /// <summary>
        /// Buys the next level of an upgrade. Checks everything first and spends money last; on any failure nothing
        /// changes. Raises Changed AFTER the level is applied, so production settles the time so far at the OLD rate
        /// before the new rate takes over. Permanent, never refunded or reset.
        /// </summary>
        public RangeResult TryBuyUpgrade(UpgradeKind kind, Wallet wallet)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;

            UpgradeDefinition definition = upgrades.Find(kind);
            if (definition == null) return RangeResult.UnknownUpgrade;
            if (upgrades.IsMaxed(definition)) return RangeResult.AtMaxLevel;

            double cost = upgrades.NextCost(definition);
            if (wallet == null || !wallet.CanAfford(cost)) return RangeResult.NotEnoughMoney;
            if (!wallet.TrySpend(cost)) return RangeResult.NotEnoughMoney;

            upgrades.AddLevel(definition);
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

        // ---------- Weapon assignment (free) ----------

        /// <summary>
        /// Moves a weapon from the inventory onto a robot. If the robot already holds a weapon, the two are swapped
        /// in one step (the old weapon takes the new one's inventory slot), so this works even with a full inventory.
        /// The equipped weapon cannot be assigned directly. Locked weapons can be assigned. Free. On any failure
        /// nothing changes. Lock state belongs to the weapon id and is never touched here.
        /// </summary>
        public RangeResult TryAssignWeapon(string robotId, string weaponId, WeaponInventory inventory, EquipmentSlots equipment)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;

            RangeRobot robot = FindRobot(robotId);
            if (robot == null) return RangeResult.UnknownRobot;
            if (inventory == null || string.IsNullOrEmpty(weaponId)) return RangeResult.WeaponNotFound;

            if (FindRobotWithWeapon(weaponId) != null) return RangeResult.WeaponAlreadyAssigned;
            if (equipment != null && equipment.PrimaryWeapon != null && equipment.PrimaryWeapon.Id == weaponId) return RangeResult.WeaponIsEquipped;

            WeaponInstance incoming = inventory.Find(weaponId);
            if (incoming == null) return RangeResult.WeaponNotFound;

            WeaponInstance outgoing = robot.Weapon;
            if (outgoing != null)
            {
                if (!inventory.TrySwap(weaponId, outgoing, out _)) return RangeResult.DuplicateWeaponId;
            }
            else if (!inventory.Remove(weaponId))
            {
                return RangeResult.WeaponNotFound;
            }

            robot.Weapon = incoming;
            Changed?.Invoke();
            return RangeResult.Success;
        }

        /// <summary>Returns a robot's weapon to the inventory. Needs a free inventory slot; otherwise nothing changes.</summary>
        public RangeResult TryUnassignWeapon(string robotId, WeaponInventory inventory)
        {
            if (!IsUnlocked) return RangeResult.FacilityLocked;

            RangeRobot robot = FindRobot(robotId);
            if (robot == null) return RangeResult.UnknownRobot;
            if (robot.Weapon == null) return RangeResult.RobotHasNoWeapon;
            if (inventory == null || inventory.IsFull) return RangeResult.InventoryFull;
            if (!inventory.TryAdd(robot.Weapon)) return RangeResult.DuplicateWeaponId;

            robot.Weapon = null;
            Changed?.Invoke();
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
            foreach (RangeRobot robot in robots) state.Robots.Add(new RobotState { Id = robot.Id, LaneId = robot.LaneId, TargetId = robot.TargetId, Weapon = robot.Weapon });
            foreach (string id in unlockedTargetIds) state.UnlockedTargetIds.Add(id);
            state.UpgradeLevels = upgrades.ExportLevels();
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
                robots.Add(new RangeRobot(saved.Id, saved.LaneId, string.IsNullOrEmpty(saved.TargetId) ? settings.DefaultTargetId : saved.TargetId) { Weapon = saved.Weapon });
            foreach (string id in state.UnlockedTargetIds)
                if (!string.IsNullOrEmpty(id)) unlockedTargetIds.Add(id); // unknown ids are kept so nothing is lost

            additionalLanesPurchased = Math.Max(0, state.AdditionalLanesPurchased);
            additionalRobotsPurchased = Math.Max(0, state.AdditionalRobotsPurchased);
            upgrades.RestoreLevels(state.UpgradeLevels); // a missing section = all zero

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
            upgrades.Reset();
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
            var weaponIds = new HashSet<string>();
            foreach (RobotState robot in state.Robots)
            {
                if (robot == null || string.IsNullOrEmpty(robot.Id)) return "A robot has no id.";
                if (!robotIds.Add(robot.Id)) return $"Robot id '{robot.Id}' appears twice.";
                if (string.IsNullOrEmpty(robot.LaneId) || !laneIds.Contains(robot.LaneId)) return $"Robot '{robot.Id}' stands in a lane that does not exist.";
                if (!usedLanes.Add(robot.LaneId)) return $"Two robots share lane '{robot.LaneId}'.";
                if (robot.Weapon != null && !weaponIds.Add(robot.Weapon.Id)) return $"Weapon '{robot.Weapon.Id}' is on two robots.";
            }
            return null;
        }
    }
}
