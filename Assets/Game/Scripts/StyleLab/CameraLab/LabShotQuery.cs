#if UNITY_EDITOR || DEBUG
using UnityEngine;

namespace InfinityForge.StyleLab
{
    public enum LabHitKind { Enemy, Obstacle }

    /// <summary>
    /// One intersection along a shot line. The query returns ALL intersections in range sorted by distance, and the weapon decides what to do
    /// with them. Ordinary projectiles stop at the first entry. Future weapon behaviour (not implemented) plugs in here without changing the query:
    /// piercing / armour penetration = keep walking the list, ricochet = re-cast from point along the reflection of dir about normal,
    /// explosive / area / chain = use point and index as the origin of a radius or chain search, energy beams = ignore or filter by kind.
    /// </summary>
    public struct LabRayHit
    {
        public LabHitKind kind;
        public int index;        // enemy slot or obstacle index
        public float t;          // distance along the (normalised) ray
        public Vector3 point;
        public Vector3 normal;   // surface normal at the hit (for future ricochet / decals)
    }

    public enum LabShotOutcome
    {
        NoIntended,        // cursor was not over any enemy collider: not part of the hit-rate statistics
        HitIntended,       // the first thing the bullet touched was the enemy under the cursor
        HitFrontEnemy,     // another enemy stood in front of the intended one on the bullet line (valid "first enemy" hit)
        HitOtherEnemy,     // hit a different enemy that was NOT in line with the intended one (suspicious: aim error)
        BlockedByObstacle, // a wall/prop was in front of everything else on the bullet line (valid cover behaviour)
        Miss               // nothing was in the path
    }

    /// <summary>A static blocker for the lab: a vertical cylinder or an axis-aligned box standing on the ground at pos.</summary>
    public class LabObstacle
    {
        public string name;
        public bool box;
        public Vector3 pos;      // base centre (ground)
        public float radius;     // cylinder
        public Vector2 half;     // box half extents (x, z)
        public float height;
        public bool active = true;

        public static LabObstacle Cylinder(string name, Vector3 pos, float radius, float height)
        { return new LabObstacle { name = name, box = false, pos = pos, radius = radius, height = height }; }

        public static LabObstacle Box(string name, Vector3 pos, Vector2 half, float height)
        { return new LabObstacle { name = name, box = true, pos = pos, half = half, height = height }; }

        public bool Raycast(Vector3 o, Vector3 d, float maxT, out float t, out Vector3 normal)
        {
            t = 0f; normal = Vector3.up;
            if (!active) return false;
            if (!box)
            {
                if (!LabCollision.RayVsCylinder(o, d, pos, radius, height, maxT, out t)) return false;
                Vector3 p = o + d * t;
                normal = p.y >= pos.y + height - 0.002f ? Vector3.up : new Vector3(p.x - pos.x, 0f, p.z - pos.z).normalized;
                return true;
            }
            Vector3 min = new Vector3(pos.x - half.x, pos.y, pos.z - half.y);
            Vector3 max = new Vector3(pos.x + half.x, pos.y + height, pos.z + half.y);
            float tMin = 0f, tMax = maxT;
            Vector3 n = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
            {
                float oa = o[axis], da = d[axis], lo = min[axis], hi = max[axis];
                if (Mathf.Abs(da) < 1e-7f)
                {
                    if (oa < lo || oa > hi) return false;
                    continue;
                }
                float t1 = (lo - oa) / da, t2 = (hi - oa) / da;
                float nearT = Mathf.Min(t1, t2), farT = Mathf.Max(t1, t2);
                if (nearT > tMin)
                {
                    tMin = nearT;
                    n = Vector3.zero;
                    n[axis] = da > 0f ? -1f : 1f;
                }
                if (farT < tMax) tMax = farT;
                if (tMin > tMax) return false;
            }
            t = tMin;
            normal = n == Vector3.zero ? Vector3.up : n;
            return true;
        }
    }

    /// <summary>Fixed test arrangements for the guided collider-aim sequence. The player starts at the origin and the camera looks toward +z.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LabCoverLayout
    {
        // name, box?, x, z, half x or radius, half z, height
        public static readonly string[] Names = { "Low wall (1.0 m)", "Tall wall (3.0 m)", "Pillar", "Crate behind player", "Gap cover left (1.4 m)", "Gap cover right (1.4 m)" };
        public static LabObstacle[] Build()
        {
            return new[]
            {
                LabObstacle.Box(Names[0], new Vector3(0f, 0f, 6f), new Vector2(3f, 0.25f), 1.0f),
                LabObstacle.Box(Names[1], new Vector3(-9f, 0f, 9f), new Vector2(3f, 0.25f), 3.0f),
                LabObstacle.Cylinder(Names[2], new Vector3(9f, 0f, 8f), 0.8f, 4.0f),
                LabObstacle.Box(Names[3], new Vector3(-4f, 0f, -8f), new Vector2(0.9f, 0.9f), 1.8f),
                LabObstacle.Box(Names[4], new Vector3(-3.5f, 0f, 14f), new Vector2(2f, 0.25f), 1.4f),
                LabObstacle.Box(Names[5], new Vector3(3.5f, 0f, 14f), new Vector2(2f, 0.25f), 1.4f)
            };
        }

        /// <summary>Enemy slots are placed behind the cover (index order). 12 slots: 3 low wall, 3 tall wall, 2 pillar, 1 crate, 1 gap, 2 open control targets.</summary>
        public static readonly Vector3[] EnemySpots =
        {
            new Vector3(-1.5f, 0f, 8.2f), new Vector3(1.5f, 0f, 8.2f), new Vector3(0f, 0f, 8.2f),
            new Vector3(-9f, 0f, 11.5f), new Vector3(-11f, 0f, 11.5f), new Vector3(-7f, 0f, 11.5f),
            new Vector3(9f, 0f, 10.5f), new Vector3(9.6f, 0f, 10.8f),
            new Vector3(-4f, 0f, -11f),
            new Vector3(0f, 0f, 17f),
            new Vector3(13f, 0f, 2f), new Vector3(-13f, 0f, 2f)
        };
    }
}
#endif
