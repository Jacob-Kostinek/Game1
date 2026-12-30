using System;

namespace InfinityForge.Combat
{
    /// <summary>What the player's bullet just did to an enemy. Raised only for REAL hits that applied damage (never for empty space, walls or dead targets).</summary>
    public struct PlayerHitInfo
    {
        public double applied;          // damage really removed from the enemy (never more than its remaining health: overkill is ignored)
        public double targetMaxHealth;
        public bool killed;
        public bool critical;
        public int weaponCategory;      // WeaponCategory as int, -1 = unknown
        public double rewardScale;      // enemy strength factor (see Damageable.RewardScale)
    }

    /// <summary>Gameplay notifications that progression systems (skills) listen to. One-way: listeners never change combat.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class CombatEvents
    {
        public static event Action<PlayerHitInfo> PlayerHitEnemy;
        /// <summary>(damage applied to the player after reduction, player's maximum health)</summary>
        public static event Action<double, double> PlayerTookDamage;

        public static void RaisePlayerHit(PlayerHitInfo info) => PlayerHitEnemy?.Invoke(info);
        public static void RaisePlayerTookDamage(double applied, double maxHealth) => PlayerTookDamage?.Invoke(applied, maxHealth);
    }
}
