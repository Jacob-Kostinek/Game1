using System;
using InfinityForge.Combat;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Where skill XP comes from. Every source is a REAL gameplay event: damage that really removed enemy health (overkill is never counted),
    /// kills, damage the player really took, distance really moved during combat, health really regenerated, items really sold, production that
    /// really earned money. Nothing is granted for empty-space shots, dead enemies, menus, equipment cycling or walking into walls.
    /// All grants go through <see cref="ProgressionRuntime.GrantSkillXp"/> (talent XP bonus, global balance multiplier).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class SkillXpSources
    {
        private static float lastEngagedTime = -1000f;
        private static double bufferedEngineeringSeconds, bufferedRobotSeconds;

        public static bool IsEngaged => Time.time - lastEngagedTime <= BalanceRuntime.Current.engagedSeconds;
        public static void MarkEngaged() { lastEngagedTime = Time.time; }

        public static string MasterySkillFor(int weaponCategory)
        {
            switch (weaponCategory)
            {
                case (int)WeaponCategory.Pistol: return "pistol_mastery";
                case (int)WeaponCategory.Smg: return "smg_mastery";
                case (int)WeaponCategory.AssaultRifle: return "assault_rifle_mastery";
                default: return null;
            }
        }

        public static void OnPlayerHit(PlayerHitInfo hit)
        {
            if (!(hit.applied > 0d) || !(hit.targetMaxHealth > 0d)) return;
            MarkEngaged();
            ProgressionBalance b = BalanceRuntime.Current;
            double share = Math.Min(1d, hit.applied / hit.targetMaxHealth) * Math.Max(0.01d, hit.rewardScale);   // share of the enemy's health really removed
            ProgressionRuntime.GrantSkillXp("combat", b.combatXpPerEnemy * share, hit.applied);
            string mastery = MasterySkillFor(hit.weaponCategory);
            if (mastery != null) ProgressionRuntime.GrantSkillXp(mastery, b.masteryXpPerEnemy * share, hit.applied);
            if (hit.killed) ProgressionRuntime.GrantSkillXp("slayer", b.slayerXpPerKill * Math.Max(0.01d, hit.rewardScale), 1d);
        }

        public static void OnPlayerTookDamage(double applied, double maxHealth)
        {
            if (!(applied > 0d) || !(maxHealth > 0d)) return;
            MarkEngaged();
            ProgressionRuntime.GrantSkillXp("defense", BalanceRuntime.Current.defenseXpPerMaxHealth * Math.Min(1d, applied / maxHealth), applied);
        }

        public static void OnSale(Rarity rarity)
        {
            ProgressionBalance b = BalanceRuntime.Current;
            ProgressionRuntime.GrantSkillXp("trading", b.tradingXpPerSale * (1d + b.tradingRarityFactor * (int)rarity), 1d);
        }

        /// <summary>Called once per second (not per frame) with what happened in that time.</summary>
        public static void OnEngagedSecond(double seconds)
        {
            ProgressionRuntime.GrantSkillXp("endurance", BalanceRuntime.Current.enduranceXpPerSecond * seconds, seconds);
        }

        public static void OnMovedInCombat(double metres)
        {
            if (metres > 0d) ProgressionRuntime.GrantSkillXp("agility", BalanceRuntime.Current.agilityXpPerMetre * metres, metres);
        }

        public static void OnRegenerated(double healed, double maxHealth)
        {
            if (healed > 0d && maxHealth > 0d)
                ProgressionRuntime.GrantSkillXp("recovery", BalanceRuntime.Current.recoveryXpPerMaxHealth * Math.Min(1d, healed / maxHealth), healed);
        }

        /// <summary>Production events arrive often; online seconds are buffered and granted by <see cref="FlushProduction"/> once per second. Offline is granted at once.</summary>
        public static void OnProduced(double productiveSeconds, double robotSeconds, bool offline)
        {
            if (!(productiveSeconds > 0d)) return;
            ProgressionBalance b = BalanceRuntime.Current;
            if (offline)
            {
                double eff = Math.Max(0d, b.offlineSkillXpEfficiency);
                ProgressionRuntime.GrantSkillXp("engineering", b.engineeringXpPerProductiveSecond * productiveSeconds * eff, productiveSeconds);
                ProgressionRuntime.GrantSkillXp("robotics", b.roboticsXpPerRobotSecond * robotSeconds * eff, robotSeconds);
                return;
            }
            bufferedEngineeringSeconds += productiveSeconds;
            bufferedRobotSeconds += robotSeconds;
        }

        public static void FlushProduction()
        {
            if (bufferedEngineeringSeconds <= 0d && bufferedRobotSeconds <= 0d) return;
            ProgressionBalance b = BalanceRuntime.Current;
            double e = bufferedEngineeringSeconds, r = bufferedRobotSeconds;
            bufferedEngineeringSeconds = 0d; bufferedRobotSeconds = 0d;
            ProgressionRuntime.GrantSkillXp("engineering", b.engineeringXpPerProductiveSecond * e, e);
            ProgressionRuntime.GrantSkillXp("robotics", b.roboticsXpPerRobotSecond * r, r);
        }

        /// <summary>Drops buffered production (loading a save / reload must not pay XP for time before the load).</summary>
        public static void ClearBuffers() { bufferedEngineeringSeconds = 0d; bufferedRobotSeconds = 0d; lastEngagedTime = -1000f; }
    }
}
