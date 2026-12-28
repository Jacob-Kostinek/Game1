using InfinityForge.Automation;

namespace InfinityForge.Saving
{
    /// <summary>Converts between the facility's state and the save file format.</summary>
    public static class ShootingRangeSaveMapper
    {
        /// <summary>A locked facility is saved as null, exactly like a save from before the shooting range existed.</summary>
        public static SavedShootingRange ToSaved(FacilityState state)
        {
            if (state == null || !state.Unlocked) return null;

            var saved = new SavedShootingRange
            {
                unlocked = true,
                additionalLanesPurchased = state.AdditionalLanesPurchased,
                additionalRobotsPurchased = state.AdditionalRobotsPurchased
            };
            saved.laneIds.AddRange(state.LaneIds);
            saved.unlockedTargetIds.AddRange(state.UnlockedTargetIds);
            foreach (RobotState robot in state.Robots)
                saved.robots.Add(new SavedRangeRobot { id = robot.Id, laneId = robot.LaneId, targetId = robot.TargetId });
            return saved;
        }

        /// <summary>A missing section (a save from version 2 or earlier) means a locked facility.</summary>
        public static FacilityState FromSaved(SavedShootingRange saved)
        {
            var state = new FacilityState();
            if (saved == null) return state;

            state.Unlocked = saved.unlocked;
            state.AdditionalLanesPurchased = saved.additionalLanesPurchased;
            state.AdditionalRobotsPurchased = saved.additionalRobotsPurchased;
            if (saved.laneIds != null) state.LaneIds.AddRange(saved.laneIds);
            if (saved.unlockedTargetIds != null) state.UnlockedTargetIds.AddRange(saved.unlockedTargetIds);
            if (saved.robots != null)
            {
                foreach (SavedRangeRobot robot in saved.robots)
                {
                    state.Robots.Add(robot == null
                        ? null
                        : new RobotState { Id = robot.id, LaneId = robot.laneId, TargetId = robot.targetId });
                }
            }
            return state;
        }
    }
}
