using System;
using System.Collections.Generic;

namespace InfinityForge.Progression
{
    public enum TalentNodeState { Locked, Available, Purchased, Maxed }

    /// <summary>
    /// Talent ranks. Points are earned from the level (derived: no duplicate grants). Ranks are saved by stable talent id; unknown ids are preserved.
    /// Pending ranks are a preview that changes nothing until confirmed. Pure C#.
    /// </summary>
    public sealed class TalentState : IBonusProvider
    {
        private readonly Dictionary<string, int> ranks = new Dictionary<string, int>();
        private readonly Dictionary<string, int> pending = new Dictionary<string, int>();
        private readonly Dictionary<string, int> unknown = new Dictionary<string, int>();
        private readonly Func<int> levelSource;
        private readonly Func<ProgressionBalance> balance;

        public event Action Changed;
        public event Action PendingChanged;

        public TalentState(Func<int> levelSource, Func<ProgressionBalance> balance) { this.levelSource = levelSource; this.balance = balance; }

        public static int EarnedAt(int level, ProgressionBalance b) => (Math.Min(Math.Max(1, level), b.levelCap) - 1) * b.talentPointsPerLevel;
        public int Earned => EarnedAt(levelSource(), balance());

        public int Rank(string id) => ranks.TryGetValue(id, out int r) ? r : 0;
        public int PendingRank(string id) => pending.TryGetValue(id, out int r) ? r : 0;
        public int TotalRank(string id) => Rank(id) + PendingRank(id);

        public int SpentConfirmed { get { int t = 0; foreach (var kv in ranks) if (TalentCatalog.TryGet(kv.Key, out TalentDefinition d)) t += kv.Value * d.CostPerRank; return t; } }
        public int SpentPending { get { int t = 0; foreach (var kv in pending) if (TalentCatalog.TryGet(kv.Key, out TalentDefinition d)) t += kv.Value * d.CostPerRank; return t; } }
        public int Available => Math.Max(0, Earned - SpentConfirmed - SpentPending);
        public int AvailableConfirmed => Math.Max(0, Earned - SpentConfirmed);

        public int BranchPoints(TalentBranch branch, bool includePending)
        {
            int t = 0;
            IReadOnlyList<TalentDefinition> all = TalentCatalog.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Branch == branch) t += (includePending ? TotalRank(all[i].Id) : Rank(all[i].Id)) * all[i].CostPerRank;
            return t;
        }

        /// <summary>Why a rank cannot be added right now (null = it can).</summary>
        public string WhyNotAdd(TalentDefinition d)
        {
            if (d == null) return "Unknown talent.";
            if (TotalRank(d.Id) >= d.MaxRank) return "Already at maximum rank.";
            if (levelSource() < d.RequiredLevel) return "Requires character level " + d.RequiredLevel + ".";
            if (Available < d.CostPerRank) return "Not enough talent points (needs " + d.CostPerRank + ").";
            if (BranchPoints(d.Branch, true) < d.RequiredBranchPoints) return "Requires " + d.RequiredBranchPoints + " points in " + TalentCatalog.BranchName(d.Branch) + ".";
            for (int i = 0; i < d.Prereqs.Length; i++)
            {
                TalentPrereq p = d.Prereqs[i];
                if (TotalRank(p.id) < p.rank)
                {
                    string pn = TalentCatalog.TryGet(p.id, out TalentDefinition pd) ? pd.Name : p.id;
                    return "Requires " + pn + " rank " + p.rank + ".";
                }
            }
            return null;
        }

        public TalentNodeState NodeState(TalentDefinition d)
        {
            int r = TotalRank(d.Id);
            if (r >= d.MaxRank) return TalentNodeState.Maxed;
            if (r > 0) return TalentNodeState.Purchased;
            return PrereqsAndGatesMet(d) ? TalentNodeState.Available : TalentNodeState.Locked;
        }

        private bool PrereqsAndGatesMet(TalentDefinition d)
        {
            if (levelSource() < d.RequiredLevel) return false;
            if (BranchPoints(d.Branch, true) < d.RequiredBranchPoints) return false;
            for (int i = 0; i < d.Prereqs.Length; i++) if (TotalRank(d.Prereqs[i].id) < d.Prereqs[i].rank) return false;
            return true;
        }

        public bool AddPending(string id)
        {
            if (!TalentCatalog.TryGet(id, out TalentDefinition d) || WhyNotAdd(d) != null) return false;
            pending[id] = PendingRank(id) + 1;
            PendingChanged?.Invoke();
            return true;
        }

