using System;

namespace InfinityForge.Progression
{
    /// <summary>
    /// The Phase 7 character XP curve. XP per level is a geometric (log-linear) interpolation between the balance anchors, solved segment by segment so the
    /// cumulative XP at every anchor level is EXACT (rounding remainders are put on the last level of the segment), non-decreasing, and continuous.
    /// Above the last anchor the XP per level grows by xpTailGrowth (only used when the level cap is raised). Pure C#.
    /// </summary>
    public sealed class CharacterXpCurve : ILevelCurve
    {
        private readonly int maxLevel;
        private readonly long[] perLevel;      // index L = XP from level L to L+1 (index 0 unused)
        private readonly long[] cumulative;    // index L = total XP needed to reach level L

        public int MaxLevel => maxLevel;

        public CharacterXpCurve(ProgressionBalance balance, int levelCapOverride = 0)
        {
            if (balance == null) throw new ArgumentNullException(nameof(balance));
            balance.Validate();
            maxLevel = Math.Max(2, levelCapOverride > 0 ? levelCapOverride : balance.levelCap);

            int[] levels = balance.xpAnchorLevels;
            long[] totals = balance.xpAnchorTotals;
            int last = levels[levels.Length - 1];
            int table = Math.Max(maxLevel, last) + 1;
            perLevel = new long[table + 1];
            cumulative = new long[table + 1];

            double xAtAnchor = balance.firstLevelXp;
            for (int s = 0; s + 1 < levels.Length; s++)
            {
                int a = levels[s], b = levels[s + 1], n = b - a;
                double delta = (double)(totals[s + 1] - totals[s]);
                double ua = Math.Log(Math.Max(1d, xAtAnchor));
                // log-linear growth from x(a) = exp(ua) to x(b) = exp(ub); find ub so the sum of x(L) for L = a..b-1 equals delta
                double ub = SolveEnd(ua, n, delta);
                double[] raw = new double[n];
                double sum = 0d;
                for (int k = 0; k < n; k++)
                {
                    raw[k] = Math.Exp(ua + (ub - ua) * k / n);
                    sum += raw[k];
                }
                long assigned = 0L;
                for (int k = 0; k < n; k++)
                {
                    long v = Math.Max(1L, (long)Math.Round(raw[k] * (delta / sum)));
                    perLevel[a + k] = v;
                    assigned += v;
                }
                long remainder = (long)Math.Round(delta) - assigned;       // rounding: put it on the last level of the segment
                perLevel[a + n - 1] = Math.Max(1L, perLevel[a + n - 1] + remainder);
                xAtAnchor = Math.Exp(ub);
            }

            // above the last anchor
            double x = Math.Max(1d, perLevel[last - 1]);
            for (int L = last; L < perLevel.Length; L++)
            {
                x *= balance.xpTailGrowth;
                perLevel[L] = x >= long.MaxValue / 8d ? long.MaxValue / 8L : (long)Math.Round(x);
            }
            // never let XP per level go down (a safety net; the solved segments are already non-decreasing for the defaults)
            for (int L = 2; L < perLevel.Length; L++) if (perLevel[L] < perLevel[L - 1]) perLevel[L] = perLevel[L - 1];

            cumulative[1] = 0L;
            for (int L = 2; L < cumulative.Length; L++)
            {
                long add = perLevel[L - 1];
                cumulative[L] = cumulative[L - 1] > long.MaxValue / 2 - add ? long.MaxValue / 2 : cumulative[L - 1] + add;
            }
        }

        // Finds ub >= ua such that sum_{k=0}^{n-1} exp(ua + (ub-ua) k/n) == delta (bisection; the sum increases with ub).
        private static double SolveEnd(double ua, int n, double delta)
        {
            double lo = ua, hi = ua + 40d;
            if (SumFor(ua, ua, n) >= delta) return ua;       // even flat XP per level already exceeds the target: keep it flat
            for (int i = 0; i < 200; i++)
            {
                double mid = 0.5d * (lo + hi);
                if (SumFor(ua, mid, n) < delta) lo = mid; else hi = mid;
            }
            return 0.5d * (lo + hi);
        }

        private static double SumFor(double ua, double ub, int n)
        {
            double sum = 0d;
            for (int k = 0; k < n; k++) sum += Math.Exp(ua + (ub - ua) * k / n);
            return sum;
        }

        public long XpToNextLevel(int level)
        {
            if (level < 1) level = 1;
            if (level >= maxLevel) return 0L;
            return level < perLevel.Length ? perLevel[level] : perLevel[perLevel.Length - 1];
        }

        /// <summary>Total XP needed to reach the given level (level 1 = 0).</summary>
        public long CumulativeXp(int level)
        {
            if (level <= 1) return 0L;
            if (level >= cumulative.Length) return cumulative[cumulative.Length - 1];
            return cumulative[level];
        }

        /// <summary>The level a total XP amount corresponds to (capped at MaxLevel).</summary>
        public int LevelForXp(long totalXp)
        {
            int level = 1;
            while (level < maxLevel && totalXp >= CumulativeXp(level + 1)) level++;
            return level;
        }
    }

    /// <summary>The pre-Phase-7 curve (100 x 1.12^(L-1), cap 100). Kept ONLY to work out which level an old save had, so migration never lowers a level.</summary>
    public sealed class LegacyLevelCurve : ILevelCurve
    {
        private readonly double baseXp, growth;
        private readonly int cap;
        public int MaxLevel => cap;
        public LegacyLevelCurve(double baseXp = 100d, double growth = 1.12d, int cap = 100) { this.baseXp = baseXp; this.growth = growth; this.cap = Math.Max(1, cap); }

        public long XpToNextLevel(int level)
        {
            if (level < 1) level = 1;
            if (level >= cap) return 0L;
            double xp = baseXp * Math.Pow(growth, level - 1);
            return double.IsNaN(xp) || xp >= long.MaxValue / 4d ? long.MaxValue / 4L : Math.Max(1L, (long)Math.Round(xp));
        }
    }
}
