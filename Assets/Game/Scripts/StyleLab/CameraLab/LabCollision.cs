#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    /// <summary>Tiny geometry helpers for the Camera Lab (vertical-cylinder "colliders", plane and line distances). No physics engine involved.</summary>
    public static class LabCollision
    {
        /// <summary>First hit of a ray with a vertical cylinder (base centre, radius, height). t is the distance along the (normalised) ray.</summary>
        public static bool RayVsCylinder(Vector3 o, Vector3 d, Vector3 basePos, float r, float h, float maxT, out float t)
        {
            t = 0f;
            float dx = d.x, dz = d.z;
            float a = dx * dx + dz * dz;
            float ox = o.x - basePos.x, oz = o.z - basePos.z;
            float bestT = float.MaxValue;
            float t0, t1;
            if (a < 1e-8f)
            {
                // vertical ray: inside the circle?
                if (ox * ox + oz * oz > r * r) return false;
                t0 = 0f; t1 = maxT;
            }
            else
            {
                float b = 2f * (ox * dx + oz * dz);
                float c = ox * ox + oz * oz - r * r;
                float disc = b * b - 4f * a * c;
                if (disc < 0f) return false;
                float sq = Mathf.Sqrt(disc);
                t0 = (-b - sq) / (2f * a);
                t1 = (-b + sq) / (2f * a);
                if (t1 < 0f) return false;
                // side wall
                float ts = Mathf.Max(t0, 0f);
                float y = o.y + d.y * ts;
                if (ts <= maxT && y >= basePos.y && y <= basePos.y + h) bestT = ts;
            }
            // caps
            if (Mathf.Abs(d.y) > 1e-6f)
            {
                float top = (basePos.y + h - o.y) / d.y;
                float bot = (basePos.y - o.y) / d.y;
                float lo = Mathf.Max(t0, 0f);
                if (top >= lo && top <= t1 && top <= maxT && top < bestT) bestT = top;
                if (bot >= lo && bot <= t1 && bot <= maxT && bot < bestT) bestT = bot;
            }
            if (bestT == float.MaxValue || bestT > maxT) return false;
            t = bestT;
            return true;
        }

        public static bool RayVsPlaneY(Ray ray, float y, out Vector3 point)
        {
            Plane p = new Plane(Vector3.up, new Vector3(0f, y, 0f));
            float dist;
            if (p.Raycast(ray, out dist)) { point = ray.GetPoint(dist); return true; }
            point = ray.GetPoint(30f);
            return false;
        }

        public static float PointToRayDistance(Vector3 p, Vector3 origin, Vector3 dirNormalized)
        {
            Vector3 v = p - origin;
            float t = Mathf.Max(0f, Vector3.Dot(v, dirNormalized));
            return (v - dirNormalized * t).magnitude;
        }
    }
}
#endif
