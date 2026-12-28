using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Automation
{
    /// <summary>
    /// Shooting range numbers (preliminary, director-approved). Create via Assets > Create > Infinity Forge >
    /// Shooting Range Config. Everything here is configurable; nothing is hard-coded in the rules.
    /// </summary>
    [CreateAssetMenu(fileName = "ShootingRangeConfig", menuName = "Infinity Forge/Shooting Range Config")]
    public class ShootingRangeConfig : ScriptableObject
    {
        [Header("Unlocking the facility")]
        [Tooltip("Character level needed before the facility can be bought.")]
        [Min(1)] public int requiredCharacterLevel = 10;

        [Tooltip("One-time money cost of the facility.")]
        [Min(0f)] public double unlockCost = 25000d;

        [Header("What the facility starts with")]
        [Min(1)] public int startingLanes = 1;
        [Min(0)] public int startingRobots = 1;

        [Tooltip("Chance (0 to 1) that a Basic Training Bot's shot hits.")]
        [Range(0f, 1f)] public float robotAccuracy = 0.6f;

        [Header("Expansion costs (the first additional purchase costs the base cost)")]
        [Min(0f)] public double additionalRobotBaseCost = 25000d;
        [Min(0f)] public double additionalLaneBaseCost = 50000d;

        [Tooltip("Each further additional robot costs this many times the previous one. Robots and lanes scale independently.")]
        [Min(1f)] public float robotCostMultiplier = 1.5f;
        [Min(1f)] public float laneCostMultiplier = 1.5f;

        [Header("Current facility capacity (larger facilities will raise these later)")]
        [Min(1)] public int maxLanes = 10;
        [Min(0)] public int maxRobots = 10;

        [Header("Targets")]
        public TargetCatalog targetCatalog;

        [Tooltip("The target new robots start on. It must be free (unlock cost 0).")]
        public string defaultTargetId = "paper";

        [Header("Offline production")]
        [Tooltip("The longest absence that still earns offline income, in hours. Default 12. Permanent upgrades will raise it later.")]
        [Min(0f)] public float offlineCapHours = 12f;

        [Tooltip("Share of the normal production rate earned while away (1 = 100%).")]
        [Range(0f, 1f)] public float offlineEfficiency = 1f;

        [Header("Facility upgrades (Task 6.7B, preliminary values)")]
        [Tooltip("Permanent upgrades bought in the Upgrades tab. Right-click this asset's header > Reset Upgrades To Defaults to restore the agreed values.")]
        public List<UpgradeDefinition> upgrades = UpgradeDefinition.DefaultUpgrades();

        [Tooltip("Robot accuracy can never exceed this, whatever the upgrades.")]
        [Range(0f, 1f)] public float accuracyCap = 0.95f;

        [Tooltip("The respawn time can never drop below this share of its base value (0.1 = 10%).")]
        [Range(0f, 1f)] public float minRespawnFraction = 0.1f;

        [ContextMenu("Reset Upgrades To Defaults")]
        private void ResetUpgradesToDefaults() => upgrades = UpgradeDefinition.DefaultUpgrades();

        public RangeSettings ToSettings()
            => new RangeSettings(requiredCharacterLevel, unlockCost, startingLanes, startingRobots, robotAccuracy,
                additionalRobotBaseCost, additionalLaneBaseCost, robotCostMultiplier, laneCostMultiplier,
                maxLanes, maxRobots, defaultTargetId, offlineCapHours, offlineEfficiency, upgrades, accuracyCap, minRespawnFraction);

        private void OnValidate()
        {
            if (startingRobots > startingLanes) Debug.LogWarning($"{name}: starting robots cannot exceed starting lanes (each robot needs its own lane).", this);
            if (startingLanes > maxLanes) Debug.LogWarning($"{name}: starting lanes exceed the maximum lanes.", this);
            if (startingRobots > maxRobots) Debug.LogWarning($"{name}: starting robots exceed the maximum robots.", this);
        }
    }
}
