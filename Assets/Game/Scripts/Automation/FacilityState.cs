using System.Collections.Generic;

namespace InfinityForge.Automation
{
    /// <summary>The facility's saveable state as plain data (the save system converts it to and from the file format).</summary>
    public sealed class FacilityState
    {
        public bool Unlocked;
        public List<string> LaneIds = new List<string>();
        public List<RobotState> Robots = new List<RobotState>();
        public List<string> UnlockedTargetIds = new List<string>();

        /// <summary>How many lanes / robots were bought beyond the starting ones. Drives the purchase cost.</summary>
        public int AdditionalLanesPurchased;
        public int AdditionalRobotsPurchased;

        /// <summary>Permanent upgrade levels by upgrade id (Task 6.7B). Empty = none bought.</summary>
        public Dictionary<string, int> UpgradeLevels = new Dictionary<string, int>();
    }

    public sealed class RobotState
    {
        public string Id;
        public string LaneId;
        public string TargetId;

        /// <summary>The weapon on the robot, or null. Live (immutable) instance; the save mapper converts it.</summary>
        public InfinityForge.Weapons.WeaponInstance Weapon;
    }
}
