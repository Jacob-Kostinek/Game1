using System.Text;
using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>Pure-logic self-tests for enemy spawn placement (V6-V8 revision): ranking, camera view test, ring sampling and the config defaults. No scene needed.</summary>
    public static class SpawnSelfTest
    {
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool ok = true;

            ok &= Check(sb, "rank: off camera with a clear line beats everything, visible and blocked is worst",
                SpawnPlanner.Score(false, true) == 0 && SpawnPlanner.Score(false, false) == 1 && SpawnPlanner.Score(true, true) == 2 && SpawnPlanner.Score(true, false) == 3);
            ok &= Check(sb, "view: the middle of the screen is visible", SpawnPlanner.InView(new Vector3(0.5f, 0.5f, 10f), 0f));
            ok &= Check(sb, "view: just outside the edge is hidden without a margin and visible with one", !SpawnPlanner.InView(new Vector3(1.05f, 0.5f, 10f), 0f) && SpawnPlanner.InView(new Vector3(1.05f, 0.5f, 10f), 0.1f));
            ok &= Check(sb, "view: a point behind the camera is never visible", !SpawnPlanner.InView(new Vector3(0.5f, 0.5f, -3f), 0.2f));
            ok &= Check(sb, "view: far outside the screen is hidden even with a margin", !SpawnPlanner.InView(new Vector3(1.6f, 0.5f, 10f), 0.12f) && !SpawnPlanner.InView(new Vector3(0.5f, -0.4f, 10f), 0.12f));

            bool ring = true;
            for (int i = 0; i < 200; i++)
            {
                Vector2 p = SpawnPlanner.RingPoint(new Vector2(5f, -3f), 10f, 40f, (i * 0.0137f) % 1f, (i * 0.0713f) % 1f);
                float d = (p - new Vector2(5f, -3f)).magnitude;
                if (d < 9.99f || d > 40.01f) ring = false;
            }
            ok &= Check(sb, "ring: every candidate lies between the minimum and maximum distance from the player", ring);
            Vector2 near = SpawnPlanner.RingPoint(Vector2.zero, 10f, 40f, 0f, 0f), far = SpawnPlanner.RingPoint(Vector2.zero, 10f, 40f, 0f, 1f);
            ok &= Check(sb, "ring: the two ends of the range map to the two radii", Mathf.Abs(near.magnitude - 10f) < 0.01f && Mathf.Abs(far.magnitude - 40f) < 0.01f);

            var cfg = ScriptableObject.CreateInstance<EnemySpawnerConfig>();
            bool defaults = cfg.useArenaBounds && cfg.preferOffCamera && cfg.positionAttempts >= 6 && cfg.maxSpawnsPerFrame >= 1
                && cfg.visibleSpawnDelaySeconds > 0f && cfg.visibleSpawnDelaySeconds <= 2f && cfg.maxDistanceFromPlayer > cfg.minDistanceFromPlayer;
            // the old values are untouched
            bool oldValues = cfg.maxAlive == 3 && Mathf.Approximately(cfg.respawnDelaySeconds, 2f) && Mathf.Approximately(cfg.minDistanceFromPlayer, 10f);
            Object.DestroyImmediate(cfg);
            ok &= Check(sb, "config: new options have safe defaults (activation delay 0 to 2 s) and the old values are unchanged", defaults && oldValues);

            report = (ok ? "Spawning: all checks passed\n" : "Spawning: FAILURES\n") + sb;
            return ok;
        }

        private static bool Check(StringBuilder sb, string name, bool ok)
        {
            if (!ok) sb.Append("  FAIL ").Append(name).Append('\n');
            return ok;
        }
    }
}
