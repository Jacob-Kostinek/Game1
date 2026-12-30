using System.Collections.Generic;
using System.Text;
using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>Pure-logic self-tests for the V6-V8 environment systems (no scene needed). Run from the regression suite (F8 + Ctrl).</summary>
    public static class EnvironmentSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool ok = true;

            // layout: deterministic and valid (revised 150 x 150 m arena)
            ArenaSpec spec = ArenaSpec.Default;
            List<Placement> a = GrasslandsLayout.Generate(), b = GrasslandsLayout.Generate();
            ok &= Check(sb, "layout is deterministic", a.Count == b.Count && Same(a, b));
            List<string> problems = GrasslandsLayout.Validate(a, spec);
            ok &= Check(sb, "layout passes its own validation" + (problems.Count > 0 ? ": " + problems[0] : ""), problems.Count == 0);
            ok &= Check(sb, "layout has a useful number of pieces (" + a.Count + ")", a.Count > 200 && a.Count < 2500);
            ok &= Check(sb, "different seed gives a different scatter", !Same(a, GrasslandsLayout.Generate(GrasslandsLayout.DefaultSeed + 1)));
            ok &= Check(sb, "default arena is 150 x 150 m (nine times the original 50 x 50 m)", Mathf.Approximately(spec.halfW * spec.halfD * 4f, 22500f) && Mathf.Approximately(ArenaBounds.Legacy.Area * 9f, 22500f));

            // open combat space: 80 % or more of the floor is unobstructed, but the arena is not empty
            float open = GrasslandsLayout.OpenFraction(a, spec);
            ok &= Check(sb, "open combat space is between 80 % and 98.5 % (" + (open * 100f).ToString("0.0") + " %)", open >= 0.80f && open <= 0.985f);

            // collision classes of the revised rules
            PlaceClass pc; float pr; bool classesOk = true;
            string[] decorative = { "Env_Bush_A", "Env_Bush_B", "Env_Bush_Flowering", "Env_Rock_E", "Env_Rock_F", "Env_Grass_A", "Env_Grass_B", "Env_Grass_Tall", "Env_Flowers_A", "Env_Flowers_B", "Env_Flowers_C" };
            for (int i = 0; i < decorative.Length; i++) if (!GrasslandsLayout.TryGetInfo(decorative[i], out pc, out pr) || pc != PlaceClass.Decorative) classesOk = false;
            ok &= Check(sb, "grass, flowers, bushes and small rocks have no collision", classesOk);
            string[] lowBlock = { "Env_Tree_Stump", "Env_Rock_C", "Env_Log_Fallen_A", "Env_Log_Fallen_B" };
            classesOk = true;
            for (int i = 0; i < lowBlock.Length; i++) if (!GrasslandsLayout.TryGetInfo(lowBlock[i], out pc, out pr) || pc != PlaceClass.Low) classesOk = false;
            ok &= Check(sb, "stumps, medium rocks (Rock C) and logs block movement but not projectiles (Low)", classesOk);
            string[] solid = { "Env_Boulder_Large", "Env_Tree_OakA", "Env_Tree_Pine", "Env_Rock_Cluster", "Env_Ruin_Arch", "Env_Boundary_Cliff_6m", "Env_Boundary_Hedge_4m" };
            classesOk = true;
            for (int i = 0; i < solid.Length; i++) if (!GrasslandsLayout.TryGetInfo(solid[i], out pc, out pr) || pc != PlaceClass.Solid) classesOk = false;
            ok &= Check(sb, "boulders, large trees, large ruins and the boundary keep their collision", classesOk);
            bool placedDecorOk = true;
            for (int i = 0; i < a.Count; i++)
                if ((a[i].id.StartsWith("Env_Grass") || a[i].id.StartsWith("Env_Flowers") || a[i].id.StartsWith("Env_Bush") || a[i].id == "Env_Rock_E" || a[i].id == "Env_Rock_F") && a[i].cls != PlaceClass.Decorative) placedDecorOk = false;
            ok &= Check(sb, "no placed grass, flowers, bushes or small rocks block movement", placedDecorOk);

            // the boundary closes the arena on every side
            int nx, nz; GrasslandsLayout.BoundaryCounts(spec, out nx, out nz);
            ok &= Check(sb, "boundary piece counts scale with the arena (26 / 26 / 39)", nx == 26 && nz == 26 && GrasslandsLayout.HedgeCount(spec) == 39 && GrasslandsLayout.ExpectedCliffs(spec) == 78);

            // arena bounds maths
            var bounds = new ArenaBounds(new Vector2(10f, -4f), 20f, 10f);
            ok &= Check(sb, "bounds: contains / margin", bounds.Contains(new Vector3(29f, 0f, 5f), 0f) && !bounds.Contains(new Vector3(31f, 0f, 0f), 0f) && !bounds.Contains(new Vector3(29f, 0f, 5f), 2f));
            Vector3 clamped = bounds.Clamp(new Vector3(100f, 3f, -100f), 2f);
            ok &= Check(sb, "bounds: clamp keeps height and stays inside the margin", Mathf.Approximately(clamped.x, 28f) && Mathf.Approximately(clamped.z, -12f) && Mathf.Approximately(clamped.y, 3f));
            Vector3 corner = bounds.Sample(0f, 1f, 0f, 1f);
            ok &= Check(sb, "bounds: sample maps 0..1 onto the rectangle", Mathf.Approximately(corner.x, -10f) && Mathf.Approximately(corner.z, 6f) && Mathf.Approximately(corner.y, 1f));
            ArenaDefinition liveArena = ArenaRuntime.Definition;      // the self-test runs while the real arena is live: put it back afterwards
            ArenaRuntime.SetBoundsForTest(new ArenaBounds(Vector2.zero, 50f, 50f), true);
            bool published = ArenaRuntime.HasArena && Mathf.Approximately(ArenaRuntime.Current.halfWidth, 50f);
            ArenaRuntime.SetBoundsForTest(default(ArenaBounds), false);
            bool fellBack = !ArenaRuntime.HasArena && Mathf.Approximately(ArenaRuntime.Current.halfWidth, 25f);
            ArenaRuntime.Set(liveArena);
            ok &= Check(sb, "arena runtime publishes the bounds and falls back to the original 50 m arena", published && fellBack);

            // every id is known; spawn circle sits on the player spawn
            bool known = true, spawnCircle = false;
            for (int i = 0; i < a.Count; i++)
            {
                PlaceClass c; float r;
                if (!GrasslandsLayout.TryGetInfo(a[i].id, out c, out r)) known = false;
                if (a[i].id == "Env_Landmark_RespawnCircle" && Mathf.Abs(a[i].pos.z - spec.spawn.y) < 0.01f && Mathf.Abs(a[i].pos.x - spec.spawn.x) < 0.01f) spawnCircle = true;
            }
            ok &= Check(sb, "every placed asset is registered", known);
            ok &= Check(sb, "respawn circle marks the player spawn", spawnCircle);

            // paths connect start and centre
            ok &= Check(sb, "path network passes the start and the centre",
                GrasslandsLayout.DistanceToPaths(spec, spec.spawn + new Vector2(0f, 3f)) < 0.1f && GrasslandsLayout.DistanceToPaths(spec, spec.At(0f, -0.02f)) < 0.1f);

            // spawn presentation (pure parts)
            ok &= Check(sb, "rise: starts below the floor, ends on it, never goes up past it", Mathf.Approximately(EnemyRise.RiseOffset(0f, 1.7f), -1.7f) && Mathf.Approximately(EnemyRise.RiseOffset(1f, 1.7f), 0f)
                && EnemyRise.RiseOffset(0.5f, 1.7f) < 0f && EnemyRise.RiseOffset(0.5f, 1.7f) > EnemyRise.RiseOffset(0.2f, 1.7f));
            var sp = new VisualPreferences();
            ok &= Check(sb, "spawn particles: full count by default", SpawnPresentation.EffectiveCount(9, sp, SpawnTier.Normal) == 9);
            ok &= Check(sb, "spawn particles: elite and boss are bigger", SpawnPresentation.EffectiveCount(9, sp, SpawnTier.Elite) > 9 && SpawnPresentation.EffectiveCount(9, sp, SpawnTier.Boss) > SpawnPresentation.EffectiveCount(9, sp, SpawnTier.Elite));
            sp.reducedMotion = true;
            ok &= Check(sb, "spawn particles: none with reduced motion", SpawnPresentation.EffectiveCount(9, sp, SpawnTier.Normal) == 0);
            sp.reducedMotion = false; sp.particleDensity = 0.5f;
            ok &= Check(sb, "spawn particles: follow the particle density setting", SpawnPresentation.EffectiveCount(10, sp, SpawnTier.Normal) == 5);
            ok &= Check(sb, "spawn particles: capped per spawn", SpawnPresentation.EffectiveCount(24, new VisualPreferences(), SpawnTier.Boss) <= 48);
            var spawnStyle = new SpawnStyle();
            ok &= Check(sb, "spawn style defaults to the Grasslands ground emergence", spawnStyle.kind == SpawnStyleKind.GroundEmerge && spawnStyle.dustCount > 0 && spawnStyle.accentCount > 0 && spawnStyle.riseDepth > 0.5f);
            ok &= Check(sb, "decor culling: small decoration yes, big pieces / ground / landmarks no",
                DecorCuller.IsCullable("Env_Grass_A", EnvCollisionClass.Decorative, new Vector3(1f, 0.5f, 1f)) && !DecorCuller.IsCullable("Env_Tree_OakA", EnvCollisionClass.Solid, new Vector3(1f, 5f, 1f))
                && !DecorCuller.IsCullable("Env_Ground_GrassDark", EnvCollisionClass.Decorative, new Vector3(2f, 0.1f, 2f)) && !DecorCuller.IsCullable("Env_Landmark_Signpost", EnvCollisionClass.Decorative, new Vector3(1f, 2f, 1f))
                && !DecorCuller.IsCullable("Env_Flowers_A", EnvCollisionClass.Decorative, new Vector3(5f, 1f, 5f)));

            // occlusion fade geometry
            Vector3 cam = new Vector3(0f, 18f, -8f), player = new Vector3(0f, 1f, 0f);
            ok &= Check(sb, "fade: object on the sight line hides the player", OcclusionFader.Blocks(cam, player, new Vector3(0f, 9f, -4f), 2f));
            ok &= Check(sb, "fade: object far to the side does not", !OcclusionFader.Blocks(cam, player, new Vector3(9f, 9f, -4f), 2f));
            ok &= Check(sb, "fade: object behind the player does not", !OcclusionFader.Blocks(cam, player, new Vector3(0f, 1f, 6f), 2f));
            ok &= Check(sb, "fade: object behind the camera does not", !OcclusionFader.Blocks(cam, player, new Vector3(0f, 20f, -14f), 2f));

            // sway weight
            ok &= Check(sb, "sway: full near, none far, smooth between",
                Mathf.Approximately(SwayManager.DistanceWeight(5f), 1f) && Mathf.Approximately(SwayManager.DistanceWeight(40f), 0f)
                && SwayManager.DistanceWeight(24f) > 0f && SwayManager.DistanceWeight(24f) < 1f);

            // ambient particle rate follows the preferences
            var style = new AmbientStyle { ratePerSecond = 10f };
            var p = new VisualPreferences();
            ok &= Check(sb, "ambient: full rate at default settings", Mathf.Approximately(AmbientEffects.EffectiveRate(style, p), 10f * p.environmentEffects * p.particleDensity));
            p.reducedMotion = true;
            ok &= Check(sb, "ambient: none with reduced motion", AmbientEffects.EffectiveRate(style, p) == 0f);
            p.reducedMotion = false; p.environmentEffects = 0f;
            ok &= Check(sb, "ambient: none when environment effects are 0", AmbientEffects.EffectiveRate(style, p) == 0f);
            ok &= Check(sb, "environment effects survive Clamp()", Clamped(5f) <= 1f && Clamped(-3f) >= 0f);

            report = (ok ? "Environments: all checks passed\n" : "Environments: FAILURES\n") + sb;
            return ok;
        }

        private static float Clamped(float v)
        {
            var p = new VisualPreferences { environmentEffects = v };
            p.Clamp();
            return p.environmentEffects;
        }

        private static bool Same(List<Placement> x, List<Placement> y)
        {
            if (x.Count != y.Count) return false;
            for (int i = 0; i < x.Count; i++)
                if (x[i].id != y[i].id || x[i].pos != y[i].pos || !Mathf.Approximately(x[i].yaw, y[i].yaw)) return false;
            return true;
        }

        private static bool Check(StringBuilder sb, string name, bool ok)
        {
            if (!ok) sb.Append("  FAIL ").Append(name).Append('\n');
            return ok;
        }
    }
}
