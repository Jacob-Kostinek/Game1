#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    public enum AimPlaneMode { Feet = 0, Chest = 1, Head = 2, Collider = 3 }

    /// <summary>
    /// Aim solving for the Camera Lab (V1.4). Manual aiming = cursor ray; this class turns it into a world aim point under different
    /// strategies (plane height or collider pick) and an OPTIONAL accessibility-style aim assist (off by default). It is intentionally
    /// separate from any future progression-based automatic targeting or combat automation.
    /// </summary>
    public static class CameraLabAim
    {
        public const float FeetY = 0.05f, ChestY = 1.0f, HeadY = 1.7f;

        public static float PlaneY(AimPlaneMode m)
        {
            switch (m) { case AimPlaneMode.Feet: return FeetY; case AimPlaneMode.Head: return HeadY; default: return ChestY; }
        }

        /// <summary>Nearest enemy whose cylinder the cursor ray actually passes through (what the player visually points at). -1 if none.</summary>
        public static int PickEnemy(Ray ray, LabSimulation sim, out Vector3 hitPoint)
        {
            int best = -1;
            float bestT = 200f;
            Vector3 d = ray.direction.normalized;
            for (int i = 0; i < sim.EnemySlots; i++)
            {
                Vector3 pos; LabKind kind;
                if (!sim.TryGetEnemy(i, out pos, out kind)) continue;
                float t;
                if (LabCollision.RayVsCylinder(ray.origin, d, pos, LabSimulation.EnemyRadius(kind), LabSimulation.EnemyHeight(kind), bestT, out t) && t < bestT)
                { bestT = t; best = i; }
            }
            hitPoint = best >= 0 ? ray.origin + d * bestT : Vector3.zero;
            return best;
        }

        /// <summary>World aim point for the chosen strategy. assistedEnemy is the enemy snapped to by aim assist (or -1).</summary>
        public static Vector3 Solve(Ray ray, Camera cam, Vector2 mousePx, LabSimulation sim, AimPlaneMode mode,
            bool assist, float assistRadiusPx, out int assistedEnemy)
        {
            assistedEnemy = -1;
            Vector3 point;
            if (mode == AimPlaneMode.Collider)
            {
                Vector3 hit;
                if (PickEnemy(ray, sim, out hit) >= 0) point = hit;
                else LabCollision.RayVsPlaneY(ray, ChestY, out point);
            }
            else LabCollision.RayVsPlaneY(ray, PlaneY(mode), out point);

            if (assist)
            {
                float best = assistRadiusPx * assistRadiusPx;
                for (int i = 0; i < sim.EnemySlots; i++)
                {
                    Vector3 pos; LabKind kind;
                    if (!sim.TryGetEnemy(i, out pos, out kind)) continue;
                    Vector3 c = pos + Vector3.up * (LabSimulation.EnemyHeight(kind) * 0.5f);
                    Vector3 sp = cam.WorldToScreenPoint(c);
                    if (sp.z <= 0f) continue;
                    float d2 = ((Vector2)sp - mousePx).sqrMagnitude;
                    if (d2 < best) { best = d2; assistedEnemy = i; point = c; }
                }
            }
            return point;
        }
    }
}
#endif
