using InfinityForge.World;

namespace InfinityForge.Progression
{
    /// <summary>Phase 8 skill XP sources (same static class as the Phase 7 ones, in a second file).</summary>
    public static partial class SkillXpSources
    {
        /// <summary>Arena Mastery skill: 1 skill XP per arena mastery XP actually earned (kills, elites, rares, bosses). No other source, so no double award.</summary>
        public static void OnArenaMasteryXp(double masteryXp)
        {
            if (masteryXp > 0d) ProgressionRuntime.GrantSkillXp("arena_mastery", masteryXp * BalanceRuntime.Current.arenaMasterySkillXpPerMasteryXp);
        }

        /// <summary>Boss Hunting skill: only from a COMPLETED encounter (more for the first clear), never from damage or summoned adds.</summary>
        public static void OnBossCompleted(double xp)
        {
            if (xp > 0d) ProgressionRuntime.GrantSkillXp("boss_hunting", xp);
        }

        /// <summary>Boss Hunting: a small amount for a defeated miniboss (a real, rare kill).</summary>
        public static void OnMinibossKilled() { ProgressionRuntime.GrantSkillXp("boss_hunting", BalanceRuntime.Current.bossHuntingMinibossXp); }
    }
}
