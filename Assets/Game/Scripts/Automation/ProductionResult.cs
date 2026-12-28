namespace InfinityForge.Automation
{
    /// <summary>
    /// Expected output of one robot working on one target type. All numbers are EXPECTED values (averages),
    /// so production never needs to simulate individual shots. Online play and offline progress both use
    /// MoneyPerSecond, so they cannot disagree.
    /// </summary>
    public readonly struct ProductionResult
    {
        /// <summary>False when the combination cannot produce anything (no damage, no fire rate, no accuracy, no target health).</summary>
        public readonly bool IsValid;
        public readonly string InvalidReason;

        /// <summary>Weapon damage per hit after modifiers, before the target's armor.</summary>
        public readonly double DamageBeforeArmor;

        /// <summary>Damage actually dealt per hit: damage minus armor, never below 1 (see ProductionCalculator).</summary>
        public readonly double EffectiveDamagePerShot;

        public readonly double EffectiveShotsPerSecond;
        public readonly double EffectiveAccuracy;

        /// <summary>Whole HITS needed to destroy one target (the last hit usually deals more damage than needed).</summary>
        public readonly double HitsToKill;

        /// <summary>Damage dealt beyond the target's health by the killing hit (wasted).</summary>
        public readonly double OverkillDamage;

        /// <summary>Wasted share of all damage dealt to one target (0 to 1).</summary>
        public readonly double OverkillFraction;

        /// <summary>Expected shots FIRED per target: hits needed divided by accuracy.</summary>
        public readonly double ExpectedShotsPerKill;

        public readonly double SecondsToKill;
        public readonly double RespawnSeconds;

        /// <summary>Time for one full round: shooting the target, then waiting for the replacement.</summary>
        public readonly double CycleSeconds;

        public readonly double KillsPerSecond;
        public readonly double RewardPerKill;
        public readonly double MoneyPerSecond;

        public ProductionResult(double damageBeforeArmor, double effectiveDamage, double effectiveShotsPerSecond,
            double effectiveAccuracy, double hitsToKill, double overkillDamage, double overkillFraction,
            double expectedShotsPerKill, double secondsToKill, double respawnSeconds, double cycleSeconds,
            double killsPerSecond, double rewardPerKill, double moneyPerSecond)
        {
            IsValid = true;
            InvalidReason = null;
            DamageBeforeArmor = damageBeforeArmor;
            EffectiveDamagePerShot = effectiveDamage;
            EffectiveShotsPerSecond = effectiveShotsPerSecond;
            EffectiveAccuracy = effectiveAccuracy;
            HitsToKill = hitsToKill;
            OverkillDamage = overkillDamage;
            OverkillFraction = overkillFraction;
            ExpectedShotsPerKill = expectedShotsPerKill;
            SecondsToKill = secondsToKill;
            RespawnSeconds = respawnSeconds;
            CycleSeconds = cycleSeconds;
            KillsPerSecond = killsPerSecond;
            RewardPerKill = rewardPerKill;
            MoneyPerSecond = moneyPerSecond;
        }

        private ProductionResult(string reason)
        {
            IsValid = false;
            InvalidReason = reason;
            DamageBeforeArmor = 0d;
            EffectiveDamagePerShot = 0d;
            EffectiveShotsPerSecond = 0d;
            EffectiveAccuracy = 0d;
            HitsToKill = 0d;
            OverkillDamage = 0d;
            OverkillFraction = 0d;
            ExpectedShotsPerKill = 0d;
            SecondsToKill = 0d;
            RespawnSeconds = 0d;
            CycleSeconds = 0d;
            KillsPerSecond = 0d;
            RewardPerKill = 0d;
            MoneyPerSecond = 0d;
        }

        public static ProductionResult Invalid(string reason) => new ProductionResult(reason);

        /// <summary>Damage removed from each hit by the target's armor.</summary>
        public double ArmorReductionPerHit => DamageBeforeArmor - EffectiveDamagePerShot;

        public double MoneyPerHour => MoneyPerSecond * 3600d;

        /// <summary>
        /// Expected money over a period. Linear in time, so settling in several steps (every frame online, or one
        /// big step for offline time) gives the same total.
        /// </summary>
        public double MoneyOver(double seconds) => seconds > 0d ? MoneyPerSecond * seconds : 0d;
    }
}
