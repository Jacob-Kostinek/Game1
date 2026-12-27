using System;
using InfinityForge.Weapons;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The single production formula for the automated shooting range. Plain C#, no scenes, no randomness.
    /// Online production (Task 6.4) and offline production (Task 6.5) both read MoneyPerSecond from here.
    ///
    /// Model for ONE robot on ONE target type (expected values, so no individual shots are simulated):
    ///   1. A weapon deals whole shots of damage d. Hits needed = ceil(health / d). The last hit usually
    ///      deals more than needed; that excess is overkill and is wasted, so raw DPS alone is not used.
    ///   2. Accuracy p is the chance a shot hits. Expected shots fired = hits needed / p.
    ///   3. Each shot takes 1 / fire rate seconds, so time to kill = expected shots / fire rate.
    ///   4. After the kill the robot waits for the respawn time. Cycle time = time to kill + respawn.
    ///   5. Money per second = reward / cycle time.
    /// Modifiers (facility upgrades, robot bonuses, weapon upgrades later) are applied in one place, first.
    /// Future mechanics (reload, critical hits) will extend steps 1 to 3 here, nowhere else.
    /// </summary>
    public static class ProductionCalculator
    {
        // Guards against floating point noise: 1.1 / 0.1 is 11.000000000000002, which must still mean 11 hits.
        private const double RelativeTolerance = 1e-12;

        public static ProductionResult Calculate(double damagePerShot, double shotsPerSecond, double accuracy,
            double targetHealth, double reward, double respawnSeconds, ProductionModifiers modifiers = default)
        {
            double damage = damagePerShot * modifiers.DamageMultiplier;
            double fireRate = shotsPerSecond * modifiers.FireRateMultiplier;
            double hitChance = Clamp01(accuracy + modifiers.AccuracyBonus);
            double payout = reward * modifiers.RewardMultiplier;
            double respawn = Math.Max(0d, respawnSeconds * modifiers.RespawnTimeMultiplier);

            if (!IsPositive(damage)) return ProductionResult.Invalid("The weapon deals no damage.");
            if (!IsPositive(fireRate)) return ProductionResult.Invalid("The weapon has no fire rate.");
            if (!IsPositive(hitChance)) return ProductionResult.Invalid("The robot cannot hit (accuracy is 0).");
            if (!IsPositive(targetHealth)) return ProductionResult.Invalid("The target has no health.");
            if (double.IsNaN(payout) || double.IsInfinity(payout) || payout < 0d) return ProductionResult.Invalid("The target reward is not valid.");
            if (double.IsNaN(respawn) || double.IsInfinity(respawn)) return ProductionResult.Invalid("The respawn time is not valid.");

            double ratio = targetHealth / damage;
            double hits = Math.Max(1d, Math.Ceiling(ratio - Math.Max(1d, ratio) * RelativeTolerance));

            double totalDamage = hits * damage;
            double overkill = Math.Max(0d, totalDamage - targetHealth);

            double shotsFired = hits / hitChance;
            double secondsToKill = shotsFired / fireRate;
            double cycle = secondsToKill + respawn;
            if (!IsPositive(cycle)) return ProductionResult.Invalid("The cycle time is not valid.");

            double killsPerSecond = 1d / cycle;

            return new ProductionResult(damage, fireRate, hitChance, hits, overkill, overkill / totalDamage,
                shotsFired, secondsToKill, respawn, cycle, killsPerSecond, payout, payout * killsPerSecond);
        }

        public static ProductionResult Calculate(double damagePerShot, double shotsPerSecond, double accuracy,
            TargetDefinition target, ProductionModifiers modifiers = default)
        {
            if (target == null) return ProductionResult.Invalid("No target.");
            return Calculate(damagePerShot, shotsPerSecond, accuracy, target.health, target.reward, target.respawnSeconds, modifiers);
        }

        /// <summary>Uses a weapon's BASE stats (no character training: robots do not get it).</summary>
        public static ProductionResult Calculate(WeaponStats weapon, double accuracy, TargetDefinition target,
            ProductionModifiers modifiers = default)
            => Calculate(weapon.Damage, weapon.ShotsPerSecond, accuracy, target, modifiers);

        private static bool IsPositive(double value) => value > 0d && !double.IsNaN(value) && !double.IsInfinity(value);

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value)) return 0d;
            return value < 0d ? 0d : (value > 1d ? 1d : value);
        }
    }
}
