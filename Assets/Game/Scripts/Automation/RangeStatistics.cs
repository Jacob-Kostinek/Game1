namespace InfinityForge.Automation
{
    /// <summary>
    /// Lifetime statistics of the shooting range. Later additions (earnings per robot, targets destroyed, total
    /// automation earnings) are added here and in the save mapper.
    /// </summary>
    public sealed class RangeStatistics
    {
        /// <summary>Total money the shooting range has paid into the wallet, ever (online AND offline).</summary>
        public double LifetimeEarnings { get; private set; }

        /// <summary>The part of LifetimeEarnings that was earned while away. Already included in LifetimeEarnings, never added twice.</summary>
        public double LifetimeOfflineEarnings { get; private set; }

        internal void RecordEarnings(double amount)
        {
            if (amount > 0d) LifetimeEarnings += amount;
        }

        /// <summary>Marks money that was ALREADY recorded in RecordEarnings as offline money.</summary>
        internal void RecordOfflinePortion(double amount)
        {
            if (amount > 0d) LifetimeOfflineEarnings += amount;
        }

        internal void Set(double lifetimeEarnings, double lifetimeOfflineEarnings)
        {
            LifetimeEarnings = lifetimeEarnings > 0d ? lifetimeEarnings : 0d;
            double offline = lifetimeOfflineEarnings > 0d ? lifetimeOfflineEarnings : 0d;
            LifetimeOfflineEarnings = offline > LifetimeEarnings ? LifetimeEarnings : offline; // offline is a part of the total
        }
    }
}
