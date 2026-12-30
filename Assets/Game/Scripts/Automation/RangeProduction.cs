using System;
using InfinityForge.Economy;

namespace InfinityForge.Automation
{
    /// <summary>
    /// Pays the shooting range's passive income. Plain C# (no Unity objects), so the rules are testable without a scene.
    ///
    /// How it works:
    /// - The rate (money per second) is the sum of every armed robot's expected income from the existing
    ///   ProductionCalculator, using the weapon's own rolled stats and the robot accuracy. Character training is
    ///   never applied (it does not affect robots). The rate is cached and recalculated whenever the facility changes.
    /// - Time comes from a monotonic, unscaled runtime clock (supplied by the caller). Income = rate x ACTUAL elapsed
    ///   time, so it does not depend on frame rate. Pausing arena combat, pages, and the character being dead do not
    ///   touch this class at all, so production simply continues.
    /// - SETTLING: when anything that affects production changes (weapon, target, robot, restore...), the facility
    ///   raises Changed. The handler first accrues the time since the last accrual with the PREVIOUS (cached) rate and
    ///   only then recalculates, so the elapsed time before a change is always paid at the old rate.
    /// - Money reaches the wallet in batches about every PayoutIntervalSeconds, in WHOLE units. The fractional
    ///   remainder stays pending and is saved, so no income is lost or invented.
    /// - A single elapsed gap is capped at MaxElapsedPerTick. Longer gaps (a sleeping computer, a debugger break) are
    ///   NOT paid online; offline production (Task 6.5) will use the saved UTC timestamp for that.
    /// - Bad time (negative, NaN, a clock that went backwards) never pays anything.
    /// </summary>
    public sealed class RangeProduction : IDisposable
    {
        public const double DefaultPayoutIntervalSeconds = 1d;
        public const double DefaultMaxElapsedPerTick = 60d;

        private readonly ShootingRangeFacility facility;
        private readonly Func<string, TargetDefinition> findTarget;
        private readonly Wallet wallet;
        private readonly Func<double> clock;
        private readonly Func<long> utcNow;
        private readonly double payoutInterval;
        private readonly double maxElapsed;

        private double rate;
        private int productiveRobots;
        private double pending;
        private double lastClock;
        private double lastPayoutClock;
        private long lastSettledUnix;

        public RangeStatistics Statistics { get; } = new RangeStatistics();

        /// <summary>
        /// Raised when REAL production happened: (productive seconds, productive robot-seconds, offline). Only seconds that earned money count, so
        /// idle robots and locked facilities produce nothing. Skills listen to this (Engineering, Robotics); it never changes production.
        /// </summary>
        public event Action<double, double, bool> Produced;

        /// <summary>Current total income per second (cached; refreshed when the facility changes).</summary>
        public double MoneyPerSecond => rate;

        /// <summary>Income earned but not yet paid (always paid in whole units; this includes the fractional remainder).</summary>
        public double PendingMoney => pending;

        /// <summary>UTC time (Unix seconds) production was last settled. Offline production (6.5) starts from this.</summary>
        public long LastSettledUnixSeconds => lastSettledUnix;

