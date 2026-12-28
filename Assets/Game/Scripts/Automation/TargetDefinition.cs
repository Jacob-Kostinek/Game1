using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Automation
{
    /// <summary>
    /// One kind of shooting range target. Pure data: balancing lives in the Target Catalog asset, never in code.
    /// The id is permanent (it is used in save files); never change or reuse it.
    /// </summary>
    [Serializable]
    public class TargetDefinition
    {
        [Tooltip("Permanent unique id used in save files, e.g. paper. Never change or reuse it.")]
        public string id;

        public string displayName = "Target";

        [Tooltip("Damage needed to destroy the target.")]
        [Min(0f)] public double health = 50d;

        [Tooltip("Flat damage removed from every hit. A hit always deals at least 1 damage. 0 = no armor.")]
        [Min(0f)] public double armor;

        [Tooltip("Money paid for each destroyed target (before reward upgrades).")]
        [Min(0f)] public double reward = 2d;

        [Tooltip("Seconds until a destroyed target is replaced (before respawn upgrades). The robot waits during this time.")]
        [Min(0f)] public double respawnSeconds = 2d;

        [Tooltip("One-time money cost to unlock this target type. 0 = available from the start.")]
        [Min(0f)] public double unlockCost;

        /// <summary>The preliminary targets agreed for Phase 6. Used by the catalog's "Add Default Targets" helper.</summary>
        public static List<TargetDefinition> DefaultTargets() => new List<TargetDefinition>
        {
            new TargetDefinition { id = "paper", displayName = "Paper Target", health = 50d, armor = 0d, reward = 2d, respawnSeconds = 2d, unlockCost = 0d },
            new TargetDefinition { id = "wooden", displayName = "Wooden Target", health = 250d, armor = 5d, reward = 15d, respawnSeconds = 3d, unlockCost = 10000d },
            new TargetDefinition { id = "steel", displayName = "Steel Target", health = 1000d, armor = 20d, reward = 100d, respawnSeconds = 5d, unlockCost = 50000d },
        };
    }
}
