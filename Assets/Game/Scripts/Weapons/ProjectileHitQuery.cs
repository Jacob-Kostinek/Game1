using System.Collections.Generic;
using InfinityForge.Combat;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>One intersection of a projectile path with something solid. <see cref="target"/> is null for plain obstacles.</summary>
    public struct ProjectileHit
    {
        public Collider collider;
        /// <summary>The living Damageable owning the collider (enemy, target), or null for a blocking obstacle.</summary>
        public Damageable target;
        public Vector3 point;
        public Vector3 normal;
        /// <summary>Distance along the path (0 = already overlapping at the start).</summary>
        public float distance;

        public bool IsObstacle { get { return target == null; } }
    }

    /// <summary>
    /// Task V2.5: the single hit query for projectiles. Returns EVERY valid intersection of a swept sphere with the physics
    /// scene, sorted nearest first. Ordinary bullets use element 0 only (first valid enemy or blocking obstacle). Future weapon
    /// behaviour (piercing, penetration, ricochet, explosive, area, chain, energy) can walk the rest of the list: none of that
    /// is implemented.
    ///
    /// Reliability: it is a swept (continuous) query, so speed and frame time do not matter, and it also reports colliders the
    /// start point is already inside (a plain SphereCast skips those, which let bullets pass through enemies standing right
    /// at the muzzle).
    ///
    /// Valid hits: solid (non-trigger) colliders that do not belong to the owner and are not dead. Anything that should NOT
    /// stop bullets must have no collider or a trigger collider (convention for environment assets, see Docs/V2_5_AIMING_COLLISION.md).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ProjectileHitQuery
    {
        private static readonly RaycastHit[] castBuffer = new RaycastHit[32];
        private static readonly Collider[] overlapBuffer = new Collider[16];

        public static int Query(Vector3 origin, Vector3 direction, float length, float radius, Transform owner, List<ProjectileHit> results)
        {
            results.Clear();
            if (direction.sqrMagnitude < 1e-8f) return 0;
            direction.Normalize();
            length = Mathf.Max(0f, length);

            // 1. colliders already overlapping the start point
            int overlaps = Physics.OverlapSphereNonAlloc(origin, radius, overlapBuffer, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps; i++)
            {
                Collider c = overlapBuffer[i];
                if (!IsValid(c, owner, out Damageable target)) continue;
                Vector3 p = origin;
                if (!(c is MeshCollider mesh && !mesh.convex)) p = c.ClosestPoint(origin); // ClosestPoint is unsupported on concave meshes
                Add(results, new ProjectileHit { collider = c, target = target, point = p, normal = -direction, distance = 0f });
            }

            // 2. swept sphere along the path
            int n = Physics.SphereCastNonAlloc(origin, radius, direction, castBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            if (n >= castBuffer.Length)
            {
                // buffer full: the nearest hit might be missing, so ask for everything (rare, allocates)
                RaycastHit[] all = Physics.SphereCastAll(origin, radius, direction, length, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < all.Length; i++) AddCast(results, all[i], owner, direction);
            }
            else
            {
                for (int i = 0; i < n; i++) AddCast(results, castBuffer[i], owner, direction);
            }
            return results.Count;
        }

        private static void AddCast(List<ProjectileHit> results, RaycastHit hit, Transform owner, Vector3 direction)
        {
            Collider c = hit.collider;
            if (c == null || !IsValid(c, owner, out Damageable target)) return;
            for (int i = 0; i < results.Count; i++) if (results[i].collider == c) return; // already found as an overlap
            Add(results, new ProjectileHit { collider = c, target = target, point = hit.point, normal = hit.normal, distance = hit.distance });
        }

        private static bool IsValid(Collider c, Transform owner, out Damageable target)
        {
            target = null;
            if (c == null || c.isTrigger) return false;
            if (owner != null && c.transform.IsChildOf(owner)) return false;
            target = c.GetComponentInParent<Damageable>();
            if (target != null && target.Health.IsDead) return false; // a dying enemy (destroyed at end of frame) does not eat bullets
            return true;
        }

        private static void Add(List<ProjectileHit> list, ProjectileHit h)
        {
            int i = list.Count;
            list.Add(h);
            while (i > 0 && list[i - 1].distance > h.distance) { list[i] = list[i - 1]; i--; }
            list[i] = h;
        }
    }
}
