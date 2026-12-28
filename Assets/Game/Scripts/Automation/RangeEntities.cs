namespace InfinityForge.Automation
{
    /// <summary>A shooting lane. The id is permanent and is saved.</summary>
    public sealed class RangeLane
    {
        public string Id { get; }

        public RangeLane(string id) => Id = id;
    }

    /// <summary>
    /// A robot. It always stands in exactly one lane. The id is permanent and is saved.
    /// A robot without a weapon produces nothing. The weapon is the player's own item (same id, rarity, rolls and
    /// lock as in the inventory); it counts as owned but not as inventory space. Change it through the facility only.
    /// </summary>
    public sealed class RangeRobot
    {
        public string Id { get; }
        public string LaneId { get; }

        /// <summary>The target this robot shoots at. Must be unlocked (changed through the facility only).</summary>
        public string TargetId { get; internal set; }

        /// <summary>The weapon this robot holds, or null.</summary>
        public InfinityForge.Weapons.WeaponInstance Weapon { get; internal set; }

        public RangeRobot(string id, string laneId, string targetId)
        {
            Id = id;
            LaneId = laneId;
            TargetId = targetId;
        }
    }
}