        public RangeProduction(ShootingRangeFacility facility, Func<string, TargetDefinition> findTarget, Wallet wallet,
            Func<double> clock, Func<long> utcNow = null,
            double payoutIntervalSeconds = DefaultPayoutIntervalSeconds, double maxElapsedPerTick = DefaultMaxElapsedPerTick)
        {
            this.facility = facility ?? throw new ArgumentNullException(nameof(facility));
            this.findTarget = findTarget ?? (_ => null);
            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
            this.utcNow = utcNow ?? (() => DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            payoutInterval = payoutIntervalSeconds > 0d ? payoutIntervalSeconds : DefaultPayoutIntervalSeconds;
            maxElapsed = maxElapsedPerTick > 0d ? maxElapsedPerTick : DefaultMaxElapsedPerTick;

            lastClock = clock();
            lastPayoutClock = lastClock;
            rate = ComputeRate();
            facility.Changed += OnFacilityChanged;
        }

        public void Dispose() => facility.Changed -= OnFacilityChanged;

        /// <summary>Expected income per second of one robot (0 without a weapon or an unlocked target).</summary>
        public double GetRobotMoneyPerSecond(RangeRobot robot)
        {
            if (robot == null || robot.Weapon == null || !facility.IsUnlocked) return 0d;

            TargetDefinition target = findTarget(robot.TargetId);
            if (target == null || !facility.IsTargetUnlocked(target)) return 0d;

            // Weapon's own rolled stats only: character training never affects robots.
            // Same single path the management page uses for its projections (includes the facility upgrades).
            return RangeProjection.Income(robot.Weapon, facility, target);
        }

        private double ComputeRate()
        {
            double total = 0d;
            int productive = 0;
            foreach (RangeRobot robot in facility.Robots)
            {
                double income = GetRobotMoneyPerSecond(robot);
                total += income;
                if (income > 0d) productive++;
            }
            productiveRobots = productive;
            return total;
        }

        private void OnFacilityChanged()
        {
            Accrue(clock());      // time up to now still earns at the OLD rate...
            rate = ComputeRate(); // ...and only then does the new rate apply
        }

        /// <summary>Adds income for the elapsed time since the last accrual, at the current (cached) rate.</summary>
        private void Accrue(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return; // a broken clock reading is ignored entirely

            double elapsed = now - lastClock;
            lastClock = now;
            if (!(elapsed > 0d)) return; // zero or backwards time pays nothing (the clock is re-based to "now")

            if (elapsed > maxElapsed) elapsed = maxElapsed;
            double earned = rate * elapsed;
            if (earned > 0d && !double.IsNaN(earned) && !double.IsInfinity(earned))
            {
                pending += earned;
                Produced?.Invoke(elapsed, elapsed * productiveRobots, false);
            }
        }

        /// <summary>Moves the whole-unit part of the pending income into the wallet. The fraction stays pending.</summary>
        private double PayWholeUnits()
        {
            double whole = Math.Floor(pending + 1e-9);
            if (whole < 1d) return 0d;

            wallet.Add(whole);
            Statistics.RecordEarnings(whole);
            pending = Math.Max(0d, pending - whole);
            return whole;
        }

        /// <summary>Call every frame. Accrues the elapsed time and pays out when a payout is due.</summary>
        public void Tick()
        {
            double now = clock();
            Accrue(now);

            if (double.IsNaN(now) || double.IsInfinity(now)) return;
            if (now < lastPayoutClock) lastPayoutClock = now; // the clock went backwards: re-base the payout timer
            if (now - lastPayoutClock < payoutInterval) return;

            lastPayoutClock = now;
            PayWholeUnits();
        }

        /// <summary>
        /// Settles everything now: accrues up to the current time and pays all whole units immediately, leaving only a
        /// fractional remainder. Call before saving (the wallet balance must include everything that was earned).
        /// </summary>
        public void Flush()
        {
            double now = clock();
            Accrue(now);
            lastPayoutClock = double.IsNaN(now) || double.IsInfinity(now) ? lastPayoutClock : now;
            PayWholeUnits();
            lastSettledUnix = utcNow();
        }

        /// <summary>
        /// Pays the production earned while the game was not running. Call ONCE right after a game start has loaded the
        /// save (never after "Reload Last Save"). Elapsed UTC time since the saved settle timestamp, limited by the
        /// offline cap, is paid at the current rate (the same rate and calculator as online production).
        /// The timestamp is always moved to "now", so calling this again pays nothing more. Nothing is earned without a
        /// baseline timestamp, for a locked facility, robots without weapons, or negative elapsed time.
        /// The caller must save right afterwards (see OfflineStartup): wallet, remainder, statistics and timestamp are
        /// only durable together.
        /// </summary>
        public OfflineAward SettleOffline()
        {
            long now = utcNow();
            long previous = lastSettledUnix;
            lastSettledUnix = now; // also repairs a clock that was set back

            if (!facility.IsUnlocked) return OfflineAward.None();

            double cap = facility.Settings.OfflineCapSeconds;
            OfflineResult result = OfflineProductionCalculator.Calculate(rate, previous, now, cap, facility.Settings.OfflineEfficiency);
            if (!(result.Earned > 0d)) return OfflineAward.None();

            pending += result.Earned;
            double paid = PayWholeUnits();
            Statistics.RecordOfflinePortion(paid); // part of the total recorded by PayWholeUnits: not counted twice
            // Offline skill XP (Engineering/Robotics) comes from this SAME settled production, after the money was computed with the old bonuses.
            Produced?.Invoke(result.ProducedSeconds, result.ProducedSeconds * productiveRobots, true);

            double average = result.ProducedSeconds > 0d ? result.Earned / result.ProducedSeconds : 0d;
            return new OfflineAward(true, result.AwaySeconds, result.ProducedSeconds, cap, result.CapReached, paid, average);
        }

#if UNITY_EDITOR || DEBUG
        /// <summary>DEVELOPER TOOL: settles now, then pretends the last settle was <paramref name="secondsAgo"/> ago.</summary>
        public void DevRewindSettledTime(double secondsAgo)
        {
            Flush();
            lastSettledUnix = utcNow() - (long)Math.Max(0d, secondsAgo);
        }
#endif

        /// <summary>Settles and returns what must be saved.</summary>
        public ProductionSnapshot ExportSnapshot()
        {
            Flush();
            return new ProductionSnapshot(pending, lastSettledUnix, Statistics.LifetimeEarnings, Statistics.LifetimeOfflineEarnings);
        }

        /// <summary>
        /// Puts saved production state back. The runtime clock is re-based to "now", so nothing is paid for the time the
        /// game was not running (that is offline production, Task 6.5) and loading can never pay anything twice.
        /// </summary>
        public void ImportSnapshot(ProductionSnapshot snapshot)
        {
            snapshot = snapshot ?? ProductionSnapshot.Empty();

            pending = snapshot.Remainder;
            lastSettledUnix = snapshot.LastSettledUnixSeconds;
            Statistics.Set(snapshot.LifetimeEarnings, snapshot.LifetimeOfflineEarnings);

            lastClock = clock();
            lastPayoutClock = lastClock;
            rate = ComputeRate();
        }
    }
}
