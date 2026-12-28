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
    /// Weapon assignment arrives in Task 6.3; until then robots have no weapon and produce nothing.
    /// </summary>
    public sealed class RangeRobot
    {
        public string Id { get; }
        public string LaneId { get; }

        /// <summary>The target this robot shoots at. Must be unlocked (changed through the facility only).</summary>
        public string TargetId { get; internal set; }

        public RangeRobot(string id, string laneId, string targetId)
        {
            Id = id;
            LaneId = laneId;
            TargetId = targetId;
        }
    }
}
