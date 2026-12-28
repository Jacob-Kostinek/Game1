namespace InfinityForge.Automation
{
    /// <summary>
    /// Anything that pays money over time (the shooting range now; other automation facilities later).
    /// The HUD adds up every active source on the player to show one "Passive income" figure.
    /// </summary>
    public interface IPassiveIncomeSource
    {
        /// <summary>False until the facility has been bought. The HUD shows the indicator only if a source is active.</summary>
        bool IsIncomeActive { get; }

        /// <summary>Current expected income per second.</summary>
        double IncomeMoneyPerSecond { get; }
    }
}
