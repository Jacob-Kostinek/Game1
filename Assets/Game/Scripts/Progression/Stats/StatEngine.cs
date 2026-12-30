using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    /// <summary>A source of bonuses (attributes, training, skills, talents, later: armor, pets, research ...). Providers only LIST bonuses; the engine does all the maths.</summary>
    public interface IBonusProvider
    {
        void Collect(List<StatBonus> into);
    }

    /// <summary>Values the engine needs that live in scene data (for example the player's health set in the Inspector).</summary>
    public sealed class StatBases
    {
        public double maxHealth = 100d;
    }

    /// <summary>One line of the "bonus sources" view.</summary>
    public readonly struct BonusLine
    {
        public readonly BonusSource source;
        public readonly string name;
        public readonly BonusKind kind;
        public readonly double value;
        public BonusLine(BonusSource source, string name, BonusKind kind, double value) { this.source = source; this.name = name; this.kind = kind; this.value = value; }
    }

    /// <summary>
    /// THE statistics engine. One cached calculation for combat, the character page, inventory comparisons, upgrade and talent previews, skill bonuses and
    /// automation projections.
    ///
    /// AUTHORITATIVE CALCULATION ORDER (per stat, per weapon category):
    ///   1. base value (e.g. 1 for multipliers, 0.05 crit chance, the player's base health)
    ///   2. + all FLAT bonuses
    ///   3. x (1 + sum of ADDITIVE bonuses of source A) x (1 + sum of ADDITIVE bonuses of source B) ...   (one pool per source: attributes, training, skills, skill milestones, talents, future sources)
    ///   4. x (1 + sum of the bonuses sharing a MULTIPLIER layer) for every layer (major talents each have their own layer)
    ///   5. + all POINTS bonuses (percentage points / flat results, added after all multipliers)
    ///   6. caps and diminishing returns (see ProgressionBalance): crit chance clamp, crit damage clamp, soft caps for movement and attack speed,
    ///      regeneration limit, training discount cap, finite-number guard. Damage and money are NOT capped (only kept finite).
    /// Every bonus is collected exactly once from exactly one provider, so nothing can be applied twice. Weapon-category bonuses (mastery) are only
    /// collected for that category. Results are cached until <see cref="Invalidate"/>.
    /// </summary>
    public sealed class StatEngine
    {
        public const int MaxCategories = 8;

        private readonly List<IBonusProvider> providers = new List<IBonusProvider>();
        private readonly List<StatBonus> all = new List<StatBonus>(128);
        private readonly List<StatBonus> scratch = new List<StatBonus>(128);
        private readonly double[] cache = new double[(MaxCategories + 1) * StatInfo.Count];
        private readonly bool[] valid = new bool[(MaxCategories + 1) * StatInfo.Count];
        private bool collected;
        private int version;

        public StatBases Bases { get; } = new StatBases();
        public Func<ProgressionBalance> BalanceSource { get; set; } = () => BalanceRuntime.Current;

        /// <summary>Raised after Invalidate (UI refresh, regen/health re-apply). Never raised while computing.</summary>
        public event Action Changed;

        /// <summary>Increases whenever the cache is invalidated (cheap change detection for UI).</summary>
        public int Version => version;

        public void AddProvider(IBonusProvider provider) { if (provider != null && !providers.Contains(provider)) providers.Add(provider); Invalidate(); }
        public void ClearProviders() { providers.Clear(); Invalidate(); }

        public void Invalidate()
        {
            collected = false;
            Array.Clear(valid, 0, valid.Length);
            version++;
            Changed?.Invoke();
        }

        private void EnsureCollected()
        {
            if (collected) return;
            all.Clear();
            for (int i = 0; i < providers.Count; i++) providers[i].Collect(all);
            collected = true;
        }

        private static int Slot(int category) => (category < 0 || category >= MaxCategories) ? 0 : category + 1;

        /// <summary>Final value of a stat. category = WeaponCategory number, or -1 for "no particular weapon". Cached; allocation-free after the first call.</summary>
        public double Get(StatId stat, int category = -1)
        {
            int idx = Slot(category) * StatInfo.Count + (int)stat;
            if (valid[idx]) return cache[idx];
            EnsureCollected();
            double v = Evaluate(all, null, stat, category, Bases, BalanceSource(), this);
            cache[idx] = v; valid[idx] = true;
            return v;
        }

        /// <summary>Value if the extra bonuses were also present (upgrade, talent and attribute previews). Does not touch the cache.</summary>
        public double GetWith(StatId stat, IList<StatBonus> extras, int category = -1)
        {
            EnsureCollected();
            scratch.Clear();
            scratch.AddRange(all);
            if (extras != null) for (int i = 0; i < extras.Count; i++) scratch.Add(extras[i]);
            return Evaluate(scratch, null, stat, category, Bases, BalanceSource(), null);
        }

        /// <summary>Lists every bonus that affects a stat (the "bonus sources" view).</summary>
        public void GetSources(StatId stat, int category, List<BonusLine> into)
        {
            EnsureCollected();
            for (int i = 0; i < all.Count; i++)
            {
                StatBonus b = all[i];
                if (b.stat != stat || (b.category >= 0 && b.category != category)) continue;
                into.Add(new BonusLine(b.source, b.name, b.kind, b.value));
            }
        }

        public static double BaseValue(StatId stat, StatBases bases, ProgressionBalance bal)
        {
            switch (stat)
            {
                case StatId.CritChance: return bal.baseCritChance;
                case StatId.CritDamage: return bal.baseCritMultiplier;
                case StatId.MaxHealth: return bases != null ? bases.maxHealth : 100d;
                case StatId.Defense:
                case StatId.HealthRegen:
                case StatId.RarityWeighting:
                case StatId.RobotAccuracy:
                case StatId.RobotFireRate:
                case StatId.TargetRewards:
                case StatId.TrainingDiscount:
                case StatId.CraftingEfficiency:
                case StatId.EnhancementEfficiency:
                    return 0d;
                default: return 1d;
            }
        }

        private static readonly double[] poolSum = new double[16];
        private static readonly bool[] poolUsed = new bool[16];

        /// <summary>Pure evaluation (also used by the balancing simulator with hand-built bonus lists).</summary>
        public static double Evaluate(List<StatBonus> bonuses, object unused, StatId stat, int category, StatBases bases, ProgressionBalance bal, StatEngine engine)
        {
            double flat = 0d, points = 0d;
            Array.Clear(poolSum, 0, poolSum.Length); Array.Clear(poolUsed, 0, poolUsed.Length);
            double layerProduct = 1d;
            bool anyLayer = false;
            Dictionary<string, double> layers = null;

            for (int i = 0; i < bonuses.Count; i++)
            {
                StatBonus b = bonuses[i];
                if (b.stat != stat) continue;
                if (b.category >= 0 && b.category != category) continue;
                if (double.IsNaN(b.value) || double.IsInfinity(b.value)) continue;
                switch (b.kind)
                {
                    case BonusKind.Flat: flat += b.value; break;
                    case BonusKind.Points: points += b.value; break;
                    case BonusKind.Additive: { int s = (int)b.source & 15; poolSum[s] += b.value; poolUsed[s] = true; break; }
                    case BonusKind.Multiplier:
                        {
                            if (layers == null) layers = new Dictionary<string, double>();
                            string key = b.layer ?? b.name ?? "layer";
                            layers.TryGetValue(key, out double cur);
                            layers[key] = cur + b.value;
                            anyLayer = true;
                            break;
                        }
                }
            }

            double mult = 1d;
            for (int s = 0; s < poolSum.Length; s++) if (poolUsed[s]) mult *= Math.Max(0d, 1d + poolSum[s]);
            if (anyLayer) foreach (var kv in layers) layerProduct *= Math.Max(0d, 1d + kv.Value);

            double value = (BaseValue(stat, bases, bal) + flat) * mult * layerProduct + points;
            return ApplyCaps(stat, value, bal, engine, bases, bonuses, category);
        }

        private static double ApplyCaps(StatId stat, double v, ProgressionBalance bal, StatEngine engine, StatBases bases, List<StatBonus> bonuses, int category)
        {
            if (double.IsNaN(v)) v = BaseValue(stat, bases, bal);
            if (double.IsInfinity(v)) v = v > 0d ? bal.generalMultiplierCap : 0d;
            switch (stat)
            {
                case StatId.CritChance: return Math.Min(bal.critChanceCap, Math.Max(0d, v));
                case StatId.CritDamage: return Math.Min(bal.critMultiplierCap, Math.Max(1d, v));
                case StatId.MoveSpeed: return Math.Max(0.1d, StatMath.Soft(v, bal.moveSpeedSoftStart, bal.moveSpeedSoftRange));
                case StatId.AttackSpeed: return Math.Max(0.05d, StatMath.Soft(v, bal.attackSpeedSoftStart, bal.attackSpeedSoftRange));
                case StatId.TrainingDiscount: return Math.Min(bal.trainingDiscountCap, Math.Max(0d, v));
                case StatId.MaxHealth: return Math.Min(bal.generalMultiplierCap * 100d, Math.Max(1d, v));
                case StatId.HealthRegen:
                    {
                        double max = engine != null ? engine.Get(StatId.MaxHealth, category) : Evaluate(bonuses, null, StatId.MaxHealth, category, bases, bal, null);
                        return Math.Min(Math.Max(0d, v), max * bal.regenMaxFractionPerSecond);
                    }
                case StatId.RobotAccuracy: case StatId.RobotFireRate: case StatId.TargetRewards: case StatId.RarityWeighting:
                    return Math.Max(0d, v);
                default: return Math.Min(bal.generalMultiplierCap, Math.Max(0d, v));
            }
        }

        /// <summary>True when a stat is at (or beyond) a cap, so extra bonuses give nothing. Used for warnings before the player spends points.</summary>
        public bool IsCapped(StatId stat, int category = -1)
        {
            ProgressionBalance bal = BalanceSource();
            double v = Get(stat, category);
            switch (stat)
            {
                case StatId.CritChance: return v >= bal.critChanceCap - 1e-9;
                case StatId.CritDamage: return v >= bal.critMultiplierCap - 1e-9;
                case StatId.TrainingDiscount: return v >= bal.trainingDiscountCap - 1e-9;
                case StatId.MoveSpeed: return v >= bal.moveSpeedSoftStart + bal.moveSpeedSoftRange * 0.98d;
                case StatId.AttackSpeed: return v >= bal.attackSpeedSoftStart + bal.attackSpeedSoftRange * 0.98d;
                case StatId.HealthRegen: return v >= Get(StatId.MaxHealth, category) * bal.regenMaxFractionPerSecond - 1e-9;
                default: return false;
            }
        }
    }
}
