#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Core;
using InfinityForge.EnvironmentKit;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.World
{
    /// <summary>
    /// Phase 11 self-test (run by the regression suite, Ctrl+F8). WRITTEN, NOT YET EXECUTED by the author. It never writes key bindings, graphics settings or a save:
    /// it only reads definitions. Layout generation for the 63 new arenas is pure maths (no scene needed).
    /// </summary>
    public static class Phase11SelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder(); bool ok = true;
            ok &= T(sb, "key bindings: Escape and function keys cannot be bound, letters can", () =>
                KeyBindings.IsBindable(Key.Escape) || KeyBindings.IsBindable(Key.F5) || !KeyBindings.IsBindable(Key.G) ? "bindable rules are wrong" : null);
            ok &= T(sb, "key bindings: default keys of all defined actions are unique", () =>
            {
                var seen = new Dictionary<Key, string>();
                foreach (KeyBindings.ActionDef d in KeyBindings.All)
                {
                    if (d.defaultKey == Key.None) continue;
                    if (seen.TryGetValue(d.defaultKey, out string other)) return d.id + " and " + other + " share the default key " + d.defaultKey;
                    seen[d.defaultKey] = d.id;
                }
                return null;
            });
            ok &= T(sb, "graphics: default values are valid options", () =>
            {
                var g = new GraphicsPreferences();
                if (Array.IndexOf(GraphicsPreferences.FpsOptions, g.fpsLimit) < 0) return "fps default not an option";
                if (Array.IndexOf(GraphicsPreferences.RenderScaleOptions, g.renderScale) < 0) return "render scale default not an option";
                if (Array.IndexOf(GraphicsPreferences.MsaaOptions, g.msaa) < 0) return "msaa default not an option";
                return null;
            });
            ok &= T(sb, "drops: every dimension material exists, has a drop rule in its arenas and a recipe that uses it", () =>
            {
                foreach (string[] m in WorldExpansion.DimMaterials)
                {
                    for (int i = 1; i <= 6; i += 2)
                        if (!InfinityForge.Industry.MaterialCatalog.TryGet(m[i], out _)) return "material missing: " + m[i];
                    var arenas = WorldCatalog.ArenasOf(m[0]); if (arenas.Count == 0) return "no arenas for " + m[0];
                    bool raw1 = false, raw2 = false;
                    foreach (InfinityForge.Industry.DropRule r in InfinityForge.Industry.DropTables.Rules)
                    {
                        if (r.materialId == m[1] && r.minArena <= arenas[0].index && r.maxArena >= arenas[arenas.Count - 1].index) raw1 = true;
                        if (r.materialId == m[3] && r.maxArena >= arenas[arenas.Count - 1].index) raw2 = true;
                    }
                    if (!raw1 || !raw2) return m[0] + ": drop rules do not cover the dimension";
                    if (!InfinityForge.Industry.RecipeCatalog.TryGet("ref_" + m[5], out _) || !InfinityForge.Industry.RecipeCatalog.TryGet("forge_" + m[5], out _)) return m[0] + ": refining or forging recipe missing";
                }
                return null;
            });
            ok &= T(sb, "exploit audit: no recipe cycle returns as many units as it consumes", () =>
            {
                // edge material -> material per recipe; the ratio is (units of the target produced) / (total input units). A cycle whose ratios multiply to >= 1 would
                // be an infinite loop of free material (for example refine -> forge -> refine). Boss trophies are never an output, so trophy recipes cannot close a loop.
                var edges = new Dictionary<string, List<KeyValuePair<string, double>>>();
                foreach (InfinityForge.Industry.RecipeDef r in InfinityForge.Industry.RecipeCatalog.All)
                {
                    double inTotal = 0d; foreach (InfinityForge.Industry.Cost c in r.inputs) inTotal += c.amount;
                    if (inTotal <= 0d) continue;
                    foreach (InfinityForge.Industry.Cost i in r.inputs)
                        foreach (InfinityForge.Industry.Cost o in r.outputs)
                        {
                            if (!edges.TryGetValue(i.id, out var list)) { list = new List<KeyValuePair<string, double>>(); edges[i.id] = list; }
                            list.Add(new KeyValuePair<string, double>(o.id, o.amount / inTotal));
                        }
                }
                string bad = null;
                foreach (string start in edges.Keys)
                {
                    var stack = new List<string> { start };
                    bad = bad ?? Walk(edges, start, start, 1d, stack, 0);
                    if (bad != null) break;
                }
                return bad;
            });
            ok &= T(sb, "bosses: every new boss has a trophy material, a break-down recipe and a unique model name", () =>
            {
                var names = new HashSet<string>();
                foreach (WorldExpansion.Trophy t in WorldExpansion.Trophies())
                {
                    if (!InfinityForge.Industry.MaterialCatalog.TryGet(t.materialId, out _)) return "no material " + t.materialId;
                    if (!InfinityForge.Industry.RecipeCatalog.TryGet("trophy_break_" + t.materialId, out _)) return "no break-down recipe for " + t.materialId;
                    string n = WorldExpansion.BossModelName(t.bossId); if (n == null || !names.Add(n)) return "model name missing or duplicated for " + t.bossId;
                }
                return names.Count == 21 ? null : "expected 21 boss models, found " + names.Count;
            });
            ok &= T(sb, "bosses: every new boss has valid phases with decreasing thresholds and distinct move sets", () =>
            {
                var signatures = new HashSet<string>();
                foreach (BossData b in BossCatalog.All)
                {
                    if (b.phases.Count < 2) return b.id + ": fewer than 2 phases";
                    var sig = new StringBuilder();
                    for (int i = 0; i < b.phases.Count; i++)
                    {
                        if (b.phases[i].moves == null || b.phases[i].moves.Length == 0) return b.id + ": empty phase " + i;
                        if (i > 0 && b.phases[i].enterAtFraction >= b.phases[i - 1].enterAtFraction) return b.id + ": phase thresholds must decrease";
                        foreach (BossMove m in b.phases[i].moves) sig.Append((int)m).Append(',');
                        sig.Append('|');
                    }
                    if (b.enrageAtFraction < 0d || b.enrageAtFraction >= 0.5d) return b.id + ": enrage threshold out of range";
                    if (!signatures.Add(sig.ToString())) return b.id + ": move set identical to another boss";
                }
                return null;
            });
            ok &= T(sb, "gear and pets: 7 dimension sets with 5 pieces, 14 dimension pets with valid sources", () =>
            {
                int sets = 0; foreach (InfinityForge.Extended.GearSetDef g in InfinityForge.Extended.GearCatalog.Sets) if (g.minArena >= 8) { sets++; if (g.pieceIds.Count != 5) return g.id + " pieces"; }
                if (sets != 7) return "dimension sets " + sets;
                int pets = 0;
                foreach (InfinityForge.Extended.PetDef p in InfinityForge.Extended.PetCatalog.All)
                {
                    if (p.arenaIndex < 8) continue; pets++;
                    if (p.source == InfinityForge.Extended.PetSource.BossDrop && !BossCatalog.TryGet(p.dropFrom, out _)) return p.id + ": unknown boss " + p.dropFrom;
                }
                return pets == 14 ? null : "dimension pets " + pets;
            });
            ok &= T(sb, "gear scaling: unchanged up to item level 100, geometric above, finite at 270", () =>
            {
                for (int l = 1; l <= 100; l++) if (Math.Abs(InfinityForge.Extended.GearMath.Level(l) - (1d + 0.05d * (l - 1))) > 1e-9) return "item level " + l + " changed";
                double prev = InfinityForge.Extended.GearMath.Level(100);
                for (int l = 101; l <= 270; l++) { double v = InfinityForge.Extended.GearMath.Level(l); if (!(v > prev) || double.IsInfinity(v) || double.IsNaN(v)) return "item level " + l + " not increasing/finite"; prev = v; }
                return null;
            });
            ok &= T(sb, "world: 71 arenas, 8 dimensions, ids unique, Grasslands untouched", () =>
            {
                if (WorldCatalog.Arenas.Count != 71 || WorldCatalog.Dimensions.Count != 8) return "counts " + WorldCatalog.Arenas.Count + "/" + WorldCatalog.Dimensions.Count;
                var ids = new HashSet<string>(); foreach (ArenaData a in WorldCatalog.Arenas) if (!ids.Add(a.id)) return "duplicate " + a.id;
                for (int i = 0; i < 8; i++) if (WorldCatalog.Arena(i).dimensionId != WorldCatalog.GrasslandsId) return "Grasslands order changed";
                return null;
            });
            ok &= T(sb, "world: expansion difficulty, item levels, levels and requirements are consistent", () =>
            {
                for (int i = 8; i < WorldCatalog.Arenas.Count; i++)
                {
                    ArenaData a = WorldCatalog.Arena(i), p = WorldCatalog.Arena(i - 1);
                    if (a.itemLevelMax < p.itemLevelMax) return a.id + ": item level goes down";
                    if (a.itemLevelMax > 270) return a.id + ": item level above the generator cap";
                    if (a.recommendedLevel > 120 || a.recommendedLevel < p.recommendedLevel - 1) return a.id + ": recommended level out of range";
                    if (a.halfSize < 100f || a.maxPopulation > 400) return a.id + ": size or population out of range";
                    foreach (Requirement r in a.requirements)
                    {
                        if ((r.kind == ReqKind.ArenaKills || r.kind == ReqKind.ArenaMastery) && (!WorldCatalog.TryArena(r.target, out ArenaData t) || t.index >= a.index)) return a.id + ": requirement is not earlier in the chain";
                        if (r.kind == ReqKind.BossDefeated && (!BossCatalog.TryGet(r.target, out BossData b) || !WorldCatalog.TryArena(b.arenaId, out ArenaData ba) || ba.index >= a.index)) return a.id + ": boss requirement is not earlier in the chain";
                    }
                    double sum = 0; foreach (double w in a.speciesWeights) sum += w;
                    if (sum < 99d || sum > 101d) return a.id + ": species weights do not sum to 100";
                }
                return null;
            });
            ok &= T(sb, "world: each new dimension has 3 bosses and a dimension boss in its last arena", () =>
            {
                foreach (DimensionData d in WorldCatalog.Dimensions)
                {
                    if (d.id == WorldCatalog.GrasslandsId) continue;
                    int n = 0; foreach (ArenaData a in WorldCatalog.ArenasOf(d.id)) if (a.bossId != null) n++;
                    if (n != 3) return d.id + " has " + n + " bosses";
                    List<ArenaData> list = WorldCatalog.ArenasOf(d.id);
                    if (list[list.Count - 1].bossId != d.bossId || !BossCatalog.TryGet(d.bossId, out BossData rb) || !rb.dimensionBoss) return d.id + " last arena does not hold the ruler";
                }
                return BossCatalog.All.Count == 29 ? null : "boss count " + BossCatalog.All.Count;
            });
            ok &= T(sb, "world: the layout of every new arena validates (open space, clear spawn, no overlaps)", () =>
            {
                for (int i = 8; i < WorldCatalog.Arenas.Count; i++)
                {
                    ArenaData a = WorldCatalog.Arena(i);
                    ThemedLayout.Generate(a, out int sites, out List<string> problems);
                    if (problems != null && problems.Count > 0) return a.id + ": " + problems[0];
                }
                return null;
            });
            ok &= T(sb, "world: every site piece is a known kit piece and remaps to the dimension kit", () =>
            {
                for (int i = 8; i < WorldCatalog.Arenas.Count; i++)
                {
                    ArenaData a = WorldCatalog.Arena(i);
                    foreach (string piece in a.theme.sitePieces)
                    {
                        if (!GrasslandsLayout.TryGetInfo(piece, out PlaceClass _, out float _)) return a.id + ": unknown piece " + piece;
                        string mapped = WorldExpansion.RemapKit(a.dimensionId, piece);
                        if (mapped == piece || !mapped.StartsWith("Env_" + WorldExpansion.StyleOf(a.dimensionId).key + "_")) return a.id + ": bad remap " + piece + " -> " + mapped;
                    }
                }
                return WorldExpansion.RemapKit(WorldCatalog.GrasslandsId, "Env_Tree_OakA") == "Env_Tree_OakA" ? null : "Grasslands ids must not change";
            });
            ok &= T(sb, "world: every kit id the layout can request exists in the vocabulary of 46 pieces per dimension", () =>
            {
                foreach (DimensionData d in WorldCatalog.Dimensions)
                {
                    if (d.id == WorldCatalog.GrasslandsId) continue;
                    var ids = WorldExpansion.KitIds(d.id);
                    if (ids.Count != WorldExpansion.BaseVocabulary.Length) return d.id + ": " + ids.Count + " kit ids, expected " + WorldExpansion.BaseVocabulary.Length;
                }
                return null;
            });
            ok &= T(sb, "statistics: counters have player-facing names", () =>
                InfinityForge.UI.IndustryPagesView.CounterName("kills_session") == "Enemies defeated" && InfinityForge.UI.IndustryPagesView.CounterName("money_kills") != "money kills" ? null : "raw counter names are still shown");
            report = sb.ToString();
            return ok;
        }

        private static bool T(StringBuilder sb, string name, Func<string> test)
        {
            string err;
            try { err = test(); } catch (Exception e) { err = "exception: " + e.Message; }
            sb.AppendLine((err == null ? "PASS  " : "FAIL  ") + name + (err == null ? "" : "  -> " + err));
            return err == null;
        }

        private static string Walk(Dictionary<string, List<KeyValuePair<string, double>>> edges, string start, string at, double ratio, List<string> path, int depth)
        {
            if (depth > 6 || !edges.TryGetValue(at, out var list)) return null;
            foreach (var e in list)
            {
                double r = ratio * e.Value;
                if (e.Key == start && r >= 1d - 1e-9) return "cycle returns " + r.ToString("0.##") + "x: " + string.Join(" -> ", path) + " -> " + start;
                if (path.Contains(e.Key)) continue;
                path.Add(e.Key);
                string found = Walk(edges, start, e.Key, r, path, depth + 1);
                path.RemoveAt(path.Count - 1);
                if (found != null) return found;
            }
            return null;
        }
    }
}
#endif
