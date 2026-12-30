#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Phase 11 progression report: derived ONLY from the arena and boss definitions (no playtime, no simulated player). It answers "do the numbers rise sensibly?":
    /// enemy health growth against the weapon damage growth of the item levels each arena drops (+10 % per item level), money per kill, the number of kills an arena's own
    /// income needs to pay for the next arena, and the design target hours per dimension. Design targets are targets, not measurements.
    /// </summary>
    public static class WorldProgressionReport
    {
        public static string Build()
        {
            var sb = new StringBuilder();
            sb.AppendLine();
            sb.AppendLine("PHASE 11 PROGRESSION TABLE (definitions only; NO playtime was measured or simulated for these rows)");
            sb.AppendLine("  dimension          | design target    | arenas | HP first -> last        | ilvl range   | HP growth / weapon growth (per arena, 1.0 = HP tracks gear)");
            foreach (DimensionData d in WorldCatalog.Dimensions)
            {
                var list = WorldCatalog.ArenasOf(d.id);
                if (list.Count == 0) continue;
                ArenaData first = list[0], last = list[list.Count - 1];
                double hpGrowth = Math.Pow(last.enemyHealth / Math.Max(1d, first.enemyHealth), 1d / Math.Max(1, list.Count - 1));
                double gearGrowth = Math.Pow(1.10d, (last.itemLevelMax - first.itemLevelMax) / (double)Math.Max(1, list.Count - 1));
                sb.AppendLine($"  {d.name,-18} | {WorldExpansion.TargetHours(d.id),-17} | {list.Count,6} | {UiN(first.enemyHealth)} -> {UiN(last.enemyHealth),-12} | {first.itemLevelMin}-{last.itemLevelMax,-7} | {hpGrowth / gearGrowth:0.00}");
            }
            sb.AppendLine();
            sb.AppendLine("  arena                       | $ / kill   | next unlock cost | kills to pay for it with this arena's income alone");
            for (int i = 0; i + 1 < WorldCatalog.Arenas.Count; i++)
            {
                ArenaData a = WorldCatalog.Arena(i), n = WorldCatalog.Arena(i + 1);
                sb.AppendLine($"  {a.name,-27} | {UiN(a.moneyPerKill),10} | {UiN(n.unlockCost),16} | {n.unlockCost / Math.Max(1d, a.moneyPerKill):0}");
            }
            sb.AppendLine();
            sb.AppendLine("  SURVIVABILITY DIAGNOSTIC (definitions only). Required effective health = damage per hit x 30 (see ArenaData). Grasslands arena 8 is the reference (3,000 damage -> 90K).");
            sb.AppendLine("  Flat gear health grows +5 % per item level up to 100 and x1.045 per item level above it (GearMath.Level); damage reduction is capped at 80 % (ProgressionBalance). 'Other growth needed' is what attributes,");
            sb.AppendLine("  talents, skills, enhancement and set bonuses must supply on top of linear gear growth. If it climbs past what those can plausibly give, lower WorldExpansion.DamageExponent.");
            sb.AppendLine("  arena                       | item lvl | dmg / hit  | required EHP | x vs ref | gear x (vs ilvl 100) | other growth needed");
            double refEhp = 3000d * 30d;
            foreach (ArenaData a in WorldCatalog.Arenas)
            {
                if (a.index < 7 || (a.index - 7) % 6 != 0 && a.index != WorldCatalog.Arenas.Count - 1) continue;
                double req = a.RecommendedEffectiveHealth, gear = InfinityForge.Extended.GearMath.Level(a.itemLevelMax) / InfinityForge.Extended.GearMath.Level(100);
                double ratio = req / refEhp;
                sb.AppendLine($"  {a.name,-27} | {a.itemLevelMax,8} | {UiN(a.enemyDamage),10} | {UiN(req),12} | {ratio,8:0.0} | {Math.Max(1d, gear),13:0.00} | {ratio / Math.Max(1d, gear):0.0}");
            }
            sb.AppendLine();
            sb.AppendLine("  Rarity probabilities are unchanged (equipment drops only): Common 60 / Uncommon 25 / Rare 10 / Epic 4 / Legendary 0.9 / Mythic 0.099 / Divine 0.001 percent. No arena requires a rare drop.");
            return sb.ToString();
        }

        private static string UiN(double v) { return InfinityForge.UI.UiFormat.Number(v); }
    }
}
#endif
