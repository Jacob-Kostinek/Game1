#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using InfinityForge.Weapons;

namespace InfinityForge.Industry
{
    /// <summary>Balancing report (Phase 9). Pure arithmetic over the data tables; it does not play the game and does not touch live state. Numbers are DESIGN OUTPUT, not measured player pacing.</summary>
    public static class IndustrySimulator
    {
        public static string Report()
        {
            var sb = new StringBuilder("PHASE 9 BALANCING REPORT (computed from data tables, not measured play)\n\n");
            sb.Append("Mining output per slot, per hour, no upgrades (drill rate x deposit factor x 3600):\n");
            foreach (DrillDef dr in FacilityCatalog.Drills) { sb.Append("  ").Append(dr.name).Append(": "); foreach (DepositDef d in FacilityCatalog.Deposits) sb.Append(d.name).Append(' ').Append((dr.rate * d.rateFactor * 3600d).ToString("0")).Append("  "); sb.Append('\n'); }
            sb.Append("\nEnhancement (Rare weapon): rank, damage multiplier, money, materials\n");
            for (int r = 1; r <= IndustryConfig.EnhancementCap; r += (r < 5 ? 1 : 5))
            {
                var costs = new List<Cost>(); EnhancementMath.CostFor(Rarity.Rare, r, costs, out double money); sb.Append("  +").Append(r).Append("  x").Append(EnhancementMath.DamageMultiplier(r).ToString("0.00")).Append("  ").Append(money.ToString("0")).Append(" money");
                foreach (Cost c in costs) sb.Append(", ").Append(c.amount).Append(' ').Append(c.id); sb.Append('\n');
            }
            sb.Append("\nResearch (all nodes at rank 1): count ").Append(ResearchCatalog.All.Count).Append('\n');
            double totalSeconds = 0d, totalMoney = 0d;
            foreach (ResearchNode n in ResearchCatalog.All) { if (!n.available) continue; for (int rk = 1; rk <= n.maxRank; rk++) { var c = new List<Cost>(); ResearchCatalog.CostFor(n, rk, c, out double m); totalMoney += m; totalSeconds += ResearchCatalog.DurationFor(n, rk); } }
            sb.Append("  Total money to finish everything: ").Append(totalMoney.ToString("0.##e+0")).Append("\n  Total station-time (one station): ").Append((totalSeconds / 3600d).ToString("0")).Append(" h\n");
            return sb.ToString();
        }
    }
}
#endif
