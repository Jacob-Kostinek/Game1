using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    /// <summary>
    /// Attribute points: earned from the character level (derived, so a point can never be granted twice and old characters get theirs retroactively),
    /// allocated by the player. Pending allocations do nothing until confirmed. Pure C#.
    /// </summary>
    public sealed class AttributeAllocation : IBonusProvider
    {
        private readonly int[] allocated = new int[ProgressionBalance.AttributeCount];
        private readonly int[] pending = new int[ProgressionBalance.AttributeCount];
        private readonly Func<int> levelSource;
        private readonly Func<ProgressionBalance> balance;

        public event Action Changed;          // confirmed allocation changed (stats must be recalculated)
        public event Action PendingChanged;   // only the preview changed

        public AttributeAllocation(Func<int> levelSource, Func<ProgressionBalance> balance)
        {
            this.levelSource = levelSource; this.balance = balance;
        }

        public int Allocated(AttributeId id) => allocated[(int)id];
        public int Pending(AttributeId id) => pending[(int)id];
        public int TotalAllocated { get { int t = 0; for (int i = 0; i < allocated.Length; i++) t += allocated[i]; return t; } }
        public int TotalPending { get { int t = 0; for (int i = 0; i < pending.Length; i++) t += pending[i]; return t; } }

        public static int EarnedAt(int level, ProgressionBalance b)
        {
            int capped = Math.Min(Math.Max(1, level), b.levelCap);
            return (capped - 1) * b.attributePointsPerLevel;
        }

        public int Earned => EarnedAt(levelSource(), balance());
        public int Unspent => Math.Max(0, Earned - TotalAllocated - TotalPending);
        public int UnspentConfirmed => Math.Max(0, Earned - TotalAllocated);

        /// <summary>Adds up to <paramref name="count"/> pending points (int.MaxValue = all). Returns how many were really added.</summary>
        public int AddPending(AttributeId id, int count)
        {
            int add = Math.Min(Math.Max(0, count), Unspent);
            if (add <= 0) return 0;
            pending[(int)id] += add;
            PendingChanged?.Invoke();
            return add;
        }

        public int RemovePending(AttributeId id, int count)
        {
            int remove = Math.Min(Math.Max(0, count), pending[(int)id]);
            if (remove <= 0) return 0;
            pending[(int)id] -= remove;
            PendingChanged?.Invoke();
            return remove;
        }

        public void CancelPending()
        {
            if (TotalPending == 0) return;
            Array.Clear(pending, 0, pending.Length);
            PendingChanged?.Invoke();
        }

        /// <summary>Applies the pending points. Re-checks the earned total, so a stale UI can never overspend.</summary>
        public int ConfirmPending()
        {
            int total = TotalPending;
            if (total <= 0) return 0;
            if (TotalAllocated + total > Earned) { CancelPending(); return 0; }
            for (int i = 0; i < allocated.Length; i++) { allocated[i] += pending[i]; pending[i] = 0; }
            PendingChanged?.Invoke();
            Changed?.Invoke();
            return total;
        }

        /// <summary>Returns every allocated point (the money cost is charged by the caller).</summary>
        public void ResetAllocated()
        {
            Array.Clear(allocated, 0, allocated.Length);
            Array.Clear(pending, 0, pending.Length);
            PendingChanged?.Invoke();
            Changed?.Invoke();
        }

        public int[] ExportAllocated() => (int[])allocated.Clone();

        /// <summary>Loading a save. Returns false (and resets to zero, points come back) if the saved allocation is impossible for the level.</summary>
        public bool ImportAllocated(IList<int> values)
        {
            Array.Clear(allocated, 0, allocated.Length);
            Array.Clear(pending, 0, pending.Length);
            bool ok = true;
            if (values != null)
            {
                int sum = 0;
                for (int i = 0; i < allocated.Length && i < values.Count; i++) { allocated[i] = Math.Max(0, values[i]); sum += allocated[i]; }
                if (sum > Earned) { Array.Clear(allocated, 0, allocated.Length); ok = false; }
            }
            PendingChanged?.Invoke();
            Changed?.Invoke();
            return ok;
        }

        /// <summary>The bonuses a number of points in one attribute grants (also used for previews).</summary>
        public static void BonusesFor(AttributeId id, int points, ProgressionBalance b, List<StatBonus> into)
        {
            if (points <= 0) return;
            double v = b.AttributePerPoint(id) * points;
            string name = id + " (" + points + ")";
            switch (id)
            {
                case AttributeId.Power: into.Add(new StatBonus(StatId.WeaponDamage, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Vitality: into.Add(new StatBonus(StatId.MaxHealth, BonusKind.Flat, v, BonusSource.Attribute, name)); break;
                case AttributeId.Defense: into.Add(new StatBonus(StatId.Defense, BonusKind.Flat, v, BonusSource.Attribute, name)); break;
                case AttributeId.Agility: into.Add(new StatBonus(StatId.MoveSpeed, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Dexterity: into.Add(new StatBonus(StatId.AttackSpeed, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Precision: into.Add(new StatBonus(StatId.CritChance, BonusKind.Points, v, BonusSource.Attribute, name)); break;
                case AttributeId.Ferocity: into.Add(new StatBonus(StatId.CritDamage, BonusKind.Points, v, BonusSource.Attribute, name)); break;
                case AttributeId.Luck: into.Add(new StatBonus(StatId.RarityWeighting, BonusKind.Flat, v, BonusSource.Attribute, name)); break;
                case AttributeId.Fortune: into.Add(new StatBonus(StatId.CombatMoney, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Intelligence: into.Add(new StatBonus(StatId.CharacterXp, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Engineering: into.Add(new StatBonus(StatId.AutomationProduction, BonusKind.Additive, v, BonusSource.Attribute, name)); break;
                case AttributeId.Recovery: into.Add(new StatBonus(StatId.HealthRegen, BonusKind.Flat, v, BonusSource.Attribute, name)); break;
            }
        }

        public void Collect(List<StatBonus> into)
        {
            ProgressionBalance b = balance();
            for (int i = 0; i < allocated.Length; i++) BonusesFor((AttributeId)i, allocated[i], b, into);
        }

        /// <summary>Preview helper: the bonuses the PENDING points would add.</summary>
        public void CollectPending(List<StatBonus> into)
        {
            ProgressionBalance b = balance();
            for (int i = 0; i < pending.Length; i++) BonusesFor((AttributeId)i, pending[i], b, into);
        }

        public static string Describe(AttributeId id, ProgressionBalance b)
        {
            double v = b.AttributePerPoint(id);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            switch (id)
            {
                case AttributeId.Power: return "+" + (v * 100d).ToString("0.##", c) + "% weapon damage per point";
                case AttributeId.Vitality: return "+" + v.ToString("0.##", c) + " maximum health per point";
                case AttributeId.Defense: return "+" + v.ToString("0.##", c) + " defense rating per point";
                case AttributeId.Agility: return "+" + (v * 100d).ToString("0.##", c) + "% movement speed per point (diminishing above the soft cap)";
                case AttributeId.Dexterity: return "+" + (v * 100d).ToString("0.##", c) + "% attack speed per point (diminishing above the soft cap)";
                case AttributeId.Precision: return "+" + (v * 100d).ToString("0.##", c) + " percentage points critical chance per point (100% cap)";
                case AttributeId.Ferocity: return "+" + (v * 100d).ToString("0.##", c) + " percentage points critical damage per point";
                case AttributeId.Luck: return "+" + (v * 100d).ToString("0.##", c) + "% rarity weighting per point (diminishing)";
                case AttributeId.Fortune: return "+" + (v * 100d).ToString("0.##", c) + "% money from combat per point";
                case AttributeId.Intelligence: return "+" + (v * 100d).ToString("0.##", c) + "% character XP per point";
                case AttributeId.Engineering: return "+" + (v * 100d).ToString("0.##", c) + "% facility production per point";
                case AttributeId.Recovery: return "+" + v.ToString("0.##", c) + " health per second per point";
                default: return string.Empty;
            }
        }
    }
}
