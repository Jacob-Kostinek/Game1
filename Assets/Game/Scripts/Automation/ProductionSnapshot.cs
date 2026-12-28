using System;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The production numbers that must survive saving: the unpaid fractional remainder, the UTC time production was
    /// last settled (used by offline production in Task 6.5), and the lifetime shooting range earnings.
    /// Plain data. Invalid values (NaN, infinity, negative) are replaced by 0 so a damaged save can never create money.
    /// </summary>
    public sealed class ProductionSnapshot
    {
        public double Remainder { get; }
        public long LastSettledUnixSeconds { get; }
        public double LifetimeEarnings { get; }

        /// <summary>The offline part of LifetimeEarnings (included in it, not additional).</summary>
        public double LifetimeOfflineEarnings { get; }

        public ProductionSnapshot(double remainder, long lastSettledUnixSeconds, double lifetimeEarnings, double lifetimeOfflineEarnings = 0d)
        {
            Remainder = Clean(remainder);
            LastSettledUnixSeconds = Math.Max(0L, lastSettledUnixSeconds);
            LifetimeEarnings = Clean(lifetimeEarnings);
            LifetimeOfflineEarnings = Math.Min(Clean(lifetimeOfflineEarnings), LifetimeEarnings);
        }

        public static ProductionSnapshot Empty() => new ProductionSnapshot(0d, 0L, 0d);

        private static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0d ? 0d : value;
    }
}
