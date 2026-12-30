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
        private readonly double productionBonus;

        /// <summary>All values are bonuses: 0.25 = +25%. respawnReduction 0.2 = respawn takes 20% less time. accuracyBonus 0.05 = +5 percentage points.</summary>
        public ProductionModifiers(double damageBonus = 0d, double fireRateBonus = 0d, double accuracyBonus = 0d,
            double rewardBonus = 0d, double respawnReduction = 0d, double productionBonus = 0d)
        {
            this.productionBonus = productionBonus;
            this.damageBonus = damageBonus;
            this.fireRateBonus = fireRateBonus;
            this.accuracyBonus = accuracyBonus;
            this.rewardBonus = rewardBonus;
            this.respawnReduction = respawnReduction;
        }

        public double DamageMultiplier => 1d + damageBonus;
        public double FireRateMultiplier => 1d + fireRateBonus;
        public double AccuracyBonus => accuracyBonus;

        /// <summary>Facility-wide production multiplier from character bonuses (Engineering attribute, skills, talents). A separate factor on the payout; 1 = none.</summary>
        public double ProductionMultiplier => 1d + productionBonus;

        /// <summary>
        /// Adds the character's AUTOMATION bonuses (never the player's damage, attack speed or crit) to these facility modifiers. Fire rate, accuracy and
        /// reward bonuses add to the facility upgrades' bonuses; production is its own multiplier. Robot accuracy stays below <paramref name="accuracyLimit"/>
        /// (cap minus the robots' base accuracy), the same cap the accuracy upgrade obeys.
        /// </summary>
        public ProductionModifiers WithExternal(ExternalProductionBonus bonus, double accuracyLimit)
        {
            double accuracy = accuracyBonus + bonus.accuracyPoints;
            double limit = System.Math.Max(accuracyBonus, accuracyLimit);   // never lowers what the facility upgrades already give
            return new ProductionModifiers(damageBonus, fireRateBonus + bonus.fireRateBonus, System.Math.Min(accuracy, limit),
                rewardBonus + bonus.rewardBonus, respawnReduction, productionBonus + bonus.productionBonus);
        }
        public double RewardMultiplier => 1d + rewardBonus;

        /// <summary>Multiplier for the respawn time, never below 0.</summary>
        public double RespawnTimeMultiplier => respawnReduction >= 1d ? 0d : 1d - respawnReduction;
    }
}

namespace InfinityForge.Automation
{
    /// <summary>Character-derived automation bonuses handed to the facility (0 = none). Plain values, no references to the character systems.</summary>
    public readonly struct ExternalProductionBonus
    {
        public readonly double fireRateBonus, accuracyPoints, rewardBonus, productionBonus;
        public ExternalProductionBonus(double fireRateBonus, double accuracyPoints, double rewardBonus, double productionBonus)
        {
            this.fireRateBonus = Valid(fireRateBonus); this.accuracyPoints = Valid(accuracyPoints); this.rewardBonus = Valid(rewardBonus); this.productionBonus = Valid(productionBonus);
        }
        private static double Valid(double v) => double.IsNaN(v) || double.IsInfinity(v) || v < 0d ? 0d : v;
    }
}
