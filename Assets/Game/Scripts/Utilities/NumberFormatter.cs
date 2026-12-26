using System;
using System.Globalization;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// The one place that turns large numbers into display text. Always use this for money, damage, XP, etc.
    /// Below 1,000,000: 12,345. From 1,000,000: 1.23M, 4.56B, ... then scientific notation past the last suffix.
    /// </summary>
    public static class NumberFormatter
    {
        private static readonly string[] Suffixes =
            { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };

        private const double SuffixStart = 1_000_000d;

        public static string Format(double value)
        {
            if (double.IsNaN(value)) return "NaN";
            if (double.IsPositiveInfinity(value)) return "Infinity";
            if (double.IsNegativeInfinity(value)) return "-Infinity";

            double abs = Math.Abs(value);
            if (abs < SuffixStart) return value.ToString("N0", CultureInfo.InvariantCulture);

            int tier = (int)Math.Floor(Math.Log10(abs) / 3d);
            if (Math.Round(abs / Math.Pow(1000d, tier), 2) >= 1000d) tier++; // e.g. 999.999M -> 1.00B

            if (tier >= Suffixes.Length) return value.ToString("0.00e+0", CultureInfo.InvariantCulture);

            double scaled = value / Math.Pow(1000d, tier);
            return scaled.ToString("0.00", CultureInfo.InvariantCulture) + Suffixes[tier];
        }
    }
}
