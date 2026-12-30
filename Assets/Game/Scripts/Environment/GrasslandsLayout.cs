using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>How a placed environment piece takes part in gameplay (mirrors <see cref="EnvCollisionClass"/>).</summary>
    public enum PlaceClass { Decorative = 0, Low = 1, Solid = 2 }

    /// <summary>One piece of the Grasslands arena: which kit prefab, where, and how it behaves.</summary>
    public struct Placement
    {
        public string id;          // kit asset id, e.g. "Env_Tree_OakA" (= prefab name)
        public Vector3 pos;
        public float yaw;
        public float scale;
        public string section;
        public PlaceClass cls;
        public float radius;       // footprint used for spacing / validation (metres)
        public bool ground;        // flat ground overlay (patch / path)
    }

    /// <summary>The size and spawn point a layout is generated for. Everything in the layout is placed relative to it, so any arena size works.</summary>
    public struct ArenaSpec
    {
        public float halfW;
        public float halfD;
        public Vector2 spawn;

        public ArenaSpec(float halfW, float halfD, Vector2 spawn) { this.halfW = halfW; this.halfD = halfD; this.spawn = spawn; }

        /// <summary>The revised Grasslands arena: 100 x 100 m (the original was 50 x 50 m), player start near the south edge.</summary>
        public static ArenaSpec Default { get { return new ArenaSpec(75f, 75f, new Vector2(0f, -40f)); } }

        public static ArenaSpec FromDefinition(ArenaDefinition d) { return new ArenaSpec(d.halfWidth, d.halfDepth, d.playerSpawn - d.center); }

        public float MinHalf { get { return Mathf.Min(halfW, halfD); } }
        /// <summary>Position from fractions of the half extents (-1..1 on each axis).</summary>
        public Vector2 At(float fx, float fz) { return new Vector2(fx * halfW, fz * halfD); }
        /// <summary>No solid piece stands within this distance of the centre (large open combat space).</summary>
        public float InnerClear { get { return 0.34f * MinHalf; } }
    }

    /// <summary>
    /// The deterministic layout of the production Grasslands arena (V6-V8, revised). Pure data and maths: the editor tool
    /// (GrasslandsArenaBuilder) instantiates it, the self-tests validate it, and nothing here touches the scene.
    ///
    /// Design rules (the combat-readability contract):
    ///  - The size comes from an <see cref="ArenaSpec"/> (default 100 x 100 m). Visible natural boundaries (cliffs north, east and west; a hedge south) close
    ///    the playable floor; trees and rocks beyond them are scenery only.
    ///  - Large open combat space: at least 80 % of the playable floor (boundary band excluded) is free of anything that blocks movement
    ///    (<see cref="OpenFraction"/>; Validate enforces it). Decoration is concentrated in tree clusters, ruin and stone sites and around the boundary.
    ///  - Enemies chase in a straight line and do not path-find, so the inner area (<see cref="ArenaSpec.InnerClear"/> around the centre) holds only
    ///    decorative or LOW pieces. Solid clusters live in the outer sections, away from the dirt paths that connect them.
    ///  - Small decoration (grass, flowers, small bushes, small rocks, stumps) has no collider at all.
    ///  - The player spawn is kept clear of every blocking piece (4.5 m).
    ///  - Tall grass is kept out of the central combat area; decorative scatter thins out towards the centre.
    /// </summary>
    public static class GrasslandsLayout
    {
        public const int DefaultSeed = 6801;
        public const float SpawnClearRadius = 4.5f;
        /// <summary>Fraction of a piece's footprint radius that counts as obstruction (used by <see cref="OpenFraction"/>).</summary>
        public const float BlockingRadiusFactor = 0.9f;
        /// <summary>Width of the boundary band (metres) that is left out of the open-space measurement.</summary>
        public const float BoundaryBand = 3f;
        public const float MinOpenFraction = 0.80f;

        /// <summary>Gameplay class and footprint radius of each kit asset (kept in step with the Blender scripts; the builder cross-checks the prefabs).</summary>
        public static bool TryGetInfo(string id, out PlaceClass cls, out float radius)
        {
            cls = PlaceClass.Decorative; radius = 0.5f;
            switch (id)
            {
                case "Env_Tree_OakA": case "Env_Tree_OakB": case "Env_Tree_OakC": case "Env_Tree_Autumn": cls = PlaceClass.Solid; radius = 2.2f; return true;
                case "Env_Tree_Birch": cls = PlaceClass.Solid; radius = 1.6f; return true;
                case "Env_Tree_Pine": cls = PlaceClass.Solid; radius = 1.8f; return true;
                case "Env_Tree_Dead": cls = PlaceClass.Solid; radius = 1.3f; return true;
                case "Env_Tree_Stump": cls = PlaceClass.Low; radius = 0.7f; return true;
                case "Env_Bush_A": case "Env_Bush_B": case "Env_Bush_Flowering": radius = 0.9f; return true;
                case "Env_Grass_A": case "Env_Grass_B": case "Env_Grass_Tall": radius = 0.4f; return true;
                case "Env_Flowers_A": case "Env_Flowers_B": case "Env_Flowers_C": radius = 0.4f; return true;
                case "Env_Rock_C": cls = PlaceClass.Low; radius = 1.3f; return true;
                case "Env_Rock_D": cls = PlaceClass.Solid; radius = 1.0f; return true;
                case "Env_Rock_E": case "Env_Rock_F": radius = 0.6f; return true;
                case "Env_Rock_Cluster": cls = PlaceClass.Solid; radius = 1.8f; return true;
                case "Env_Boulder_Large": cls = PlaceClass.Solid; radius = 2.0f; return true;
                case "Env_Log_Fallen_A": case "Env_Log_Fallen_B": cls = PlaceClass.Low; radius = 1.6f; return true;
                case "Env_Ruin_Wall_Broken_A": cls = PlaceClass.Solid; radius = 2.3f; return true;
                case "Env_Ruin_Wall_Broken_B": cls = PlaceClass.Low; radius = 2.3f; return true;
                case "Env_Ruin_Pillar_Broken_A": cls = PlaceClass.Solid; radius = 0.9f; return true;
                case "Env_Ruin_Pillar_Broken_B": cls = PlaceClass.Low; radius = 0.9f; return true;
                case "Env_Ruin_Pillar_Fallen": cls = PlaceClass.Low; radius = 1.8f; return true;
                case "Env_Ruin_Arch": cls = PlaceClass.Solid; radius = 3.0f; return true;
                case "Env_Ruin_Platform": radius = 3.5f; return true;
                case "Env_Ruin_Steps": radius = 1.8f; return true;
                case "Env_Landmark_Monolith": cls = PlaceClass.Solid; radius = 1.4f; return true;
                case "Env_Landmark_Cairn": cls = PlaceClass.Solid; radius = 1.0f; return true;
                case "Env_Landmark_Signpost": cls = PlaceClass.Solid; radius = 0.6f; return true;
                case "Env_Landmark_Well": cls = PlaceClass.Solid; radius = 1.5f; return true;
                case "Env_Landmark_RespawnCircle": radius = 2.6f; return true;
                case "Env_Boundary_Cliff_6m": cls = PlaceClass.Solid; radius = 3.0f; return true;
                case "Env_Boundary_Hedge_4m": cls = PlaceClass.Solid; radius = 2.0f; return true;
                case "Env_Ground_GrassLight": case "Env_Ground_GrassDark": radius = 5f; return true;
                case "Env_Ground_Dirt_A": radius = 2.6f; return true;
                case "Env_Ground_Dirt_B": radius = 1.7f; return true;
                case "Env_Path_Straight_4m": case "Env_Path_Bend_90": radius = 2f; return true;
                default: return false;
            }
        }

        /// <summary>The dirt path network (centre lines). Fractions of the half extents, so it scales with the arena; a little wobble keeps it natural.</summary>
        public static void GetPathNodes(ArenaSpec spec, List<Vector2[]> segments)
        {
            segments.Clear();
            Vector2 s0 = spec.spawn + new Vector2(0f, 3f);
            Vector2 hub = spec.At(0f, -0.02f);
            Vector2 s1 = spec.At(0.04f, -0.62f), s2 = spec.At(-0.03f, -0.28f);
            Chain(segments, s0, s1, s2, hub);
            Vector2 sw = spec.At(-0.52f, -0.52f), se = spec.At(0.52f, -0.52f);
            Chain(segments, s1, spec.At(-0.26f, -0.56f), sw);
            Chain(segments, s1, spec.At(0.27f, -0.5f), se);
            Vector2 n1 = spec.At(-0.04f, 0.22f), n2 = spec.At(0.03f, 0.42f), temple = spec.At(0f, 0.64f);
            Chain(segments, hub, n1, n2, temple);
            Chain(segments, n2, spec.At(-0.25f, 0.48f), spec.At(-0.5f, 0.5f));
            Chain(segments, n2, spec.At(0.25f, 0.52f), spec.At(0.5f, 0.5f));
            Chain(segments, hub, spec.At(-0.28f, -0.07f), spec.At(-0.58f, -0.04f));
            Chain(segments, hub, spec.At(0.3f, -0.03f), spec.At(0.58f, -0.08f));
        }

        private static void Chain(List<Vector2[]> segments, params Vector2[] points)
        {
            for (int i = 0; i + 1 < points.Length; i++) segments.Add(new[] { points[i], points[i + 1] });
        }

        public static float DistanceToPaths(ArenaSpec spec, Vector2 p)
        {
            var segs = new List<Vector2[]>();
            GetPathNodes(spec, segs);
            float best = float.MaxValue;
            for (int i = 0; i < segs.Count; i++)
            {
                Vector2 a = segs[i][0], b = segs[i][1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
            }
            return best;
        }

        // ---------------------------------------------------------------------------------------------------------------------------------

        public static List<Placement> Generate(int seed = DefaultSeed) { return Generate(ArenaSpec.Default, seed); }

        public static List<Placement> Generate(ArenaSpec spec, int seed = DefaultSeed)
        {
            var list = new List<Placement>(900);
            var rng = new System.Random(seed);
            Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);
            float hw = spec.halfW, hd = spec.halfD;

            // --- 1. natural boundaries (the playable floor is closed on every side) ---
            int nx, nz;
            BoundaryCounts(spec, out nx, out nz);
            for (int i = 0; i < nx; i++)
            {
                float x = -(hw - 2f) + i * ((2f * hw - 4f) / (nx - 1));
                Add(list, "Env_Boundary_Cliff_6m", x, hd - 0.6f, 0f, 1f, "Boundary North");
            }
            for (int i = 0; i < nz; i++)
            {
                float z = -(hd - 2f) + i * ((2f * hd - 4f) / (nz - 1));
                Add(list, "Env_Boundary_Cliff_6m", hw - 0.6f, z, 90f, 1f, "Boundary East");
                Add(list, "Env_Boundary_Cliff_6m", -(hw - 0.6f), z, 270f, 1f, "Boundary West");
            }
            int nh = HedgeCount(spec);
            for (int i = 0; i < nh; i++)
                Add(list, "Env_Boundary_Hedge_4m", -(hw + 1f) + i * ((2f * hw + 2f) / (nh - 1)), -(hd - 0.5f), 0f, 1f, "Boundary South");

            // --- 2. sites: distinct places joined by the dirt paths (offsets are metres from the site centre) ---
            // Start area: recognisable respawn circle, sign, soft planting
            Vector2 st = spec.spawn;
            Add(list, "Env_Landmark_RespawnCircle", st.x, st.y, 0f, 1f, "Start", 0.012f);
            Put(list, st, "Env_Landmark_Signpost", 4.3f, 3.5f, 200f, "Start");
            Put(list, st, "Env_Bush_A", -5.7f, -1.6f, 20f, "Start");
            Put(list, st, "Env_Bush_B", 5.2f, -1.8f, 140f, "Start", 1.1f);
            Put(list, st, "Env_Bush_Flowering", -6.5f, 2.5f, 70f, "Start");
            Put(list, st, "Env_Flowers_A", 4.6f, 1.2f, 10f, "Start");
            Put(list, st, "Env_Flowers_B", -3.4f, 3.8f, 100f, "Start");

            // Centre: a ruined paved circle with low pieces only (nothing solid where enemies converge)
            Vector2 c = spec.At(0f, 0.05f);
            Put(list, c, "Env_Ruin_Platform", 0f, 0f, 12f, "Central Ruins");
            Put(list, c, "Env_Ruin_Steps", 0f, -3.1f, 0f, "Central Ruins");
            Put(list, c, "Env_Ruin_Pillar_Fallen", -5.2f, 2.5f, 24f, "Central Ruins");
            Put(list, c, "Env_Ruin_Wall_Broken_B", 5.6f, 3.5f, 100f, "Central Ruins");
            Put(list, c, "Env_Rock_E", -3.0f, 6.3f, 40f, "Central Ruins");
            Put(list, c, "Env_Rock_F", 3.6f, -7.1f, 200f, "Central Ruins");
            Put(list, c, "Env_Rock_C", 7.4f, -10.0f, 60f, "Central Ruins");
            Put(list, c, "Env_Tree_Stump", -6.8f, -8.5f, 0f, "Central Ruins");

            // North-west: the Old Grove (a tight cluster of trees)
            c = spec.At(-0.62f, 0.62f);
            Put(list, c, "Env_Tree_OakA", 0f, 0f, 30f, "Old Grove", 1.1f);
            Put(list, c, "Env_Tree_OakB", 6.5f, 3.0f, 140f, "Old Grove");
            Put(list, c, "Env_Tree_OakC", -5.5f, -3.5f, 260f, "Old Grove", 1.05f);
            Put(list, c, "Env_Tree_Birch", 3.0f, -6.5f, 10f, "Old Grove");
            Put(list, c, "Env_Tree_Autumn", -4.5f, 5.5f, 200f, "Old Grove");
            Put(list, c, "Env_Tree_Pine", 8.5f, -2.5f, 90f, "Old Grove");
            Put(list, c, "Env_Tree_Dead", -9.5f, 1.0f, 60f, "Old Grove");
            Put(list, c, "Env_Log_Fallen_A", -1.5f, -9.0f, 25f, "Old Grove");
            Put(list, c, "Env_Bush_Flowering", 2.0f, -3.2f, 90f, "Old Grove");
            Put(list, c, "Env_Bush_A", 5.0f, -8.0f, 200f, "Old Grove");
            Put(list, c, "Env_Flowers_C", 0f, -5.0f, 0f, "Old Grove", 1.2f);
            Put(list, c, "Env_Rock_E", -7.0f, -6.0f, 20f, "Old Grove");

            // North-east: the Standing Stones
            c = spec.At(0.6f, 0.56f);
            Put(list, c, "Env_Landmark_Monolith", 0f, 0f, 330f, "Standing Stones");
            Put(list, c, "Env_Rock_D", 7.0f, 2.0f, 15f, "Standing Stones");
            Put(list, c, "Env_Rock_D", -6.5f, 5.0f, 80f, "Standing Stones");
            Put(list, c, "Env_Rock_D", 2.0f, -7.5f, 150f, "Standing Stones");
            Put(list, c, "Env_Rock_D", -5.0f, -5.5f, 200f, "Standing Stones");
            Put(list, c, "Env_Landmark_Cairn", 4.5f, 6.5f, 0f, "Standing Stones");
            Put(list, c, "Env_Rock_Cluster", -9.5f, -1.0f, 210f, "Standing Stones");
            Put(list, c, "Env_Tree_Pine", 9.5f, -6.0f, 90f, "Standing Stones");
            Put(list, c, "Env_Flowers_A", 3.0f, 2.0f, 40f, "Standing Stones", 1.2f);
            Put(list, c, "Env_Rock_E", -2.0f, 3.0f, 70f, "Standing Stones");

            // West: the Ruined Hall (ancient ruins)
            c = spec.At(-0.72f, -0.02f);
            Put(list, c, "Env_Ruin_Wall_Broken_A", 0f, -8.0f, 90f, "Ruined Hall");
            Put(list, c, "Env_Ruin_Wall_Broken_B", 0f, 8.0f, 80f, "Ruined Hall");
            Put(list, c, "Env_Ruin_Arch", 3.5f, 0f, 90f, "Ruined Hall");
            Put(list, c, "Env_Ruin_Pillar_Broken_A", -4.0f, 10.0f, 0f, "Ruined Hall");
            Put(list, c, "Env_Ruin_Pillar_Broken_B", -5.0f, -9.5f, 40f, "Ruined Hall");
            Put(list, c, "Env_Ruin_Steps", 10.5f, 0f, 90f, "Ruined Hall");
            Put(list, c, "Env_Rock_E", -5.0f, -1.0f, 10f, "Ruined Hall");
            Put(list, c, "Env_Tree_Dead", -7.0f, 6.0f, 60f, "Ruined Hall");

            // East: the Meadow with the old well
            c = spec.At(0.72f, -0.08f);
            Put(list, c, "Env_Landmark_Well", 0f, 0f, 0f, "Meadow");
            Put(list, c, "Env_Boulder_Large", 7.0f, -8.0f, 130f, "Meadow");
            Put(list, c, "Env_Rock_Cluster", 6.5f, 6.0f, 70f, "Meadow");
            Put(list, c, "Env_Tree_Dead", -8.0f, -5.0f, 200f, "Meadow");
            Put(list, c, "Env_Bush_Flowering", -4.0f, 4.0f, 30f, "Meadow");
            Put(list, c, "Env_Bush_Flowering", 4.0f, -4.0f, 120f, "Meadow");
            Put(list, c, "Env_Log_Fallen_B", -6.0f, 7.0f, 100f, "Meadow");
            Put(list, c, "Env_Flowers_B", 2.5f, 3.5f, 0f, "Meadow", 1.3f);
            Put(list, c, "Env_Flowers_A", -2.5f, -3.0f, 90f, "Meadow", 1.2f);

            // South-west and south-east groves
            c = spec.At(-0.6f, -0.55f);
            Put(list, c, "Env_Tree_Birch", 0f, 0f, 20f, "South-West Grove");
            Put(list, c, "Env_Tree_Birch", 6.0f, -4.0f, 120f, "South-West Grove", 1.05f);
            Put(list, c, "Env_Tree_Pine", -6.5f, -3.5f, 250f, "South-West Grove");
            Put(list, c, "Env_Tree_Pine", 3.5f, 5.5f, 70f, "South-West Grove");
            Put(list, c, "Env_Tree_OakB", -3.0f, 7.5f, 300f, "South-West Grove");
            Put(list, c, "Env_Bush_B", -2.5f, -4.5f, 60f, "South-West Grove");
            Put(list, c, "Env_Bush_A", 7.0f, 2.0f, 140f, "South-West Grove");
            Put(list, c, "Env_Rock_D", -8.0f, 3.0f, 30f, "South-West Grove");
            Put(list, c, "Env_Tree_Stump", 1.5f, -8.0f, 20f, "South-West Grove");
            c = spec.At(0.6f, -0.55f);
            Put(list, c, "Env_Tree_Pine", 0f, 0f, 70f, "South-East Grove");
            Put(list, c, "Env_Tree_Autumn", -6.0f, -4.0f, 190f, "South-East Grove");
            Put(list, c, "Env_Tree_OakB", 6.5f, -3.0f, 300f, "South-East Grove");
            Put(list, c, "Env_Tree_Birch", 3.0f, 6.0f, 10f, "South-East Grove");
            Put(list, c, "Env_Tree_OakA", -4.0f, 6.5f, 100f, "South-East Grove");
            Put(list, c, "Env_Bush_A", -1.5f, -5.5f, 140f, "South-East Grove");
            Put(list, c, "Env_Bush_B", 8.0f, 3.0f, 60f, "South-East Grove");
            Put(list, c, "Env_Rock_D", -8.5f, 2.0f, 150f, "South-East Grove");
            Put(list, c, "Env_Tree_Stump", 2.0f, -8.0f, 20f, "South-East Grove");

            // North: a fallen temple (substantial ancient ruins at the far edge of the arena)
            c = spec.At(0f, 0.78f);
            Put(list, c, "Env_Ruin_Arch", 0f, 0f, 0f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Wall_Broken_A", -7.5f, 0.5f, 0f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Wall_Broken_A", 7.5f, 0.5f, 0f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Pillar_Broken_A", -13.5f, 2.0f, 0f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Pillar_Broken_A", 13.5f, 2.0f, 0f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Pillar_Broken_B", -4.5f, -5.0f, 30f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Pillar_Fallen", 5.0f, -6.0f, 340f, "Fallen Temple");
            Put(list, c, "Env_Ruin_Steps", 0f, -4.0f, 0f, "Fallen Temple");

            // Boundary clusters: decoration is concentrated along the edges and in the corners
            EdgeCluster(list, spec, spec.At(-0.84f, 0.38f), "West Edge", "Env_Tree_OakA", "Env_Tree_Birch", "Env_Tree_Pine");
            EdgeCluster(list, spec, spec.At(0.84f, 0.40f), "East Edge", "Env_Tree_Autumn", "Env_Tree_Pine", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(-0.80f, 0.86f), "North-West Corner", "Env_Tree_OakB", "Env_Tree_OakA", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(0.82f, 0.84f), "North-East Corner", "Env_Tree_Pine", "Env_Tree_Autumn", "Env_Tree_OakC");
            EdgeCluster(list, spec, spec.At(-0.82f, -0.86f), "South-West Corner", "Env_Tree_Birch", "Env_Tree_Pine", "Env_Tree_OakB");
            EdgeCluster(list, spec, spec.At(0.82f, -0.86f), "South-East Corner", "Env_Tree_OakA", "Env_Tree_Birch", "Env_Tree_Pine");
            EdgeCluster(list, spec, spec.At(-0.84f, 0.64f), "West Edge North", "Env_Tree_Autumn", "Env_Tree_OakC", "Env_Tree_Pine");
            EdgeCluster(list, spec, spec.At(0.84f, 0.66f), "East Edge North", "Env_Tree_OakB", "Env_Tree_Birch", "Env_Tree_Dead");
            EdgeCluster(list, spec, spec.At(-0.62f, 0.9f), "North Edge West", "Env_Tree_OakC", "Env_Tree_Pine", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(0.64f, 0.9f), "North Edge East", "Env_Tree_Birch", "Env_Tree_OakA", "Env_Tree_Autumn");
            EdgeCluster(list, spec, spec.At(-0.64f, -0.88f), "South Edge West", "Env_Tree_Pine", "Env_Tree_OakB", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(0.66f, -0.88f), "South Edge East", "Env_Tree_Autumn", "Env_Tree_Birch", "Env_Tree_Pine");
            EdgeCluster(list, spec, spec.At(-0.84f, -0.2f), "West Edge South", "Env_Tree_Pine", "Env_Tree_Dead", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(0.84f, -0.42f), "East Edge South", "Env_Tree_OakC", "Env_Tree_Birch", "Env_Tree_Autumn");
            EdgeCluster(list, spec, spec.At(-0.84f, -0.56f), "West Edge Far South", "Env_Tree_OakA", "Env_Tree_Pine", "Env_Tree_Birch");
            EdgeCluster(list, spec, spec.At(0.88f, -0.18f), "East Edge Middle", "Env_Tree_Pine", "Env_Tree_OakC", "Env_Tree_Autumn");
            c = spec.At(-0.36f, 0.9f);
            Put(list, c, "Env_Rock_Cluster", 0f, 0f, 40f, "North Edge");
            Put(list, c, "Env_Boulder_Large", 7.0f, 1.5f, 300f, "North Edge");
            Put(list, c, "Env_Rock_E", 3.5f, -2.0f, 70f, "North Edge");
            c = spec.At(0.4f, 0.92f);
            Put(list, c, "Env_Boulder_Large", 0f, 0f, 60f, "North Edge");
            Put(list, c, "Env_Tree_Pine", -6.5f, -1.0f, 30f, "North Edge");
            Put(list, c, "Env_Tree_Autumn", 6.5f, 0.5f, 150f, "North Edge");
            c = spec.At(-0.38f, -0.9f);
            Put(list, c, "Env_Tree_Birch", 0f, 0f, 110f, "South Edge");
            Put(list, c, "Env_Tree_Birch", 5.5f, 1.5f, 200f, "South Edge", 1.05f);
            Put(list, c, "Env_Bush_B", 2.5f, -3.0f, 20f, "South Edge");
            c = spec.At(0.34f, -0.92f);
            Put(list, c, "Env_Tree_Pine", 0f, 0f, 250f, "South Edge");
            Put(list, c, "Env_Rock_Cluster", 7.0f, 0.5f, 120f, "South Edge");
            Put(list, c, "Env_Bush_A", -3.5f, -2.0f, 90f, "South Edge");

            // --- 3. perimeter scenery beyond the boundary (visible from the Tactical camera, never reachable) ---
            int outer = 0, guard = 0;
            float ring = 22f;
            while (outer < 100 && guard++ < 4000)
            {
                float x = R(-(hw + ring), hw + ring), z = R(-(hd + ring), hd + ring);
                if (Mathf.Abs(x) < hw + 2.5f && Mathf.Abs(z) < hd + 2.5f) continue;
                string id;
                float roll = R(0f, 1f);
                if (roll < 0.20f) id = "Env_Tree_OakA"; else if (roll < 0.34f) id = "Env_Tree_OakB"; else if (roll < 0.46f) id = "Env_Tree_OakC";
                else if (roll < 0.60f) id = "Env_Tree_Pine"; else if (roll < 0.72f) id = "Env_Tree_Birch"; else if (roll < 0.80f) id = "Env_Tree_Autumn";
                else if (roll < 0.90f) id = "Env_Rock_Cluster"; else id = "Env_Boulder_Large";
                if (!Free(list, id, x, z, 0.8f)) continue;
                Add(list, id, x, z, R(0f, 360f), R(0.9f, 1.25f), "Perimeter Scenery");
                outer++;
            }

            // --- 4. ground: dirt paths, dirt patches, grass colour patches ---
            var segs = new List<Vector2[]>();
            GetPathNodes(spec, segs);
            for (int s2 = 0; s2 < segs.Count; s2++)
            {
                Vector2 a = segs[s2][0], b = segs[s2][1];
                float len = (b - a).magnitude;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
                float yaw = Mathf.Atan2(-(b.y - a.y), b.x - a.x) * Mathf.Rad2Deg;
                for (int i = 0; i < n; i++)
                {
                    Vector2 cc = a + (b - a) * ((i + 0.5f) / n);
                    var p = MakePlacement("Env_Path_Straight_4m", cc.x, cc.y, yaw, 1f, "Paths", 0.006f);
                    p.ground = true;
                    list.Add(p);
                }
                var node = MakePlacement(s2 % 2 == 0 ? "Env_Ground_Dirt_A" : "Env_Ground_Dirt_B", b.x, b.y, R(0f, 360f), 1.1f, "Paths", 0.012f);
                node.ground = true;
                list.Add(node);
            }
            Vector2 hubPos = spec.At(0f, -0.02f);
            var hub = MakePlacement("Env_Ground_Dirt_A", hubPos.x, hubPos.y, 0f, 1.5f, "Paths", 0.012f); hub.ground = true; list.Add(hub);

            int patches = 0; guard = 0;
            int patchTarget = Mathf.RoundToInt(30f * (hw * hd) / (25f * 25f) * 0.55f);
            var patchList = new List<Placement>();
            while (patches < patchTarget && guard++ < patchTarget * 80)
            {
                float x = R(-(hw - 2f), hw - 2f), z = R(-(hd - 2f), hd - 2f);
                float sc = R(0.8f, 1.5f);
                float r = 5f * sc;
                bool clash = false;
                for (int i = 0; i < patchList.Count; i++)
                {
                    float d = new Vector2(patchList[i].pos.x - x, patchList[i].pos.z - z).magnitude;
                    if (d < 0.8f * (patchList[i].radius + r)) { clash = true; break; }
                }
                if (clash) continue;
                var p = MakePlacement(patches % 2 == 0 ? "Env_Ground_GrassLight" : "Env_Ground_GrassDark", x, z, R(0f, 360f), sc, "Ground Colour", 0f);
                p.radius = r; p.ground = true;
                patchList.Add(p);
                patches++;
            }
            list.AddRange(patchList);

            // --- 5. vegetation scatter: decorative only (no colliders), dense near the boundary, sparse in the combat areas ---
            float areaScale = (hw * hd) / (25f * 25f);          // 9 for the 150 x 150 m arena
            Scatter(list, rng, spec, "Env_Grass_A", Mathf.RoundToInt(46f * areaScale * 0.55f), 0.9f, 1.3f, false);
            Scatter(list, rng, spec, "Env_Grass_B", Mathf.RoundToInt(40f * areaScale * 0.55f), 0.9f, 1.3f, false);
            Scatter(list, rng, spec, "Env_Grass_Tall", Mathf.RoundToInt(26f * areaScale * 0.55f), 0.9f, 1.2f, true);
            Scatter(list, rng, spec, "Env_Flowers_A", Mathf.RoundToInt(12f * areaScale * 0.55f), 0.9f, 1.3f, false);
            Scatter(list, rng, spec, "Env_Flowers_B", Mathf.RoundToInt(12f * areaScale * 0.55f), 0.9f, 1.3f, false);
            Scatter(list, rng, spec, "Env_Flowers_C", Mathf.RoundToInt(12f * areaScale * 0.55f), 0.9f, 1.3f, false);
            Scatter(list, rng, spec, "Env_Bush_A", Mathf.RoundToInt(5f * areaScale * 0.55f), 0.9f, 1.2f, true);
            Scatter(list, rng, spec, "Env_Bush_B", Mathf.RoundToInt(5f * areaScale * 0.55f), 0.9f, 1.2f, true);
            Scatter(list, rng, spec, "Env_Rock_E", Mathf.RoundToInt(6f * areaScale * 0.55f), 0.8f, 1.3f, true);
            Scatter(list, rng, spec, "Env_Rock_F", Mathf.RoundToInt(6f * areaScale * 0.55f), 0.8f, 1.3f, true);
            Scatter(list, rng, spec, "Env_Rock_C", Mathf.RoundToInt(2f * areaScale * 0.55f), 0.8f, 1.2f, true);
            Scatter(list, rng, spec, "Env_Tree_Stump", Mathf.RoundToInt(2f * areaScale * 0.55f), 0.9f, 1.2f, true);
            return list;
        }

        /// <summary>Number of boundary pieces on the north side (= each of the other two cliff sides' counts are given by nz).</summary>
        public static void BoundaryCounts(ArenaSpec spec, out int northCount, out int sideCount)
        {
            northCount = Mathf.CeilToInt((2f * spec.halfW - 4f) / 6f) + 1;
            sideCount = Mathf.CeilToInt((2f * spec.halfD - 4f) / 6f) + 1;
        }

        public static int HedgeCount(ArenaSpec spec) { return Mathf.CeilToInt((2f * spec.halfW + 2f) / 4f) + 1; }

        /// <summary>Cliff pieces a valid layout contains for this size.</summary>
        public static int ExpectedCliffs(ArenaSpec spec)
        {
            int nx, nz;
            BoundaryCounts(spec, out nx, out nz);
            return nx + 2 * nz;
        }

        // ---------------------------------------------------------------------------------------------------------------------------------

        private static void Put(List<Placement> list, Vector2 c, string id, float dx, float dz, float yaw, string section, float scale = 1f)
        {
            Add(list, id, c.x + dx, c.y + dz, yaw, scale, section);
        }

        /// <summary>A small cluster of three trees (the given ids) with a bush, kept against the boundary.</summary>
        private static void EdgeCluster(List<Placement> list, ArenaSpec spec, Vector2 c, string section, string a, string b, string d)
        {
            // keep the whole cluster (offsets reach 5.5 m east, 4.5 m north and west) inside the playable floor
            c = new Vector2(Mathf.Clamp(c.x, -(spec.halfW - 7.5f), spec.halfW - 7.5f), Mathf.Clamp(c.y, -(spec.halfD - 6.5f), spec.halfD - 6.5f));
            Put(list, c, a, 0f, 0f, 20f, section);
            Put(list, c, b, 5.5f, 3.0f, 140f, section);
            Put(list, c, d, -4.5f, 4.5f, 250f, section);
            Put(list, c, "Env_Bush_A", 2.0f, -4.0f, 70f, section);
        }

        internal static Placement MakePlacement(string id, float x, float z, float yaw, float scale, string section, float y)
        {
            PlaceClass cls; float radius;
            if (!TryGetInfo(id, out cls, out radius)) throw new ArgumentException("Unknown environment asset: " + id);
            return new Placement { id = id, pos = new Vector3(x, y, z), yaw = yaw, scale = scale, section = section, cls = cls, radius = radius * scale };
        }

        internal static void Add(List<Placement> list, string id, float x, float z, float yaw, float scale, string section, float y = 0f)
        {
            list.Add(MakePlacement(id, x, z, yaw, scale, section, y));
        }

        /// <summary>True when a new piece at (x,z) keeps its distance from every non-ground piece already placed.</summary>
        internal static bool Free(List<Placement> list, string id, float x, float z, float gap)
        {
            PlaceClass cls; float r;
            if (!TryGetInfo(id, out cls, out r)) return false;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].ground) continue;
                float d = new Vector2(list[i].pos.x - x, list[i].pos.z - z).magnitude;
                float need = (list[i].radius + r) * 0.75f + gap;
                if (d < need) return false;
            }
            return true;
        }

        /// <summary>
        /// Decorative scatter. The chance to keep a candidate rises from 12 % at the centre to 100 % at the boundary, so the combat areas stay open
        /// and the edges are rich. Tall plants and bushes ("outerOnly") stay out of the inner combat area completely.
        /// </summary>
        private static void Scatter(List<Placement> list, System.Random rng, ArenaSpec spec, string id, int count, float sMin, float sMax, bool outerOnly)
        {
            PlaceClass cls; float r;
            TryGetInfo(id, out cls, out r);
            int placed = 0, guard = 0;
            while (placed < count && guard++ < count * 60)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (spec.halfW - 2.5f);
                float z = (float)(rng.NextDouble() * 2.0 - 1.0) * (spec.halfD - 2.5f);
                Vector2 p = new Vector2(x, z);
                float edge = Mathf.Clamp01((Mathf.Max(Mathf.Abs(x) / spec.halfW, Mathf.Abs(z) / spec.halfD) - 0.3f) / 0.6f);
                if (rng.NextDouble() > 0.12 + 0.88 * edge) continue;                         // sparse in the middle, rich at the edges
                if ((p - spec.spawn).magnitude < SpawnClearRadius + 1.6f) continue;           // keep the respawn circle clean (solid decoration must not block it)
                if (p.magnitude < spec.InnerClear && (outerOnly || id == "Env_Grass_Tall")) continue;   // tall plants stay out of the combat centre
                if (DistanceToPaths(spec, p) < 1.7f) continue;                               // keep the dirt paths open
                if (!Free(list, id, x, z, 0.2f)) continue;
                float scale = sMin + (float)rng.NextDouble() * (sMax - sMin);
                float yaw = (float)rng.NextDouble() * 360f;
                Add(list, id, x, z, yaw, scale, "Vegetation");
                placed++;
            }
        }

        // ---------------------------------------------------------------------------------------------------------------------------------
        // Open-space measurement and validation (used by the self-test and by the builder). Validate returns a list of problems; empty = ok.

        /// <summary>
        /// Share of the playable floor (boundary band left out) that is free of pieces that block movement (Low and Solid, footprint = 90 % of the
        /// spacing radius, i.e. tree canopies count as obstruction although only the trunk blocks movement). Sampled on a 1 m grid. Decorative pieces never count.
        /// </summary>
        public static float OpenFraction(List<Placement> list, ArenaSpec spec)
        {
            int blocking = 0;
            var cx = new float[list.Count]; var cz = new float[list.Count]; var cr = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                Placement p = list[i];
                if (p.ground || p.cls == PlaceClass.Decorative) continue;
                if (p.section.StartsWith("Boundary") || p.section == "Perimeter Scenery") continue;
                cx[blocking] = p.pos.x; cz[blocking] = p.pos.z; cr[blocking] = p.radius * BlockingRadiusFactor; blocking++;
            }
            int total = 0, blockedCells = 0;
            for (float x = -(spec.halfW - BoundaryBand) + 0.5f; x < spec.halfW - BoundaryBand; x += 1f)
            {
                for (float z = -(spec.halfD - BoundaryBand) + 0.5f; z < spec.halfD - BoundaryBand; z += 1f)
                {
                    total++;
                    for (int i = 0; i < blocking; i++)
                    {
                        float dx = cx[i] - x, dz = cz[i] - z;
                        if (dx * dx + dz * dz < cr[i] * cr[i]) { blockedCells++; break; }
                    }
                }
            }
            return total == 0 ? 1f : 1f - (float)blockedCells / total;
        }

        public static List<string> Validate(List<Placement> list) { return Validate(list, ArenaSpec.Default); }

        public static List<string> Validate(List<Placement> list, ArenaSpec spec)
        {
            var problems = new List<string>();
            Vector2 spawn = spec.spawn;
            int cliffs = 0, hedges = 0;
            for (int i = 0; i < list.Count; i++)
            {
                Placement p = list[i];
                Vector2 xz = new Vector2(p.pos.x, p.pos.z);
                if (p.id.StartsWith("Env_Boundary_Cliff")) cliffs++;
                if (p.id.StartsWith("Env_Boundary_Hedge")) hedges++;
                bool blocks = p.cls != PlaceClass.Decorative;
                bool scenery = p.section == "Perimeter Scenery" || p.section.StartsWith("Boundary");
                if (blocks && !scenery && (xz - spawn).magnitude < SpawnClearRadius + p.radius * 0.5f)
                    problems.Add(p.id + " (" + p.section + ") blocks the player spawn area");
                if (p.cls == PlaceClass.Solid && !scenery && xz.magnitude < spec.InnerClear - 2f)
                    problems.Add(p.id + " (" + p.section + ") is a solid piece inside the combat centre (" + xz + ")");
                if (!scenery && !p.ground && (Mathf.Abs(xz.x) > spec.halfW - 1f || Mathf.Abs(xz.y) > spec.halfD - 1f))
                    problems.Add(p.id + " (" + p.section + ") lies outside the playable floor (" + xz + ")");
                if (p.id == "Env_Grass_Tall" && xz.magnitude < spec.InnerClear)
                    problems.Add("tall grass in the combat centre (" + xz + ")");
            }
            int expected = ExpectedCliffs(spec);
            if (cliffs != expected) problems.Add("boundary: expected " + expected + " cliff pieces, found " + cliffs);
            if (hedges != HedgeCount(spec)) problems.Add("boundary: expected " + HedgeCount(spec) + " hedge pieces, found " + hedges);

            // blocking sections must not overlap each other (hand-placed + scatter)
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].ground || list[i].cls == PlaceClass.Decorative) continue;
                if (list[i].section.StartsWith("Boundary") || list[i].section == "Perimeter Scenery") continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    if (list[j].ground || list[j].cls == PlaceClass.Decorative) continue;
                    if (list[j].section.StartsWith("Boundary") || list[j].section == "Perimeter Scenery") continue;
                    float d = new Vector2(list[i].pos.x - list[j].pos.x, list[i].pos.z - list[j].pos.z).magnitude;
                    if (d < (list[i].radius + list[j].radius) * 0.45f)
                        problems.Add(list[i].id + " and " + list[j].id + " overlap (" + list[i].section + ")");
                }
            }

            float open = OpenFraction(list, spec);
            if (open < MinOpenFraction) problems.Add("only " + (open * 100f).ToString("0.0") + "% of the playable floor is open (needs at least " + (MinOpenFraction * 100f).ToString("0") + "%)");
            if (open > 0.985f) problems.Add("the arena is nearly empty (" + (open * 100f).ToString("0.0") + "% open): the environment needs more identity");
            return problems;
        }
    }
}
