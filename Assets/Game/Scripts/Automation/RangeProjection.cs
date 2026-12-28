using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Weapons;

namespace InfinityForge.Automation
{
    /// <summary>How a weapon would change a robot's income. Percent is only meaningful when HasPercent is true.</summary>
    public readonly struct IncomeChange
    {
        public readonly double Difference;
        public readonly bool HasPercent;
        public readonly double Percent;

        public IncomeChange(double difference, bool hasPercent, double percent)
        {
            Difference = difference;
            HasPercent = hasPercent;
            Percent = percent;
        }
    }

    /// <summary>A weapon the player could assign, with its projected income on a given target.</summary>
    public readonly struct WeaponOption
    {
        public readonly WeaponInstance Weapon;
        public readonly double Income;

        public WeaponOption(WeaponInstance weapon, double income)
        {
            Weapon = weapon;
            Income = income;
        }
    }

    /// <summary>A target as shown in the selector: unlock state and projected income with one weapon.</summary>
    public readonly struct TargetOption
    {
        public readonly TargetDefinition Target;
        public readonly bool Unlocked;
        public readonly double Income;
        public readonly bool IsBest;

        public TargetOption(TargetDefinition target, bool unlocked, double income, bool isBest)
        {
            Target = target;
            Unlocked = unlocked;
            Income = income;
            IsBest = isBest;
        }
    }

    /// <summary>The numbers of the facility overview.</summary>
    public readonly struct FacilityOverview
    {
        public readonly double IncomePerSecond;
        public readonly double IncomePerHour;
        public readonly int Lanes;
        public readonly int MaxLanes;
        public readonly int Robots;
        public readonly int MaxRobots;
        public readonly int ProducingRobots;
        public readonly int RobotsWithoutWeapon;
        public readonly int EmptyLanes;

        public FacilityOverview(double incomePerSecond, int lanes, int maxLanes, int robots, int maxRobots,
            int producing, int withoutWeapon, int emptyLanes)
        {
            IncomePerSecond = incomePerSecond;
            IncomePerHour = incomePerSecond * 3600d;
            Lanes = lanes;
            MaxLanes = maxLanes;
            Robots = robots;
            MaxRobots = maxRobots;
            ProducingRobots = producing;
            RobotsWithoutWeapon = withoutWeapon;
            EmptyLanes = emptyLanes;
        }
    }

    /// <summary>
    /// READ-ONLY projections for the Shooting Range management page (Task 6.6). Everything uses the existing
    /// ProductionCalculator with the robot accuracy and the target's armor, exactly like RangeProduction does,
    /// and nothing here changes the facility, the inventory or the production state. Robots never use character
    /// training, so a weapon's own rolled damage and fire rate are used.
    /// </summary>
    public static class RangeProjection
    {
        /// <summary>Expected money per second of a robot using this weapon on this target (0 for anything invalid).</summary>
        public static double Income(WeaponInstance weapon, double accuracy, TargetDefinition target,
            ProductionModifiers modifiers = default)
        {
            if (weapon == null || target == null) return 0d;
            ProductionResult result = ProductionCalculator.Calculate(weapon.Damage, weapon.ShotsPerSecond, accuracy, target, modifiers);
            double perSecond = result.MoneyPerSecond;
            return result.IsValid && !double.IsNaN(perSecond) && !double.IsInfinity(perSecond) && perSecond > 0d ? perSecond : 0d;
        }

        /// <summary>
        /// The full production result (kill time, respawn, shots...) for a weapon on a target with the facility's own
        /// accuracy and upgrades. Read-only; it is the same call Income makes, exposed for the cosmetic Range View.
        /// </summary>
        public static ProductionResult Evaluate(WeaponInstance weapon, ShootingRangeFacility facility, TargetDefinition target)
        {
            if (weapon == null || facility == null || target == null) return ProductionResult.Invalid("Missing weapon, facility or target.");
            return ProductionCalculator.Calculate(weapon.Damage, weapon.ShotsPerSecond, facility.BaseAccuracy, target, facility.Modifiers);
        }

        /// <summary>Income with the facility's own accuracy and upgrades. The one formula production and the pages share.</summary>
        public static double Income(WeaponInstance weapon, ShootingRangeFacility facility, TargetDefinition target)
            => facility == null ? 0d : Income(weapon, facility.BaseAccuracy, target, facility.Modifiers);

