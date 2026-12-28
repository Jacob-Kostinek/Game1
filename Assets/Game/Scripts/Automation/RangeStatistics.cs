namespace InfinityForge.Automation
{
    /// <summary>
    /// Lifetime statistics of the shooting range. Only the total earnings exist for now. Later additions (earnings per
    /// robot, offline earnings, targets destroyed, total automation earnings) are added here and in the save mapper.
    /// </summary>
    public sealed class RangeStatistics
    {
        /// <summary>Total money the shooting range has paid into the wallet, ever.</summary>
        public double LifetimeEarnings { get; private set; }

        internal void RecordEarnings(double amount)
        {
            if (amount > 0d) LifetimeEarnings += amount;
        }

        internal void Set(double lifetimeEarnings) => LifetimeEarnings = lifetimeEarnings > 0d ? lifetimeEarnings : 0d;
    }
}
