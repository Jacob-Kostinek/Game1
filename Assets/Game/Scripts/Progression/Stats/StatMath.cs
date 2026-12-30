using System;

namespace InfinityForge.Progression
{
    /// <summary>Pure formulas shared by combat, previews, comparisons and the balancing tools. Nothing here touches Unity.</summary>
    public static class StatMath
    {
        /// <summary>Linear up to start, then diminishing towards start + range (never reaches it): y = s + d * r / (r + d), d = x - s.</summary>
        public static double Soft(double x, double start, double range)
        {
            if (double.IsNaN(x)) return start;
            if (x <= start || range <= 0d) return x <= start ? x : start;
            double d = x - start;
            if (double.IsInfinity(d)) return start + range;
            return start + d * range / (range + d);
        }

        // ---- critical hits ----

        /// <summary>One roll per valid damaging hit. u is a uniform number in [0,1).</summary>
        public static bool RollCrit(double chance, double u) => chance > 0d && u < chance;

        public static double ApplyCrit(double damage, double multiplier) => damage * Math.Max(1d, multiplier);

        /// <summary>Average damage multiplier over many hits: 1 + chance x (multiplier - 1).</summary>
        public static double ExpectedCritFactor(double chance, double multiplier)
        {
            chance = Math.Min(1d, Math.Max(0d, chance));
            return 1d + chance * (Math.Max(1d, multiplier) - 1d);
        }

        // ---- defense ----

        /// <summary>Damage reduction = defense / (defense + constant), never above maxReduction and never negative.</summary>
        public static double DamageReduction(double defense, double constant, double maxReduction)
        {
            if (!(defense > 0d) || double.IsNaN(defense)) return 0d;
            if (double.IsInfinity(defense)) return maxReduction;
            double r = defense / (defense + Math.Max(1e-9, constant));
            return Math.Min(Math.Max(0d, maxReduction), Math.Max(0d, r));
        }

        public static double MitigatedDamage(double incoming, double reduction)
        {
            if (!(incoming > 0d) || double.IsNaN(incoming)) return 0d;
            return incoming * (1d - Math.Min(1d, Math.Max(0d, reduction)));
        }

        /// <summary>Effective health = max health / (1 - reduction): how much raw damage the character can absorb.</summary>
        public static double EffectiveHealth(double maxHealth, double reduction) => maxHealth / Math.Max(1e-9, 1d - reduction);

        // ---- rarity weighting ----

        /// <summary>B_eff = B / (1 + B / softCap). Approaches softCap, never exceeds it, 0 stays 0.</summary>
        public static double EffectiveRarityBonus(double bonus, double softCap)
        {
            if (!(bonus > 0d) || double.IsNaN(bonus)) return 0d;
            if (double.IsInfinity(bonus)) return softCap;
            return bonus / (1d + bonus / Math.Max(1e-9, softCap));
        }

        /// <summary>
        /// Adjusted rarity weights: w'_i = w_i x (1 + B_eff)^i, where i is the tier index (Common = 0 ... Divine = 6). With B = 0 the result equals the
        /// input exactly. The generator normalises by the total, so probabilities always sum to 1 and every rarity above Common gains relative likelihood
        /// without percentage points being added by hand. Weights are finite and non-negative for any input.
        /// </summary>
        public static void AdjustedWeights(double[] baseWeights, double bonus, double softCap, double[] result)
        {
            double beff = EffectiveRarityBonus(bonus, softCap);
            double factor = 1d + beff;
            double m = 1d;
            for (int i = 0; i < baseWeights.Length; i++)
            {
                double w = baseWeights[i];
                result[i] = w > 0d && !double.IsNaN(w) && !double.IsInfinity(w) ? w * m : 0d;
                m *= factor;
            }
        }

        /// <summary>Probabilities (sum 1) for the given weights; all zero input returns all zero.</summary>
        public static void Normalize(double[] weights, double[] probabilities)
        {
            double total = 0d;
            for (int i = 0; i < weights.Length; i++) total += weights[i];
            for (int i = 0; i < weights.Length; i++) probabilities[i] = total > 0d ? weights[i] / total : 0d;
        }

        // ---- respec cost ----

        public static double RespecCost(double baseCost, int characterLevel, double exponent, int freeUntilLevel)
        {
            if (characterLevel <= freeUntilLevel) return 0d;
            double cost = baseCost * Math.Pow(Math.Max(1, characterLevel), exponent);
            return double.IsNaN(cost) || double.IsInfinity(cost) ? 0d : Math.Round(cost);
        }
    }
}
