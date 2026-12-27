using System;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Character experience and level rules. Total XP is the saved truth and the level is always derived
    /// from it, so rebalancing the XP curve never loses progress. Levels grant nothing mechanically yet
    /// (stat points and bonuses come in the character progression phase).
    /// </summary>
    public class CharacterLevel
    {
        private readonly ILevelCurve curve;

        public long TotalXp { get; private set; }
        public int Level { get; private set; } = 1;

        /// <summary>XP earned within the current level.</summary>
        public long XpIntoLevel { get; private set; }

        /// <summary>XP needed to finish the current level. 0 at max level.</summary>
        public long XpForNextLevel { get; private set; }

        public bool IsMaxLevel => Level >= curve.MaxLevel;

        /// <summary>Raised with the new level each time a level is gained.</summary>
        public event Action<int> LevelUp;

        /// <summary>Raised after any XP change.</summary>
        public event Action Changed;

        public CharacterLevel(ILevelCurve curve)
        {
            this.curve = curve ?? throw new ArgumentNullException(nameof(curve));
            Recalculate();
        }

        public void AddXp(long amount)
        {
            if (amount <= 0L) return;

            int before = Level;
            TotalXp = amount > long.MaxValue - TotalXp ? long.MaxValue : TotalXp + amount;
            Recalculate();

            for (int level = before + 1; level <= Level; level++) LevelUp?.Invoke(level);
            Changed?.Invoke();
        }

        /// <summary>Sets total XP directly (loading a save). Raises no level-up events.</summary>
        public void SetTotalXp(long totalXp)
        {
            TotalXp = Math.Max(0L, totalXp);
            Recalculate();
            Changed?.Invoke();
        }

        private void Recalculate()
        {
            int level = 1;
            long remaining = TotalXp;

            while (level < curve.MaxLevel)
            {
                long needed = curve.XpToNextLevel(level);
                if (needed <= 0L || remaining < needed) break;

                remaining -= needed;
                level++;
            }

            Level = level;
            XpIntoLevel = remaining;
            XpForNextLevel = curve.XpToNextLevel(level);
        }
    }
}
