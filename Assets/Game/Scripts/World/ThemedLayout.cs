using System;
using System.Collections.Generic;
using InfinityForge.EnvironmentKit;
using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Pure layout generation for the Grasslands arenas 2-8. It reuses the proven Greenfields generator (boundaries, paths, ground colour, vegetation, perimeter scenery,
    /// edge clusters) and replaces the eight hand-authored sites with themed clusters from the arena's <see cref="ArenaTheme"/>. The result must pass
    /// <see cref="GrasslandsLayout.Validate(List{Placement}, ArenaSpec)"/> (open space, clear spawn, no solid pieces in the combat centre, no overlaps);
    /// when it does not, the number of sites is reduced until it does. Deterministic for a given theme seed.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ThemedLayout
    {
        private static readonly HashSet<string> HandAuthored = new HashSet<string> { "Central Ruins", "Old Grove", "Standing Stones", "Ruined Hall", "Meadow", "SW Grove", "SE Grove", "Fallen Temple" };

        public static ArenaSpec SpecFor(ArenaData a)
        {
            // same proportions as Greenfields: the player starts near the south edge
            return new ArenaSpec(a.halfSize, a.halfSize, new Vector2(0f, -a.halfSize * 0.5333f));
        }

        public static List<Placement> Generate(ArenaData arena, out int sitesPlaced, out List<string> problems)
        {
            ArenaSpec spec = SpecFor(arena);
            ArenaTheme theme = arena.theme;
            int sites = theme != null ? theme.siteCount : 0;
            List<Placement> best = null; problems = null; sitesPlaced = 0;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                List<Placement> list = Build(spec, theme, sites);
                List<string> p = GrasslandsLayout.Validate(list, spec);
                if (p.Count == 0) { sitesPlaced = sites; problems = p; return list; }
                best = list; problems = p; sitesPlaced = sites;
                sites = Math.Max(0, sites - 2);
            }
            return best;     // never reached with problems in normal data; the self-test reports it
        }

        public static List<Placement> Build(ArenaSpec spec, ArenaTheme theme, int sites)
        {
            List<Placement> source = GrasslandsLayout.Generate(spec, theme != null ? theme.seed : GrasslandsLayout.DefaultSeed);
            var list = new List<Placement>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                Placement p = source[i];
                if (HandAuthored.Contains(p.section)) continue;
                if (theme != null && !string.IsNullOrEmpty(theme.treeRemap) && p.id.StartsWith("Env_Tree_") && p.id != "Env_Tree_Stump" && p.id != theme.treeRemap)
                {
                    Placement r = GrasslandsLayout.MakePlacement(theme.treeRemap, p.pos.x, p.pos.z, p.yaw, p.scale, p.section, p.pos.y);
                    list.Add(r);
                    continue;
                }
                list.Add(p);
            }
            if (theme == null || theme.sitePieces == null || theme.sitePieces.Length == 0 || sites <= 0) return list;

            var rng = new System.Random(theme.seed * 31 + 7);
            int totalWeight = 0;
            for (int i = 0; i < theme.sitePieces.Length; i++) totalWeight += Math.Max(1, i < theme.siteWeights.Length ? theme.siteWeights[i] : 1);
            float inner = spec.InnerClear + 3f, hw = spec.halfW - 14f, hd = spec.halfD - 14f;
            var centres = new List<Vector2>();
            int guard = 0;
            while (centres.Count < sites && guard++ < sites * 80)
            {
                var c = new Vector2((float)(rng.NextDouble() * 2d - 1d) * hw, (float)(rng.NextDouble() * 2d - 1d) * hd);
                if (c.magnitude < inner + 6f) continue;                                       // keep the combat centre open
                if (Vector2.Distance(c, spec.spawn) < 18f) continue;                          // keep the start clear
                if (GrasslandsLayout.DistanceToPaths(spec, c) < 4f) continue;                // leave the dirt paths free
                bool tooClose = false;
                for (int k = 0; k < centres.Count; k++) if (Vector2.Distance(centres[k], c) < 22f) { tooClose = true; break; }
                if (tooClose) continue;
                centres.Add(c);
            }
            for (int s = 0; s < centres.Count; s++)
            {
                Vector2 c = centres[s];
                string section = "Site " + (s + 1);
                int placed = 0, g2 = 0;
                while (placed < theme.piecesPerSite && g2++ < theme.piecesPerSite * 20)
                {
                    string id = PickPiece(theme, rng, totalWeight);
                    float ang = (float)(rng.NextDouble() * Math.PI * 2d), rad = 1.5f + (float)rng.NextDouble() * 8.5f;
                    float x = c.x + Mathf.Cos(ang) * rad, z = c.y + Mathf.Sin(ang) * rad;
                    if (Mathf.Abs(x) > spec.halfW - 10f || Mathf.Abs(z) > spec.halfD - 10f) continue;
                    if (new Vector2(x, z).magnitude < inner) continue;
                    if (GrasslandsLayout.DistanceToPaths(spec, new Vector2(x, z)) < 2.5f) continue;
                    if (Vector2.Distance(new Vector2(x, z), spec.spawn) < GrasslandsLayout.SpawnClearRadius + 8f) continue;
                    if (!GrasslandsLayout.Free(list, id, x, z, 0.6f)) continue;
                    float yaw = (float)(rng.NextDouble() * 360d), scale = 0.9f + (float)rng.NextDouble() * 0.3f;
                    GrasslandsLayout.Add(list, id, x, z, yaw, scale, section);
                    placed++;
                }
            }
            return list;
        }

        private static string PickPiece(ArenaTheme t, System.Random rng, int totalWeight)
        {
            int roll = rng.Next(totalWeight);
            for (int i = 0; i < t.sitePieces.Length; i++)
            {
                roll -= Math.Max(1, i < t.siteWeights.Length ? t.siteWeights[i] : 1);
                if (roll < 0) return t.sitePieces[i];
            }
            return t.sitePieces[0];
        }
    }
}
