namespace InfinityForge.Automation
{
    /// <summary>
    /// Everything that can change a robot's output apart from the weapon, robot base accuracy and target:
    /// facility upgrades, robot bonuses, individual weapon upgrades (later), critical hits and reload (later,
    /// they will become further fields here). The default value changes nothing, so "no modifiers" is just default.
    /// Permanent CHARACTER training is deliberately NOT part of this: it does not apply to robots.
    /// </summary>
    public readonly struct ProductionModifiers
    {
        private readonly double damageBonus;
        private readonly double fireRateBonus;
        private readonly double accuracyBonus;
        private readonly double rewardBonus;
        private readonly double respawnReduction;

        /// <summary>All values are bonuses: 0.25 = +25%. respawnReduction 0.2 = respawn takes 20% less time. accuracyBonus 0.05 = +5 percentage points.</summary>
        public ProductionModifiers(double damageBonus = 0d, double fireRateBonus = 0d, double accuracyBonus = 0d,
            double rewardBonus = 0d, double respawnReduction = 0d)
        {
            this.damageBonus = damageBonus;
            this.fireRateBonus = fireRateBonus;
            this.accuracyBonus = accuracyBonus;
            this.rewardBonus = rewardBonus;
            this.respawnReduction = respawnReduction;
        }

        public double DamageMultiplier => 1d + damageBonus;
        public double FireRateMultiplier => 1d + fireRateBonus;
        public double AccuracyBonus => accuracyBonus;
        public double RewardMultiplier => 1d + rewardBonus;

        /// <summary>Multiplier for the respawn time, never below 0.</summary>
        public double RespawnTimeMultiplier => respawnReduction >= 1d ? 0d : 1d - respawnReduction;
    }
}
