using System;
using InfinityForge.Weapons;

namespace InfinityForge.Automation
{
    /// <summary>
    /// The single production formula for the automated shooting range. Plain C#, no scenes, no randomness.
    /// Online production (Task 6.4) and offline production (Task 6.5) both read MoneyPerSecond from here.
    ///
    /// Model for ONE robot on ONE target type (expected values, so no individual shots are simulated):
    ///   1. Modifiers (facility upgrades, robot bonuses, weapon upgrades later) are applied first, in one place.
    ///   2. Armor: each hit deals (weapon damage - target armor), but never less than 1 damage. A weapon that
    ///      itself deals less than 1 damage is not changed by armor (it keeps its own damage).
    ///   3. A weapon deals whole hits. Hits needed = ceil(health / damage per hit). The last hit usually deals
    ///      more than needed; that excess is overkill and is wasted, so raw DPS alone is not used.
    ///   4. Accuracy p is the chance a shot hits. Expected shots fired = hits needed / p.
    ///   5. Each shot takes 1 / fire rate seconds, so time to kill = expected shots / fire rate.
    ///   6. After the kill the robot waits for the respawn time. Cycle time = time to kill + respawn.
    ///   7. Money per second = reward / cycle time.
    /// Future mechanics (reload, critical hits) will extend steps 2 to 5 here, nowhere else.
    /// </summary>
    public static class ProductionCalculator
    {
        // Guards against floating point noise: 1.1 / 0.1 is 11.000000000000002, which must still mean 11 hits.
        private const double RelativeTolerance = 1e-12;

        public static ProductionResult Calculate(double damagePerShot, double shotsPerSecond, double accuracy,
            double targetHealth, double reward, double respawnSeconds, double targetArmor,
            ProductionModifiers modifiers = default)
        {
            double damage = damagePerShot * modifiers.DamageMultiplier;
            double fireRate = shotsPerSecond * modifiers.FireRateMultiplier;
            double hitChance = Clamp01(accuracy + modifiers.AccuracyBonus);
            double payout = reward * modifiers.RewardMultiplier * modifiers.ProductionMultiplier;
            double respawn = Math.Max(0d, respawnSeconds * modifiers.RespawnTimeMultiplier);

            if (!IsPositive(damage)) return ProductionResult.Invalid("The weapon deals no damage.");
            if (!IsPositive(fireRate)) return ProductionResult.Invalid("The weapon has no fire rate.");
            if (!IsPositive(hitChance)) return ProductionResult.Invalid("The robot cannot hit (accuracy is 0).");
            if (!IsPositive(targetHealth)) return ProductionResult.Invalid("The target has no health.");
            if (double.IsNaN(targetArmor) || double.IsInfinity(targetArmor)) return ProductionResult.Invalid("The target armor is not valid.");
            if (double.IsNaN(payout) || double.IsInfinity(payout) || payout < 0d) return ProductionResult.Invalid("The target reward is not valid.");
            if (double.IsNaN(respawn) || double.IsInfinity(respawn)) return ProductionResult.Invalid("The respawn time is not valid.");

            double armor = Math.Max(0d, targetArmor);
            double effectiveDamage = Math.Max(damage - armor, Math.Min(1d, damage));

            double ratio = targetHealth / effectiveDamage;
            double hits = Math.Max(1d, Math.Ceiling(ratio - Math.Max(1d, ratio) * RelativeTolerance));

            double totalDamage = hits * effectiveDamage;
            double overkill = Math.Max(0d, totalDamage - targetHealth);

            double shotsFired = hits / hitChance;
            double secondsToKill = shotsFired / fireRate;
            double cycle = secondsToKill + respawn;
            if (!IsPositive(cycle)) return ProductionResult.Invalid("The cycle time is not valid.");

            double killsPerSecond = 1d / cycle;

            return new ProductionResult(damage, effectiveDamage, fireRate, hitChance, hits, overkill, overkill / totalDamage,
                shotsFired, secondsToKill, respawn, cycle, killsPerSecond, payout, payout * killsPerSecond);
        }

        /// <summary>Target without armor.</summary>
        public static ProductionResult Calculate(double damagePerShot, double shotsPerSecond, double accuracy,
            double targetHealth, double reward, double respawnSeconds, ProductionModifiers modifiers = default)
            => Calculate(damagePerShot, shotsPerSecond, accuracy, targetHealth, reward, respawnSeconds, 0d, modifiers);

        public static ProductionResult Calculate(double damagePerShot, double shotsPerSecond, double accuracy,
            TargetDefinition target, ProductionModifiers modifiers = default)
        {
            if (target == null) return ProductionResult.Invalid("No target.");
            return Calculate(damagePerShot, shotsPerSecond, accuracy, target.health, target.reward,
                target.respawnSeconds, target.armor, modifiers);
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
