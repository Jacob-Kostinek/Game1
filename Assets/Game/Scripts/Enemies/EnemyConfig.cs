using InfinityForge.Loot;
using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>
    /// Data for one enemy type. Create via Assets > Create > Infinity Forge > Enemy Config.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyConfig", menuName = "Infinity Forge/Enemy Config")]
    public class EnemyConfig : ScriptableObject
    {
        public string displayName = "Grunt";

        [Min(1f)] public double maxHealth = 30d;

        [Tooltip("Money paid to the player when this enemy dies.")]
        [Min(0f)] public double moneyReward = 10d;

        [Tooltip("Character XP granted to the player when this enemy dies.")]
        public long xpReward = 5L;

        [Tooltip("What this enemy can drop. Leave empty for no drops.")]
        public LootTableConfig lootTable;

        [Tooltip("Movement speed in world units per second.")]
        [Min(0f)] public float moveSpeed = 3f;

        [Tooltip("Damage dealt per melee attack.")]
        public double attackDamage = 5d;

        [Tooltip("Melee attacks per second while in range.")]
        [Min(0.01f)] public float attacksPerSecond = 1f;

        [Tooltip("Distance (center to center) within which the enemy can hit the player.")]
        [Min(0.1f)] public float attackRange = 1.6f;
    }
}
