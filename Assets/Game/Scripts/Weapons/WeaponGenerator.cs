using System;
using InfinityForge.Utilities;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Plain C# generator for weapon instances. All balance numbers come from WeaponGenerationConfig,
    /// all randomness from the injected IRandomSource.
    /// Rolled value = definition base * item level multiplier * rarity roll multiplier.
    /// </summary>
    public sealed class WeaponGenerator
    {
        private readonly WeaponGenerationConfig config;
        private readonly IRandomSource random;

        public WeaponGenerator(WeaponGenerationConfig config, IRandomSource random)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Picks a rarity using the configured drop weights.</summary>
        public Rarity RollRarity() => RollRarity(0d);

        /// <summary>
        /// Rarity roll with the character's rarity weighting bonus B (Luck, talents). Weights are w_i x (1 + Beff)^i (i = rarity index, Common 0),
        /// normalised by their sum, so probabilities always sum to 1, B = 0 reproduces the configured weights exactly, and the drop CHANCE is unaffected.
        /// </summary>
        public Rarity RollRarity(double rarityBonus)
        {
            if (rarityBonus > 0d) return RollWeighted(rarityBonus);
            double total = config.TotalDropWeight();
            if (total <= 0d) throw new InvalidOperationException("All rarity drop weights are zero.");

            double pick = random.NextDouble() * total;
            RarityTier last = null;
            for (int i = 0; i < config.tiers.Count; i++)
            {
                RarityTier tier = config.tiers[i];
                if (tier.dropWeight <= 0d) continue;
                last = tier;
                pick -= tier.dropWeight;
                if (pick < 0d) return tier.rarity;
            }
            return last.rarity; // only reached through floating point rounding
        }

        private Rarity RollWeighted(double rarityBonus)
        {
            double softCap = InfinityForge.Progression.BalanceRuntime.Current.rarityBonusSoftCap;
            double factor = 1d + InfinityForge.Progression.StatMath.EffectiveRarityBonus(rarityBonus, softCap);
            double total = 0d;
            for (int i = 0; i < config.tiers.Count; i++) total += AdjustedWeight(config.tiers[i], factor);
            if (total <= 0d || double.IsNaN(total) || double.IsInfinity(total)) return RollRarity(0d);

            double pick = random.NextDouble() * total;
            RarityTier last = null;
            for (int i = 0; i < config.tiers.Count; i++)
            {
                double w = AdjustedWeight(config.tiers[i], factor);
                if (w <= 0d) continue;
                last = config.tiers[i];
                pick -= w;
                if (pick < 0d) return last.rarity;
            }
            return last.rarity;
        }

        private static double AdjustedWeight(RarityTier tier, double factor)
        {
            if (tier.dropWeight <= 0d) return 0d;
            double w = tier.dropWeight * Math.Pow(factor, (int)tier.rarity);
            return double.IsNaN(w) || double.IsInfinity(w) ? 0d : w;
        }

        public WeaponInstance GenerateRandom(WeaponDefinition definition, int itemLevel)
            => Generate(definition, RollRarity(), itemLevel);

        public WeaponInstance GenerateRandom(WeaponDefinition definition, int itemLevel, double rarityBonus)
            => Generate(definition, RollRarity(rarityBonus), itemLevel);

        public WeaponInstance Generate(WeaponDefinition definition, Rarity rarity, int itemLevel)
            => GenerateWithQualities(definition, rarity, itemLevel, random.NextDouble(), random.NextDouble());

        /// <summary>
        /// Generates a weapon with chosen roll qualities (0 = worst, 1 = best within the rarity).
        /// Used for fixed weapons such as the starter pistol (0.5 = average roll).
        /// </summary>
        public WeaponInstance GenerateWithQualities(WeaponDefinition definition, Rarity rarity, int itemLevel,
            double damageQuality, double fireRateQuality)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            int level = config.ClampItemLevel(itemLevel);
            RarityTier tier = config.GetTier(rarity);

            damageQuality = Math.Max(0d, Math.Min(1d, damageQuality));
            fireRateQuality = Math.Max(0d, Math.Min(1d, fireRateQuality));

            double damageRoll = Lerp(tier.minRollMultiplier, tier.maxRollMultiplier, damageQuality);
            double fireRateRawRoll = Lerp(tier.minRollMultiplier, tier.maxRollMultiplier, fireRateQuality);
            double fireRateRoll = Math.Max(0.1d, 1d + (fireRateRawRoll - 1d) * config.fireRateRollStrength);

            double damage = definition.baseDamage * config.DamageLevelMultiplier(level) * damageRoll;
            double shotsPerSecond = definition.baseShotsPerSecond * config.FireRateLevelMultiplier(level) * fireRateRoll;

            return new WeaponInstance(
                Guid.NewGuid().ToString("N"), definition.id, rarity, level,
                damage, shotsPerSecond, damageQuality, fireRateQuality);
        }

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
