using InfinityForge.Combat;
using InfinityForge.Core;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// A travelling projectile. Moves itself each frame and sweeps a sphere along its path,
    /// so fast bullets cannot skip through thin objects. The bullet prefab should have NO collider.
    /// </summary>
    public class Bullet : MonoBehaviour
    {
        [SerializeField] private float radius = 0.12f;

        private Vector3 direction;
        private float speed;
        private double damage;
        private float remainingRange;
        private Transform owner;

        public void Launch(Vector3 moveDirection, float moveSpeed, double damageAmount, float range, Transform ownerTransform)
        {
            direction = moveDirection.normalized;
            speed = moveSpeed;
            damage = damageAmount;
            remainingRange = range;
            owner = ownerTransform;
        }

        private void Update()
        {
            if (CombatPause.IsPaused) return; // bullets freeze while arena combat is paused

            float step = Mathf.Min(speed * Time.deltaTime, remainingRange);

            if (Physics.SphereCast(transform.position, radius, direction, out RaycastHit hit, step,
                    ~0, QueryTriggerInteraction.Ignore)
                && !IsOwner(hit.transform))
            {
                Impact(hit);
                return;
            }

            transform.position += direction * step;
            remainingRange -= step;

            if (remainingRange <= 0f) Destroy(gameObject);
        }

        private bool IsOwner(Transform other) => owner != null && other.IsChildOf(owner);

        private void Impact(RaycastHit hit)
        {
            Damageable target = hit.collider.GetComponentInParent<Damageable>();
            if (target != null) target.TakeDamage(damage);

            Destroy(gameObject);
        }
    }
}
