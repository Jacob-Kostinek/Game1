#if UNITY_EDITOR || DEBUG
using System;
using System.Globalization;
using System.Text;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// DEVELOPER TOOL: runs many rarity rolls and summarizes the result without creating weapon instances.
    /// Editor and debug builds only.
    /// </summary>
    public static class RarityRollSimulator
    {
        public static string Run(WeaponGenerationConfig config, WeaponGenerator generator, long rollCount)
        {
            long[] counts = new long[Enum.GetValues(typeof(Rarity)).Length];
            for (long i = 0; i < rollCount; i++)
                counts[(int)generator.RollRarity()]++;

            double totalWeight = config.TotalDropWeight();
            var sb = new StringBuilder();
            sb.AppendLine($"[Rarity simulation] {rollCount:N0} rolls");
            for (int i = 0; i < config.tiers.Count; i++)
            {
                RarityTier tier = config.tiers[i];
                long observed = counts[(int)tier.rarity];
                double observedPct = 100d * observed / rollCount;
                double expectedPct = tier.dropWeight > 0d ? 100d * tier.dropWeight / totalWeight : 0d;
                string oneIn = observed > 0 ? "1 in " + ((double)rollCount / observed).ToString("N0", CultureInfo.InvariantCulture) : "never";
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  {0,-10} observed {1,10:N0}  ({2,9:F4}%)  expected {3,9:F4}%  {4}",
                    tier.displayName, observed, observedPct, expectedPct, oneIn));
            }
            return sb.ToString();
        }
    }
}
#endif
