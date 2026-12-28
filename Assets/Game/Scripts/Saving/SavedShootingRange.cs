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
