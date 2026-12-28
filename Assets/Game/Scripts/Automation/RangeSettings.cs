using System;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The shooting range numbers as plain values (no Unity objects), so the facility rules can be tested
    /// without a scene. The Shooting Range Config asset creates one of these. Values are clamped to sane limits.
    /// The lane and robot limits are the facility's CURRENT capacity, not permanent game-wide limits: larger
    /// facilities (expansions, research) will raise them later without touching what the player already owns.
    /// </summary>
    public sealed class RangeSettings
    {
        public int RequiredCharacterLevel { get; }
        public double UnlockCost { get; }
        public int StartingLanes { get; }
        public int StartingRobots { get; }
        public double RobotAccuracy { get; }
        public double AdditionalRobotBaseCost { get; }
        public double AdditionalLaneBaseCost { get; }
        public double RobotCostMultiplier { get; }
        public double LaneCostMultiplier { get; }
        public int MaxLanes { get; }
        public int MaxRobots { get; }
        public string DefaultTargetId { get; }

        /// <summary>The longest absence that still produces offline (seconds). Default 12 h; permanent upgrades will raise it later.</summary>
        public double OfflineCapSeconds { get; }

        /// <summary>Share of the normal production rate earned offline (0 to 1). Default 100%.</summary>
        public double OfflineEfficiency { get; }

        public RangeSettings(int requiredCharacterLevel, double unlockCost, int startingLanes, int startingRobots,
            double robotAccuracy, double additionalRobotBaseCost, double additionalLaneBaseCost,
            double robotCostMultiplier, double laneCostMultiplier, int maxLanes, int maxRobots, string defaultTargetId,
            double offlineCapHours = 12d, double offlineEfficiency = 1d)
        {
            RequiredCharacterLevel = Math.Max(1, requiredCharacterLevel);
            UnlockCost = NonNegative(unlockCost);
            MaxLanes = Math.Max(1, maxLanes);
            MaxRobots = Math.Max(0, maxRobots);
            StartingLanes = Math.Min(Math.Max(1, startingLanes), MaxLanes);
            StartingRobots = Math.Min(Math.Min(Math.Max(0, startingRobots), StartingLanes), MaxRobots); // every robot needs its own lane
            RobotAccuracy = Math.Min(1d, Math.Max(0d, double.IsNaN(robotAccuracy) ? 0d : robotAccuracy));
            AdditionalRobotBaseCost = NonNegative(additionalRobotBaseCost);
            AdditionalLaneBaseCost = NonNegative(additionalLaneBaseCost);
            RobotCostMultiplier = Math.Max(1d, double.IsNaN(robotCostMultiplier) ? 1d : robotCostMultiplier);
            LaneCostMultiplier = Math.Max(1d, double.IsNaN(laneCostMultiplier) ? 1d : laneCostMultiplier);
            DefaultTargetId = string.IsNullOrWhiteSpace(defaultTargetId) ? "paper" : defaultTargetId;
            OfflineCapSeconds = NonNegative(offlineCapHours) * 3600d;
            OfflineEfficiency = Math.Min(1d, Math.Max(0d, double.IsNaN(offlineEfficiency) ? 0d : offlineEfficiency));
        }

        /// <summary>The values agreed for Phase 6 (preliminary).</summary>
        public static RangeSettings Default()
            => new RangeSettings(10, 25000d, 1, 1, 0.6d, 25000d, 50000d, 1.5d, 1.5d, 10, 10, "paper");

        private static double NonNegative(double value)
            => double.IsNaN(value) || double.IsInfinity(value) || value < 0d ? 0d : value;
    }
}
