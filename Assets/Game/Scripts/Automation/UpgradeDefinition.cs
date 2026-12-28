using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Automation
{
    /// <summary>What an upgrade changes. Each kind has one definition in the config.</summary>
    public enum UpgradeKind
    {
        /// <summary>+X% of the base reward per destroyed target, per level.</summary>
        TargetRewards,

        /// <summary>-X% of the base respawn time, per level (never below the safe minimum).</summary>
        FasterRespawn,

        /// <summary>+X percentage points of robot accuracy, per level (never above the accuracy cap).</summary>
        RobotAccuracy,

        /// <summary>+X% of the base fire rate, per level.</summary>
        RobotFireRate,

        /// <summary>+N maximum lanes per level. Does not add lanes by itself.</summary>
        LaneCapacity,

        /// <summary>+N maximum robots per level. Does not add robots by itself.</summary>
        RobotCapacity
    }

    /// <summary>
    /// One permanent facility upgrade as DATA. Everything about it is configurable: cost, effect, scaling and
    /// maximum level. The id is permanent (it is used in save files); never change or reuse it.
    /// Effect units: rewards / respawn / fire rate: a fraction per level (0.05 = 5%). Accuracy: a fraction of
    /// a hit chance per level (0.01 = 1 percentage point). Capacity: a whole number of lanes or robots per level.
    /// Bonuses are additive relative to the base values, never compounding.
    /// </summary>
    [Serializable]
    public class UpgradeDefinition
    {
        [Tooltip("Permanent unique id used in save files, e.g. target_rewards. Never change or reuse it.")]
        public string id;

        public string displayName = "Upgrade";

        [TextArea] public string description;

        public UpgradeKind kind;

        [Tooltip("Cost of the first level.")]
        [Min(0f)] public double baseCost = 10000d;

        [Tooltip("Each further level costs this many times the previous one (1.25 = +25% per level).")]
        [Min(1f)] public double costMultiplier = 1.25d;

        [Tooltip("Effect of one level (see the class description for the unit of each kind).")]
        [Min(0f)] public double effectPerLevel = 0.05d;

        [Tooltip("Highest level that can be bought. Levels above it that are already owned are never removed.")]
        [Min(0)] public int maxLevel = 25;

        public UpgradeDefinition Clone() => (UpgradeDefinition)MemberwiseClone();

        /// <summary>A copy with every number made safe (finite, non-negative, scaling at least 1, sane level limit).</summary>
        public UpgradeDefinition Sanitized()
        {
            UpgradeDefinition copy = Clone();
            copy.id = string.IsNullOrWhiteSpace(id) ? null : id.Trim();
            copy.displayName = string.IsNullOrWhiteSpace(displayName) ? (copy.id ?? "Upgrade") : displayName;
            copy.baseCost = NonNegative(baseCost);
            copy.costMultiplier = double.IsNaN(costMultiplier) || double.IsInfinity(costMultiplier) ? 1d : Math.Max(1d, costMultiplier);
            copy.effectPerLevel = NonNegative(effectPerLevel);
            copy.maxLevel = Math.Min(Math.Max(0, maxLevel), FacilityUpgrades.MaxSupportedLevel);
            return copy;
        }

        private static double NonNegative(double value)
            => double.IsNaN(value) || double.IsInfinity(value) || value < 0d ? 0d : value;

        /// <summary>The preliminary values agreed in Task 6.7B (see BALANCING.md).</summary>
        public static List<UpgradeDefinition> DefaultUpgrades() => new List<UpgradeDefinition>
        {
            new UpgradeDefinition
            {
                id = "target_rewards", displayName = "Target Rewards", kind = UpgradeKind.TargetRewards,
                description = "Targets pay more money when destroyed.",
                baseCost = 15000d, costMultiplier = 1.25d, effectPerLevel = 0.05d, maxLevel = 50
            },
            new UpgradeDefinition
            {
                id = "faster_respawn", displayName = "Faster Respawn", kind = UpgradeKind.FasterRespawn,
                description = "Destroyed targets are replaced sooner, so robots wait less.",
                baseCost = 10000d, costMultiplier = 1.25d, effectPerLevel = 0.02d, maxLevel = 25
            },
            new UpgradeDefinition
            {
                id = "robot_accuracy", displayName = "Robot Accuracy", kind = UpgradeKind.RobotAccuracy,
                description = "Robots hit more of their shots, up to the accuracy limit.",
                baseCost = 5000d, costMultiplier = 1.25d, effectPerLevel = 0.01d, maxLevel = 35
            },
            new UpgradeDefinition
            {
                id = "robot_fire_rate", displayName = "Robot Fire Rate", kind = UpgradeKind.RobotFireRate,
                description = "Robots fire faster than their weapon's own fire rate. Separate from the weapon itself.",
                baseCost = 7500d, costMultiplier = 1.25d, effectPerLevel = 0.05d, maxLevel = 50
            },
            new UpgradeDefinition
            {
                id = "lane_capacity", displayName = "Lane Capacity", kind = UpgradeKind.LaneCapacity,
                description = "Raises the maximum number of lanes. You still buy the lanes yourself.",
                baseCost = 100000d, costMultiplier = 1.5d, effectPerLevel = 5d, maxLevel = 8
            },
            new UpgradeDefinition
            {
                id = "robot_capacity", displayName = "Robot Capacity", kind = UpgradeKind.RobotCapacity,
                description = "Raises the maximum number of robots. You still buy the robots yourself.",
                baseCost = 75000d, costMultiplier = 1.5d, effectPerLevel = 5d, maxLevel = 8
            },
        };
    }
}
