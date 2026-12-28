using System;
using System.Collections.Generic;

namespace InfinityForge.Automation
{
    /// <summary>The pure maths of offline production. No Unity objects and no money moves here.</summary>
    public readonly struct OfflineResult
    {
        /// <summary>Real time away (seconds), before the cap.</summary>
        public readonly double AwaySeconds;

        /// <summary>Time that actually produced (seconds): the away time, limited by the offline cap.</summary>
        public readonly double ProducedSeconds;

        /// <summary>True when the player was away longer than the cap.</summary>
        public readonly bool CapReached;

        /// <summary>Expected income including the fraction (not yet paid).</summary>
        public readonly double Earned;

        public OfflineResult(double awaySeconds, double producedSeconds, bool capReached, double earned)
        {
            AwaySeconds = awaySeconds;
            ProducedSeconds = producedSeconds;
            CapReached = capReached;
            Earned = earned;
        }

        public static OfflineResult None => new OfflineResult(0d, 0d, false, 0d);
    }

    public static class OfflineProductionCalculator
    {
        /// <summary>The welcome-back panel is only shown for absences of at least this long. Shorter absences still earn.</summary>
        public const double PanelMinimumAwaySeconds = 10d;

        /// <summary>
        /// Offline income = current rate x efficiency x the produced time (away time limited by the cap).
        /// There is no baseline (lastSettledUnixSeconds &lt;= 0), zero or negative elapsed time (for example the system clock
        /// was set back), or a bad rate: nothing is earned. The rate is the same one online production uses.
        /// </summary>
        public static OfflineResult Calculate(double moneyPerSecond, long lastSettledUnixSeconds, long nowUnixSeconds,
            double capSeconds, double efficiency)
        {
            if (lastSettledUnixSeconds <= 0L) return OfflineResult.None;

            double away = (double)nowUnixSeconds - lastSettledUnixSeconds;
            if (!(away > 0d)) return OfflineResult.None;

            if (double.IsNaN(moneyPerSecond) || double.IsInfinity(moneyPerSecond) || moneyPerSecond <= 0d) return OfflineResult.None;

            double cap = double.IsNaN(capSeconds) || capSeconds < 0d ? 0d : capSeconds;
            double produced = Math.Min(away, cap);
            double eff = double.IsNaN(efficiency) ? 0d : Math.Min(1d, Math.Max(0d, efficiency));
            double earned = moneyPerSecond * eff * produced;
            return new OfflineResult(away, produced, away > cap, earned > 0d ? earned : 0d);
        }
    }

    /// <summary>One facility's part of an offline summary. More facilities add more entries later.</summary>
    public sealed class OfflineSourceSummary
    {
        public string Name { get; }
        public double MoneyEarned { get; }

        public OfflineSourceSummary(string name, double moneyEarned)
        {
            Name = name;
            MoneyEarned = moneyEarned;
        }
    }

    /// <summary>
    /// What the welcome-back panel shows. Expandable: later systems add sources (more facilities) or whole new
    /// sections (resources, crafting, research completed) without changing the panel's basics.
    /// </summary>
    public sealed class OfflineSummary
    {
        public double AwaySeconds { get; }
        public double ProducedSeconds { get; }
        public double CapSeconds { get; }
        public bool CapReached { get; }
        public double AverageMoneyPerSecond { get; }
        public IReadOnlyList<OfflineSourceSummary> Sources { get; }

        public double TotalMoneyEarned
        {
            get
            {
                double total = 0d;
                foreach (OfflineSourceSummary source in Sources) total += source.MoneyEarned;
                return total;
            }
        }

        public OfflineSummary(double awaySeconds, double producedSeconds, double capSeconds, bool capReached,
            double averageMoneyPerSecond, IReadOnlyList<OfflineSourceSummary> sources)
        {
            AwaySeconds = awaySeconds;
            ProducedSeconds = producedSeconds;
            CapSeconds = capSeconds;
            CapReached = capReached;
            AverageMoneyPerSecond = averageMoneyPerSecond;
            Sources = sources ?? new List<OfflineSourceSummary>();
        }
    }

    /// <summary>What an offline settlement did. MoneyEarned is the whole money that was credited to the wallet.</summary>
    public sealed class OfflineAward
    {
        public bool Processed { get; }
        public double AwaySeconds { get; }
        public double ProducedSeconds { get; }
        public double CapSeconds { get; }
        public bool CapReached { get; }
        public double MoneyEarned { get; }
        public double AverageMoneyPerSecond { get; }

        public OfflineAward(bool processed, double awaySeconds, double producedSeconds, double capSeconds, bool capReached,
            double moneyEarned, double averageMoneyPerSecond)
        {
            Processed = processed;
            AwaySeconds = awaySeconds;
            ProducedSeconds = producedSeconds;
            CapSeconds = capSeconds;
            CapReached = capReached;
            MoneyEarned = moneyEarned;
            AverageMoneyPerSecond = averageMoneyPerSecond;
        }

        public static OfflineAward None() => new OfflineAward(false, 0d, 0d, 0d, false, 0d, 0d);

        /// <summary>The panel needs a real absence (10 s or more) and money that was actually credited.</summary>
        public bool ShowPanel => Processed && AwaySeconds >= OfflineProductionCalculator.PanelMinimumAwaySeconds && MoneyEarned > 0d;

        public OfflineSummary ToSummary() => new OfflineSummary(AwaySeconds, ProducedSeconds, CapSeconds, CapReached,
            AverageMoneyPerSecond, new List<OfflineSourceSummary> { new OfflineSourceSummary("Shooting Range", MoneyEarned) });
    }

    /// <summary>
    /// An offline payout and whether it has been safely committed (saved). The payout is already in the wallet in
    /// memory; until a save succeeds it is NOT durable. If the game stops before that, the old save (old wallet AND old
    /// timestamp together) is loaded next time and the time is simply paid again once, never twice.
    /// </summary>
    public sealed class OfflineAwardSession
    {
        public OfflineAward Award { get; }
        public OfflineSummary Summary { get; }

        /// <summary>True once a save that includes the payout has succeeded.</summary>
        public bool Committed { get; private set; }

        /// <summary>True once the player dismissed the welcome-back panel. Dismissing never pays anything.</summary>
        public bool Acknowledged { get; private set; }

        public OfflineAwardSession(OfflineAward award)
        {
            Award = award;
            Summary = award.ToSummary();
        }

        public void MarkCommitted() => Committed = true;
        public void Acknowledge() => Acknowledged = true;
    }

    public static class OfflineStartup
    {
        /// <summary>
        /// The startup protocol: settle offline production, then commit (save) wallet, remainder, statistics and
        /// timestamp together through <paramref name="commit"/>. Returns null when nothing was earned. A failed or
        /// throwing commit leaves the session uncommitted; the caller keeps trying with its normal saves.
        /// </summary>
        public static OfflineAwardSession Run(RangeProduction production, Func<bool> commit)
        {
            OfflineAward award = production.SettleOffline();
            if (!award.Processed) return null;

            var session = new OfflineAwardSession(award);
            bool saved;
            try
            {
                saved = commit != null && commit();
            }
            catch (Exception)
            {
                saved = false;
            }

            if (saved) session.MarkCommitted();
            return session;
        }
    }
}
