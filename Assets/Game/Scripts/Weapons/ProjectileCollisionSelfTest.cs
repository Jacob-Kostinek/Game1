#if UNITY_EDITOR || DEBUG
using System.Collections.Generic;
using System.Text;
using InfinityForge.Combat;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// DEVELOPER TOOL (V2.5): checks the projectile hit query (ordering, owner/trigger/dead filtering, initial overlap, thin
    /// objects at very high speed) and the bullet direction maths, using temporary colliders far above the arena.
    /// Runs when play starts and on Ctrl+F8 (needs Play Mode: it uses the physics scene).
    /// </summary>
    public static class ProjectileCollisionSelfTest
    {
        public static bool Run(out string report)
        {
            if (!Application.isPlaying)
            {
                report = "Projectile collision self-test: skipped (needs Play Mode).";
                return true;
            }

            var text = new StringBuilder();
            int passed = 0, failed = 0;
            void Check(string name, bool ok) { if (ok) passed++; else { failed++; text.AppendLine("  FAIL " + name); } }

            var made = new List<GameObject>();
            GameObject Make(string name, PrimitiveType type, Vector3 pos, Vector3 scale)
            {
                GameObject g = GameObject.CreatePrimitive(type);
                g.name = "SelfTest " + name;
                g.transform.position = pos;
                g.transform.localScale = scale;
                made.Add(g);
                return g;
            }
            Damageable Enemy(GameObject g)
            {
                Damageable d = g.AddComponent<Damageable>();
                d.Initialize(10d);
                return d;
            }

            Vector3 o = new Vector3(0f, 500f, 0f);
            var hits = new List<ProjectileHit>();
            float r = 0.12f;
            try
            {
                // 1. ordering: enemy at 3 m, obstacle at 6 m -> enemy first, then obstacle
                GameObject enemy = Make("enemy", PrimitiveType.Capsule, o + new Vector3(0, 0, 3f), Vector3.one);
                Enemy(enemy);
                GameObject wall = Make("wall", PrimitiveType.Cube, o + new Vector3(0, 0, 6f), new Vector3(4f, 4f, 0.5f));
                Physics.SyncTransforms();
                int n = ProjectileHitQuery.Query(o, Vector3.forward, 20f, r, null, hits);
                Check("returns both hits", n == 2);
                Check("enemy is first", n > 0 && hits[0].target != null && hits[0].collider.gameObject == enemy);
                Check("obstacle second", n > 1 && hits[1].IsObstacle && hits[1].collider.gameObject == wall);
                Check("sorted by distance", n > 1 && hits[0].distance <= hits[1].distance);

                // 2. obstacle in front blocks the enemy behind it
                enemy.transform.position = o + new Vector3(0, 0, 9f);
                Physics.SyncTransforms();
                n = ProjectileHitQuery.Query(o, Vector3.forward, 20f, r, null, hits);
                Check("wall blocks: first hit is the obstacle", n > 0 && hits[0].IsObstacle);

                // 3. owner ignored
                Transform ownerRoot = wall.transform;
                n = ProjectileHitQuery.Query(o, Vector3.forward, 20f, r, ownerRoot, hits);
                Check("owner collider ignored", n > 0 && hits[0].collider.gameObject == enemy);

                // 4. triggers ignored
                wall.GetComponent<Collider>().isTrigger = true;
                Physics.SyncTransforms();
                n = ProjectileHitQuery.Query(o, Vector3.forward, 20f, r, null, hits);
                Check("trigger volume does not block", n == 1 && hits[0].collider.gameObject == enemy);
                wall.GetComponent<Collider>().isTrigger = false;

                // 5. dead enemy is not a valid hit
                Damageable dead = enemy.GetComponent<Damageable>();
                dead.TakeDamage(1000d);
                Physics.SyncTransforms();
                n = ProjectileHitQuery.Query(o + new Vector3(0, 0, 7f), Vector3.forward, 5f, r, null, hits);
                Check("dead enemy skipped", n == 0 || hits[0].collider.gameObject != enemy);

                // 6. start already inside an enemy (enemy adjacent to the muzzle)
                GameObject close = Make("close", PrimitiveType.Capsule, o + new Vector3(100f, 0, 0.7f), Vector3.one);
                Enemy(close);
                Physics.SyncTransforms();
                Vector3 muzzle = close.transform.position + new Vector3(0, 0, -0.3f); // inside the capsule
                n = ProjectileHitQuery.Query(muzzle, Vector3.forward, 1f, r, null, hits);
                Check("start inside collider is reported at distance 0", n > 0 && hits[0].distance <= 0.0001f && hits[0].target != null);
                // ...and the sweep from the player's origin hits its surface instead
                n = ProjectileHitQuery.Query(close.transform.position + new Vector3(0, 0, -2f), Vector3.forward, 2f, r, null, hits);
                Check("sweep from the origin reaches the surface", n > 0 && hits[0].distance > 1f && hits[0].distance < 1.6f);

                // 7. very fast bullet (50 m in one step) through a thin plate
                GameObject plate = Make("plate", PrimitiveType.Cube, o + new Vector3(-100f, 0, 25f), new Vector3(2f, 2f, 0.05f));
                Physics.SyncTransforms();
                n = ProjectileHitQuery.Query(o + new Vector3(-100f, 0, 0f), Vector3.forward, 50f, r, null, hits);
                Check("thin plate hit at 50 m/step", n > 0 && hits[0].collider.gameObject == plate && Mathf.Abs(hits[0].distance - (25f - 0.025f - r)) < 0.05f);

                // 8. nothing in the way
                n = ProjectileHitQuery.Query(o + new Vector3(0, 50f, 0), Vector3.forward, 30f, r, null, hits);
                Check("empty path returns no hits", n == 0);
            }
            finally
            {
                foreach (GameObject g in made) if (g != null) Object.DestroyImmediate(g);
                Physics.SyncTransforms();
            }

            // bullet direction maths
            Vector3 flat = Vector3.forward;
            Vector3 muzzlePos = new Vector3(0, 1.3f, 1f);
            Vector3 aim = new Vector3(0, 1f, 11f);
            Vector3 d1 = WeaponController.ComputeDirection(muzzlePos, aim, flat, BulletPathMode.FlatAtMuzzleHeight, 1.5f);
            Check("flat mode ignores aim point height", d1 == flat);
            Vector3 d2 = WeaponController.ComputeDirection(muzzlePos, aim, flat, BulletPathMode.AimedAtChestPoint, 1.5f);
            Check("aimed mode points at the chest point", Vector3.Distance(muzzlePos + d2 * (aim - muzzlePos).magnitude, aim) < 0.001f && d2.y < 0f);
            Vector3 d3 = WeaponController.ComputeDirection(muzzlePos, new Vector3(0, 1f, 1.5f), flat, BulletPathMode.AimedAtChestPoint, 1.5f);
            Check("aimed mode falls back to flat when too close", d3 == flat);
            Vector3 d4 = WeaponController.ComputeDirection(muzzlePos, new Vector3(0, 1f, -5f), flat, BulletPathMode.AimedAtChestPoint, 1.5f);
            Check("aimed mode falls back to flat when the aim point is behind the muzzle", d4 == flat);
            Vector3 d5 = WeaponController.ComputeDirection(new Vector3(0, 1f, 1f), new Vector3(0, 1f, 11f), flat, BulletPathMode.AimedAtChestPoint, 1.5f);
            Check("muzzle at chest height: aimed equals flat", Vector3.Distance(d5, flat) < 1e-5f);

            report = failed == 0
                ? $"Projectile collision self-test: all {passed} checks passed."
                : $"Projectile collision self-test: {failed} FAILED, {passed} passed.\n{text}";
            return failed == 0;
        }
    }
}
#endif
