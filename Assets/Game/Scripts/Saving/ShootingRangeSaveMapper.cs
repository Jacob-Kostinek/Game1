using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Weapons;

namespace InfinityForge.Saving
{
    /// <summary>Converts between the facility's state and the save file format.</summary>
    public static class ShootingRangeSaveMapper
    {
        /// <summary>A locked facility is saved as null, exactly like a save from before the shooting range existed.</summary>
        public static SavedShootingRange ToSaved(FacilityState state, ProductionSnapshot production = null)
        {
            if (state == null || !state.Unlocked) return null;

            var saved = new SavedShootingRange
            {
                unlocked = true,
                additionalLanesPurchased = state.AdditionalLanesPurchased,
                additionalRobotsPurchased = state.AdditionalRobotsPurchased
            };
            if (production != null)
            {
                saved.production = new SavedRangeProduction
                {
                    remainder = production.Remainder,
                    lastSettledUnixSeconds = production.LastSettledUnixSeconds
                };
                saved.statistics = new SavedRangeStatistics
                {
                    lifetimeEarnings = production.LifetimeEarnings,
                    lifetimeOfflineEarnings = production.LifetimeOfflineEarnings
                };
            }
            if (state.UpgradeLevels != null && state.UpgradeLevels.Count > 0)
            {
                saved.upgrades = new List<SavedUpgradeLevel>();
                foreach (KeyValuePair<string, int> entry in state.UpgradeLevels)
                    saved.upgrades.Add(new SavedUpgradeLevel { id = entry.Key, level = entry.Value });
            }
            saved.laneIds.AddRange(state.LaneIds);
            saved.unlockedTargetIds.AddRange(state.UnlockedTargetIds);
            foreach (RobotState robot in state.Robots)
            {
                saved.robots.Add(new SavedRangeRobot
                {
                    id = robot.Id,
                    laneId = robot.LaneId,
                    targetId = robot.TargetId,
                    weapon = robot.Weapon != null ? WeaponSaveMapper.ToSaved(robot.Weapon) : null
                });
            }
            return saved;
        }

        /// <summary>Reads the production numbers. A missing section, or invalid numbers, give zeros.</summary>
        public static ProductionSnapshot ProductionFromSaved(SavedShootingRange saved)
        {
            if (saved == null) return ProductionSnapshot.Empty();
            return new ProductionSnapshot(
                saved.production != null ? saved.production.remainder : 0d,
                saved.production != null ? saved.production.lastSettledUnixSeconds : 0L,
                saved.statistics != null ? saved.statistics.lifetimeEarnings : 0d,
                saved.statistics != null ? saved.statistics.lifetimeOfflineEarnings : 0d);
        }

        /// <summary>
        /// A missing section (a save from version 2 or earlier) means a locked facility.
        /// Robot weapons are validated like inventory weapons: a weapon that cannot be trusted (unknown type, bad
        /// numbers) or whose id is already in <paramref name="usedWeaponIds"/> (it exists elsewhere in the save)
        /// is NOT given to the robot. Instead it is added to <paramref name="unloadable"/> so the caller can keep
        /// it aside and write it back on the next save. Nothing is silently discarded and no duplicate is created.
        /// Weapon ids that are accepted are added to <paramref name="usedWeaponIds"/>.
        /// </summary>
        public static FacilityState FromSaved(SavedShootingRange saved, Func<string, bool> definitionExists = null,
            ISet<string> usedWeaponIds = null, List<SavedWeapon> unloadable = null)
        {
            var state = new FacilityState();
            if (saved == null) return state;

            state.Unlocked = saved.unlocked;
            state.AdditionalLanesPurchased = saved.additionalLanesPurchased;
            state.AdditionalRobotsPurchased = saved.additionalRobotsPurchased;
            if (saved.upgrades != null)
            {
                foreach (SavedUpgradeLevel entry in saved.upgrades)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
                    string id = entry.id.Trim();
                    // A duplicate id keeps the higher level: a purchased level is never lost to a damaged list.
                    state.UpgradeLevels.TryGetValue(id, out int existing);
                    state.UpgradeLevels[id] = Math.Max(existing, entry.level);
                }
            }
            if (saved.laneIds != null) state.LaneIds.AddRange(saved.laneIds);
            if (saved.unlockedTargetIds != null) state.UnlockedTargetIds.AddRange(saved.unlockedTargetIds);
            if (saved.robots == null) return state;

            Func<string, bool> exists = definitionExists ?? (_ => true);
            foreach (SavedRangeRobot robot in saved.robots)
            {
                if (robot == null)
                {
                    state.Robots.Add(null);
                    continue;
                }

                var restored = new RobotState { Id = robot.id, LaneId = robot.laneId, TargetId = robot.targetId };
                if (robot.weapon != null)
                {
                    if (!WeaponSaveMapper.TryFromSaved(robot.weapon, exists, out WeaponInstance weapon, out _)
                        || (usedWeaponIds != null && usedWeaponIds.Contains(weapon.Id)))
                    {
                        unloadable?.Add(robot.weapon);
                    }
                    else
                    {
                        usedWeaponIds?.Add(weapon.Id);
                        restored.Weapon = weapon;
                    }
                }
                state.Robots.Add(restored);
            }
            return state;
        }
    }
}
