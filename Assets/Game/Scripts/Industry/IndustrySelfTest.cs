#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Weapons;
using Newtonsoft.Json;

namespace InfinityForge.Industry
{
    /// <summary>
    /// Phase 9 self-test. Runs inside the Editor/debug build via the regression suite (Ctrl+F8). Tests that touch the live industry state snapshot it first and restore it afterwards.
    /// WRITTEN, NOT YET EXECUTED by the author: a PASS here is only real once the suite has been run in the Editor.
    /// </summary>
    public static class IndustrySelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder(); bool ok = true;
            ok &= T(sb, "material store", StoreTest);
            ok &= T(sb, "enhancement math", EnhanceTest);
            ok &= T(sb, "catalog integrity", CatalogTest);
            ok &= T(sb, "research graph", ResearchTest);
            ok &= T(sb, "rules precedence", RulesTest);
            ok &= T(sb, "production conservation + online/offline equivalence", ProductionTest);
            ok &= T(sb, "save round trip", RoundTripTest);
            ok &= T(sb, "material icons (9.1)", IconTest);
            ok &= T(sb, "recipe graph is acyclic (9.1 chains)", ChainTest);
            report = (ok ? "Industry self-test passed\n" : "Industry self-test FAILED\n") + sb;
            return ok;
        }

        private static bool T(StringBuilder sb, string name, Func<string> test)
        {
            string err;
            try { err = test(); } catch (Exception e) { err = "exception: " + e.Message; }
            sb.Append(err == null ? "  ok   " : "  FAIL ").Append(name).Append(err == null ? "" : ": " + err).Append('\n');
            return err == null;
        }

        /// <summary>Every catalog material must resolve to a dedicated procedural icon (never the generic crate), and its rendering kind must be stable.</summary>
        private static string IconTest()
        {
            foreach (MaterialDef m in MaterialCatalog.All)
                if (!InfinityForge.UI.MaterialIconCatalog.HasDedicatedIcon(m.id)) return "no dedicated icon for " + m.id;
            return null;
        }

        /// <summary>The production chain view recurses through machine recipes: it must terminate (no recipe may need its own output, directly or indirectly) and every id must exist.</summary>
        private static string ChainTest()
        {
            var producer = new Dictionary<string, RecipeDef>();
            foreach (RecipeDef r in RecipeCatalog.Of(RecipeKind.Machine))
            {
                foreach (Cost o in r.outputs) { if (!producer.ContainsKey(o.id)) producer[o.id] = r; }
                foreach (Cost c in r.inputs) if (!MaterialCatalog.TryGet(c.id, out _)) return r.id + " uses unknown material " + c.id;
            }
            foreach (string id in new List<string>(producer.Keys))
            {
                var seen = new HashSet<string>();
                string err = Walk(id, producer, seen, 0); if (err != null) return err;
            }
            return null;
        }
        private static string Walk(string id, Dictionary<string, RecipeDef> producer, HashSet<string> path, int depth)
        {
            if (depth > 30) return "chain deeper than 30 at " + id;
            if (!producer.TryGetValue(id, out RecipeDef r)) return null;
            if (!path.Add(id)) return "cycle through " + id;
            foreach (Cost c in r.inputs) { string e = Walk(c.id, producer, path, depth + 1); if (e != null) return e; }
            path.Remove(id); return null;
        }

        private static string StoreTest()
        {
            var s = new MaterialStore();
            s.Add("iron_ore", 10.5d, MaterialSource.Mining, false); s.Add("iron_ore", 0.5d, MaterialSource.Mining, false);
            if (s.Get("iron_ore") != 11L) return "fractions did not carry (got " + s.Get("iron_ore") + ")";
            s.Add("iron_ore", double.NaN, MaterialSource.Dev, false); s.Add("iron_ore", -5d, MaterialSource.Dev, false);
            if (s.Get("iron_ore") != 11L) return "invalid amounts changed the store";
            var costs = new List<Cost> { new Cost("iron_ore", 5L), new Cost("coal", 1L) };
            if (s.TrySpend(costs, 1L, false)) return "spent with a missing material";
            if (s.Get("iron_ore") != 11L) return "failed spend was not atomic";
            s.Add("coal", 1d, MaterialSource.Mining, false);
            if (!s.TrySpend(costs, 1L, false) || s.Get("iron_ore") != 6L || s.Get("coal") != 0L) return "spend wrong";
            return null;
        }

        private static string EnhanceTest()
        {
            if (Math.Abs(EnhancementMath.DamageMultiplier(0) - 1d) > 1e-9) return "rank 0 must be x1";
            double prev = 1d; for (int r = 1; r <= IndustryConfig.EnhancementCap; r++) { double m = EnhancementMath.DamageMultiplier(r); if (m <= prev) return "not increasing at " + r; prev = m; }
            if (EnhancementMath.DamageMultiplier(999) != EnhancementMath.DamageMultiplier(IndustryConfig.EnhancementCap)) return "cap not enforced";
            var a = new List<Cost>(); var b = new List<Cost>(); EnhancementMath.CostFor(Rarity.Rare, 5, a, out double m1); EnhancementMath.CostFor(Rarity.Rare, 15, b, out double m2);
            if (m2 <= m1) return "cost must grow with rank";
            return null;
        }

        private static string CatalogTest()
        {
            var bad = new StringBuilder();
            foreach (MaterialDef d in MaterialCatalog.All) if (string.IsNullOrEmpty(d.sources)) bad.Append(d.id).Append(" has no source; ");
            foreach (RecipeDef r in RecipeCatalog.All)
            {
                foreach (Cost c in r.inputs) if (!MaterialCatalog.TryGet(c.id, out _)) bad.Append(r.id).Append(" input ").Append(c.id).Append("; ");
                foreach (Cost c in r.outputs) if (!MaterialCatalog.TryGet(c.id, out _)) bad.Append(r.id).Append(" output ").Append(c.id).Append("; ");
            }
            foreach (BlueprintDef b in BlueprintCatalog.All) foreach (string id in b.recipeIds) if (!RecipeCatalog.TryGet(id, out _)) bad.Append(b.id).Append(" -> missing recipe ").Append(id).Append("; ");
            foreach (FacilityService.AutoDef a in FacilityService.AutoDefs) foreach (Cost c in a.mats) if (!MaterialCatalog.TryGet(c.id, out _)) bad.Append(a.id).Append(" cost ").Append(c.id).Append("; ");
            return bad.Length == 0 ? null : bad.ToString();
        }

        private static string ResearchTest()
        {
            var seen = new HashSet<string>(); var bad = new StringBuilder();
            foreach (ResearchNode n in ResearchCatalog.All)
            {
                if (!seen.Add(n.id)) bad.Append("duplicate ").Append(n.id).Append("; ");
                foreach (ResearchPrereq p in n.prereqs) { ResearchNode pn = ResearchCatalog.Get(p.id); if (pn == null) bad.Append(n.id).Append(" missing prereq ").Append(p.id).Append("; "); else if (pn.column >= n.column) bad.Append(n.id).Append(" cycle/ordering with ").Append(p.id).Append("; "); }
                var costs = new List<Cost>(); ResearchCatalog.CostFor(n, 1, costs, out double money); if (money < 0d) bad.Append(n.id).Append(" negative cost; ");
                foreach (Cost c in costs) if (!MaterialCatalog.TryGet(c.id, out _)) bad.Append(n.id).Append(" cost material ").Append(c.id).Append("; ");
            }
            return bad.Length == 0 ? null : bad.ToString();
        }

        private static string RulesTest()
        {
            // Full precedence (keep beats sell, Legendary+ never processed) needs weapon instances; those cases are in the manual checklist (PHASE9_TESTS.md).
            var rules = new List<AutoRule> { new AutoRule { action = "sell" } };
            return AutoRulesEngine.Evaluate(rules, null, 0, true, true) == AutoRulesEngine.Decision.None ? null : "null weapon must never match";
        }

        private static string ProductionTest()
        {
            SavedIndustry snap = IndustryRuntime.Export();
            try
            {
                double a = Mine(1d, 3600), b = Mine(60d, 3600);
                if (a <= 0d) return "no production";
                if (Math.Abs(a - b) > Math.Max(2d, a * 0.01d)) return "online " + a.ToString("0.##") + " vs offline " + b.ToString("0.##") + " differ";
                return null;
            }
            finally { IndustryRuntime.Import(snap); }
        }

        private static double Mine(double chunk, double total)
        {
            IndustryRuntime.Reset(); IndustryRuntime.Mining.unlocked = true; IndustryRuntime.Mining.ops.Add(new MiningOp { depositId = "iron_vein", drillTier = 2 });
            ProductionContext ctx = ProductionContext.Capture(); var rep = new ProductionReport();
            for (double t = 0d; t < total - 1e-9; t += chunk) ProductionEngine.Advance(Math.Min(chunk, total - t), ctx, rep, false);
            return IndustryRuntime.Materials.GetExact("iron_ore");
        }

        private static string RoundTripTest()
        {
            SavedIndustry snap = IndustryRuntime.Export();
            try
            {
                IndustryRuntime.Reset(); IndustryRuntime.Materials.Add("iron_ore", 123d, MaterialSource.Dev, false); IndustryRuntime.Mining.unlocked = true;
                string json = JsonConvert.SerializeObject(IndustryRuntime.Export());
                IndustryRuntime.Reset(); IndustryRuntime.Import(JsonConvert.DeserializeObject<SavedIndustry>(json));
                if (IndustryRuntime.Materials.Get("iron_ore") != 123L || !IndustryRuntime.Mining.unlocked) return "state changed through save/load";
                IndustryRuntime.Import(null);   // missing section must be safe
                return null;
            }
            finally { IndustryRuntime.Import(snap); }
        }
    }
}
#endif
