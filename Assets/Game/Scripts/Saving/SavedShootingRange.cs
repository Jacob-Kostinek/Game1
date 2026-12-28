using System.Collections.Generic;

namespace InfinityForge.Saving
{
    /// <summary>The shooting range facility as stored in the save file (save version 3). Plain data written by Newtonsoft.Json.</summary>
    public class SavedShootingRange
    {
        public bool unlocked;
        public List<string> laneIds = new List<string>();
        public List<SavedRangeRobot> robots = new List<SavedRangeRobot>();
        public List<string> unlockedTargetIds = new List<string>();
        public int additionalLanesPurchased;
        public int additionalRobotsPurchased;

        /// <summary>Production bookkeeping (added in 6.4). Optional: older version 3 saves have none and start at zero.</summary>
        public SavedRangeProduction production;

        /// <summary>Lifetime statistics (added in 6.4). Optional.</summary>
        public SavedRangeStatistics statistics;

        /// <summary>Permanent facility upgrade levels (added in 6.7B). Optional: older version 3 saves have none (all levels 0).</summary>
        public List<SavedUpgradeLevel> upgrades;
    }

    public class SavedUpgradeLevel
    {
        public string id;
        public int level;
    }

    public class SavedRangeProduction
    {
        /// <summary>Income earned but not yet paid (a fraction below one money unit after saving).</summary>
        public double remainder;

        /// <summary>UTC time (Unix seconds) production was last settled. Offline production (6.5) starts here.</summary>
        public long lastSettledUnixSeconds;
    }

    public class SavedRangeStatistics
    {
        /// <summary>Everything the range ever paid (online and offline).</summary>
        public double lifetimeEarnings;

        /// <summary>The offline part of lifetimeEarnings (already included in it). Added in 6.5; older saves have 0.</summary>
        public double lifetimeOfflineEarnings;
    }

    public class SavedRangeRobot
    {
        public string id;
        public string laneId;
        public string targetId;

        /// <summary>The weapon on this robot. Optional (added in 6.3): older version 3 saves simply have none.</summary>
        public SavedWeapon weapon;
    }
}
