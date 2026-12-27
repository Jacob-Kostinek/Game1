using System;
using UnityEngine;

namespace InfinityForge.Progression
{
    /// <summary>
    /// The character XP curve. XP from level L to L+1 = baseXp * growthPerLevel^(L-1), rounded.
    /// Create via Assets > Create > Infinity Forge > Level Curve Config. Values are preliminary.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCurveConfig", menuName = "Infinity Forge/Level Curve Config")]
    public class LevelCurveConfig : ScriptableObject, ILevelCurve
    {
        private const long XpCap = long.MaxValue / 4;

        [Tooltip("XP needed to go from level 1 to level 2.")]
        [Min(1f)] public double baseXp = 100d;

        [Tooltip("Each level needs this many times the XP of the previous one. 1.12 = +12% per level.")]
        [Min(1f)] public double growthPerLevel = 1.12d;

        [Min(1)] public int maxLevel = 100;

        public int MaxLevel => Mathf.Max(1, maxLevel);

        public long XpToNextLevel(int level)
        {
            if (level < 1) level = 1;
            if (level >= MaxLevel) return 0;

            double xp = baseXp * Math.Pow(growthPerLevel, level - 1);
            if (double.IsNaN(xp) || xp >= XpCap) return XpCap;
            return Math.Max(1L, (long)Math.Round(xp));
        }
    }
}