        /// <summary>Difference and percentage change. Percent is not available when the current income is zero (no division by zero).</summary>
        public static IncomeChange Compare(double currentIncome, double projectedIncome)
        {
            double difference = projectedIncome - currentIncome;
            if (currentIncome > 0d) return new IncomeChange(difference, true, difference / currentIncome * 100d);
            return new IncomeChange(difference, false, 0d);
        }

        /// <summary>
        /// Weapons that may be assigned: everything in the inventory except the equipped weapon. Weapons already on
        /// robots are not in the inventory (one ownership location), and are skipped here too in case of bad data.
        /// </summary>
        public static List<WeaponInstance> AssignableWeapons(IReadOnlyList<WeaponInstance> inventory, string equippedId,
            Func<string, bool> isAssignedElsewhere)
        {
            var result = new List<WeaponInstance>();
            if (inventory == null) return result;
            foreach (WeaponInstance weapon in inventory)
            {
                if (weapon == null) continue;
                if (equippedId != null && weapon.Id == equippedId) continue;
                if (isAssignedElsewhere != null && isAssignedElsewhere(weapon.Id)) continue;
                result.Add(weapon);
            }
            return result;
        }

        /// <summary>
        /// Orders candidates for the picker. sortKey null = projected income, highest first (default). Otherwise the
        /// existing inventory sorting is reused. Ties keep the newest first. Display only, nothing is changed.
        /// </summary>
        public static List<WeaponOption> RankWeapons(IReadOnlyList<WeaponInstance> candidates, double accuracy,
            TargetDefinition target, InventorySortKey? sortKey, bool descending, Func<WeaponInstance, double> sellValue,
            ProductionModifiers modifiers = default)
        {
            var options = new List<WeaponOption>();
            if (candidates == null) return options;

            List<WeaponInstance> ordered;
            if (sortKey.HasValue)
            {
                ordered = InventorySorter.Sort(candidates, sortKey.Value, descending, sellValue);
            }
            else
            {
                var incomes = new Dictionary<string, double>();
                foreach (WeaponInstance weapon in candidates) incomes[weapon.Id] = Income(weapon, accuracy, target, modifiers);

                var entries = new List<KeyValuePair<int, WeaponInstance>>();
                for (int i = 0; i < candidates.Count; i++) entries.Add(new KeyValuePair<int, WeaponInstance>(i, candidates[i]));
                entries.Sort((a, b) =>
                {
                    int byIncome = incomes[b.Value.Id].CompareTo(incomes[a.Value.Id]);
                    if (byIncome != 0) return descending ? byIncome : -byIncome;
                    return b.Key.CompareTo(a.Key); // newest first
                });

                ordered = new List<WeaponInstance>(entries.Count);
                foreach (KeyValuePair<int, WeaponInstance> entry in entries) ordered.Add(entry.Value);
            }

            foreach (WeaponInstance weapon in ordered) options.Add(new WeaponOption(weapon, Income(weapon, accuracy, target, modifiers)));
            return options;
        }

        /// <summary>
        /// All targets in catalog order, each with its income for this weapon. The best one is the unlocked target
        /// with the highest positive income (ties: the cheaper unlock, then the earlier one). No weapon = no best.
        /// </summary>
        public static List<TargetOption> EvaluateTargets(IReadOnlyList<TargetDefinition> targets, WeaponInstance weapon,
            double accuracy, Func<TargetDefinition, bool> isUnlocked, ProductionModifiers modifiers = default)
        {
            var list = new List<TargetOption>();
            if (targets == null) return list;

            var incomes = new List<double>();
            var valid = new List<TargetDefinition>();
            foreach (TargetDefinition target in targets)
            {
                if (target == null) continue;
                valid.Add(target);
                incomes.Add(weapon != null ? Income(weapon, accuracy, target, modifiers) : 0d);
            }

            int best = -1;
            for (int i = 0; i < valid.Count; i++)
            {
                if (isUnlocked == null || !isUnlocked(valid[i])) continue;
                if (incomes[i] <= 0d) continue;
                if (best < 0 || incomes[i] > incomes[best] ||
                    (incomes[i] == incomes[best] && valid[i].unlockCost < valid[best].unlockCost)) best = i;
            }

            for (int i = 0; i < valid.Count; i++)
                list.Add(new TargetOption(valid[i], isUnlocked != null && isUnlocked(valid[i]), incomes[i], i == best));
            return list;
        }

