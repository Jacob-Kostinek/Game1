using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// A travelling projectile. Moves itself each frame and sweeps a sphere along its whole path for that frame
    /// (see <see cref="ProjectileHitQuery"/>), so fast bullets and low frame rates cannot skip through thin objects, and
    /// enemies already touching the bullet are still hit. The bullet prefab should have NO collider.
    /// Ordinary projectile rule: it stops at the FIRST valid hit (enemy or blocking obstacle); damage is applied only to enemies.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Bullet : MonoBehaviour
    {
        [SerializeField] private float radius = 0.12f;

        /// <summary>Sweep radius of this projectile (read-only; used by diagnostic tools).</summary>
        public float Radius => radius;

        private static readonly List<ProjectileHit> hitBuffer = new List<ProjectileHit>(16);

        private Vector3 direction;
        private float speed;
        private double damage;
        private float remainingRange;
        private Transform owner;
        private bool hasSweepStart;
        private Vector3 sweepStart;

        /// <param name="spawnSweepFrom">Where the shot really started (the player's muzzle origin). The first sweep begins there, so
        /// anything between the player and the spawn point (an enemy right at the muzzle) is hit instead of skipped.</param>
        public void Launch(Vector3 moveDirection, float moveSpeed, double damageAmount, float range, Transform ownerTransform, Vector3 spawnSweepFrom)
        {
            direction = moveDirection.normalized;
            speed = moveSpeed;
            damage = damageAmount;
            remainingRange = range;
            owner = ownerTransform;
            sweepStart = spawnSweepFrom;
            hasSweepStart = true;
        }

        public void Launch(Vector3 moveDirection, float moveSpeed, double damageAmount, float range, Transform ownerTransform)
        {
            Launch(moveDirection, moveSpeed, damageAmount, range, ownerTransform, transform.position);
            hasSweepStart = false;
        }

        private void Update()
        {
            if (CombatPause.IsPaused) return; // bullets freeze while arena combat is paused

            float step = Mathf.Min(speed * Time.deltaTime, remainingRange);
            Vector3 from = transform.position;
            Vector3 to = from + direction * step;

            Vector3 castOrigin = from, castDirection = direction;
            float castLength = step;
            if (hasSweepStart)
            {
                hasSweepStart = false;
                Vector3 d = to - sweepStart;
                float len = d.magnitude;
                if (len > 1e-4f) { castOrigin = sweepStart; castDirection = d / len; castLength = len; }
            }

            // Ordinary projectile: element 0 = first valid hit. (Piercing etc. would walk the rest of the list; not implemented.)
            if (ProjectileHitQuery.Query(castOrigin, castDirection, castLength, radius, owner, hitBuffer) > 0)
            {
                Impact(hitBuffer[0]);
                return;
            }

            transform.position = to;
            remainingRange -= step;

            if (remainingRange <= 0f) Destroy(gameObject);
        }

        private void Impact(ProjectileHit hit)
        {
            if (hit.target != null) hit.target.TakeDamage(damage);
            transform.position = hit.point; // for future impact effects (V2.6)
            Destroy(gameObject);
        }
    }
}
