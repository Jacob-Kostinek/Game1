using System;

namespace InfinityForge.Weapons
{
    public enum StatChange
    {
        Same,
        Better,
        Worse
    }

    /// <summary>Pure comparison rules, kept out of the UI.</summary>
    public static class WeaponComparison
    {
        /// <summary>Is the candidate value better, worse or the same as the current one (higher is better)?</summary>
        public static StatChange Compare(double candidate, double current)
        {
            double difference = candidate - current;
            double tolerance = 1e-9d * Math.Max(1d, Math.Max(Math.Abs(candidate), Math.Abs(current)));
            if (Math.Abs(difference) <= tolerance) return StatChange.Same;
            return difference > 0d ? StatChange.Better : StatChange.Worse;
        }
    }
}