        /// <summary>The overview numbers. Uses the production engine's own per-robot income so the page matches the HUD.</summary>
        public static FacilityOverview Summarize(ShootingRangeFacility facility, RangeProduction production)
        {
            if (facility == null || !facility.IsUnlocked) return new FacilityOverview(0d, 0, 0, 0, 0, 0, 0, 0);

            double total = 0d;
            int producing = 0, withoutWeapon = 0;
            foreach (RangeRobot robot in facility.Robots)
            {
                if (robot.Weapon == null) withoutWeapon++;
                double income = production != null ? production.GetRobotMoneyPerSecond(robot) : 0d;
                if (income > 0d) producing++;
                total += income;
            }

            return new FacilityOverview(total, facility.LaneCount, facility.MaxLanes, facility.RobotCount,
                facility.MaxRobots, producing, withoutWeapon, facility.FreeLaneCount);
        }

        /// <summary>What buying the next lane would do right now (Success = it would work). Changes nothing.</summary>
        public static RangeResult PreviewBuyLane(ShootingRangeFacility facility, double balance)
        {
            if (!facility.IsUnlocked) return RangeResult.FacilityLocked;
            if (facility.LaneCount >= facility.MaxLanes) return RangeResult.AtMaxCapacity;
            return balance >= facility.NextLaneCost ? RangeResult.Success : RangeResult.NotEnoughMoney;
        }

        /// <summary>What buying the next robot would do right now. A missing free lane is reported before money. Changes nothing.</summary>
        public static RangeResult PreviewBuyRobot(ShootingRangeFacility facility, double balance)
        {
            if (!facility.IsUnlocked) return RangeResult.FacilityLocked;
            if (facility.RobotCount >= facility.MaxRobots) return RangeResult.AtMaxCapacity;
            if (facility.FreeLaneCount <= 0) return RangeResult.NoFreeLane;
            return balance >= facility.NextRobotCost ? RangeResult.Success : RangeResult.NotEnoughMoney;
        }

        /// <summary>Total expected income of every armed robot on its target with the given modifiers. Read-only.</summary>
        public static double TotalIncome(ShootingRangeFacility facility, Func<string, TargetDefinition> findTarget, ProductionModifiers modifiers)
        {
            if (facility == null || !facility.IsUnlocked || findTarget == null) return 0d;

            double total = 0d;
            foreach (RangeRobot robot in facility.Robots)
            {
                if (robot.Weapon == null) continue;
                TargetDefinition target = findTarget(robot.TargetId);
                if (target == null || !facility.IsTargetUnlocked(target)) continue;
                total += Income(robot.Weapon, facility.BaseAccuracy, target, modifiers);
            }
            return total;
        }

        /// <summary>
        /// The facility income before and after buying the next level of a PERFORMANCE upgrade. Not applicable (and
        /// both values equal) for capacity upgrades, a maxed upgrade or an unknown one. Changes nothing.
        /// </summary>
        public static UpgradeIncomePreview PreviewUpgrade(ShootingRangeFacility facility, Func<string, TargetDefinition> findTarget, UpgradeKind kind)
        {
            double before = TotalIncome(facility, findTarget, facility.Modifiers);
            UpgradeDefinition definition = facility.Upgrades.Find(kind);
            bool performance = kind != UpgradeKind.LaneCapacity && kind != UpgradeKind.RobotCapacity;
            if (!performance || definition == null || facility.Upgrades.IsMaxed(definition))
                return new UpgradeIncomePreview(false, before, before, Compare(before, before));

            double after = TotalIncome(facility, findTarget, facility.Upgrades.ModifiersAfterPurchase(kind));
            return new UpgradeIncomePreview(true, before, after, Compare(before, after));
        }
    }

    /// <summary>Facility income before and after one more upgrade level.</summary>
    public readonly struct UpgradeIncomePreview
    {
        public readonly bool Applicable;
        public readonly double Before;
        public readonly double After;
        public readonly IncomeChange Change;

        public UpgradeIncomePreview(bool applicable, double before, double after, IncomeChange change)
        {
            Applicable = applicable;
            Before = before;
            After = after;
            Change = change;
        }
    }
}