        /// <summary>Removes one pending rank, only if no other pending rank depends on it (keeps the tree consistent).</summary>
        public bool RemovePending(string id)
        {
            int p = PendingRank(id);
            if (p <= 0) return false;
            int newTotal = Rank(id) + p - 1;
            foreach (var kv in pending)
            {
                if (kv.Key == id || kv.Value <= 0 || !TalentCatalog.TryGet(kv.Key, out TalentDefinition other)) continue;
                for (int i = 0; i < other.Prereqs.Length; i++) if (other.Prereqs[i].id == id && newTotal < other.Prereqs[i].rank) return false;
            }
            // The branch-points requirement of a pending node must still hold without the removed point (and without the node's own points).
            if (TalentCatalog.TryGet(id, out TalentDefinition removed))
            {
                int branchAfter = BranchPoints(removed.Branch, true) - removed.CostPerRank;
                foreach (var kv in pending)
                {
                    if (kv.Value <= 0 || !TalentCatalog.TryGet(kv.Key, out TalentDefinition other) || other.Branch != removed.Branch || other.Id == id) continue;
                    int ownPoints = TotalRank(other.Id) * other.CostPerRank;
                    if (branchAfter - ownPoints < other.RequiredBranchPoints) return false;
                }
            }
            if (p == 1) pending.Remove(id); else pending[id] = p - 1;
            PendingChanged?.Invoke();
            return true;
        }

        public void CancelPending() { if (pending.Count == 0) return; pending.Clear(); PendingChanged?.Invoke(); }

        public int ConfirmPending()
        {
            if (pending.Count == 0) return 0;
            if (SpentConfirmed + SpentPending > Earned) { CancelPending(); return 0; }
            int count = 0;
            foreach (var kv in pending) { ranks[kv.Key] = Rank(kv.Key) + kv.Value; count += kv.Value; }
            pending.Clear();
            PendingChanged?.Invoke();
            Changed?.Invoke();
            return count;
        }

        public void ResetAll() { ranks.Clear(); pending.Clear(); PendingChanged?.Invoke(); Changed?.Invoke(); }

        public void SetRank(string id, int rank)   // dev tool
        {
            if (!TalentCatalog.TryGet(id, out TalentDefinition d)) return;
            rank = Math.Max(0, Math.Min(d.MaxRank, rank));
            if (rank == 0) ranks.Remove(id); else ranks[id] = rank;
            Changed?.Invoke();
        }

        // ---- save ----
        public Dictionary<string, int> Export()
        {
            var d = new Dictionary<string, int>(ranks);
            foreach (var kv in unknown) d[kv.Key] = kv.Value;
            return d;
        }

        /// <summary>Loading. Ranks above max are clamped. If the total cost exceeds the points earned by the level, everything is refunded (reset) rather than keeping an impossible build.</summary>
        public bool Import(IDictionary<string, int> saved)
        {
            ranks.Clear(); pending.Clear(); unknown.Clear();
            bool ok = true;
            if (saved != null)
            {
                int cost = 0;
                foreach (var kv in saved)
                {
                    if (kv.Value <= 0) continue;
                    if (TalentCatalog.TryGet(kv.Key, out TalentDefinition d))
                    {
                        int r = Math.Min(kv.Value, d.MaxRank);
                        ranks[kv.Key] = r; cost += r * d.CostPerRank;
                    }
                    else unknown[kv.Key] = kv.Value;
                }
                if (cost > Earned) { ranks.Clear(); ok = false; }
            }
            PendingChanged?.Invoke();
            Changed?.Invoke();
            return ok;
        }

        public static void BonusesForRank(TalentDefinition d, int rank, List<StatBonus> into)
        {
            if (rank <= 0) return;
            for (int e = 0; e < d.Effects.Length; e++)
            {
                BonusSpec s = d.Effects[e];
                into.Add(new StatBonus(s.stat, s.kind, s.value * rank, BonusSource.Talent, d.Name + " (" + rank + ")", s.kind == BonusKind.Multiplier ? d.Id + "#" + (int)s.stat : null, s.category));
            }
        }

        public void Collect(List<StatBonus> into)
        {
            foreach (var kv in ranks) if (TalentCatalog.TryGet(kv.Key, out TalentDefinition d)) BonusesForRank(d, kv.Value, into);
        }

        public void CollectPending(List<StatBonus> into)
        {
            foreach (var kv in pending) if (TalentCatalog.TryGet(kv.Key, out TalentDefinition d)) BonusesForRank(d, kv.Value, into);
        }
    }
}
