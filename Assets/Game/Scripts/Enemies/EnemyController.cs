using InfinityForge.Combat;
using InfinityForge.Player;
using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>
    /// Basic melee enemy: walks straight at the target, faces it, and hits it while in range.
    /// No pathfinding yet. Stats come from an EnemyConfig asset.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Damageable))]
    public class EnemyController : MonoBehaviour
    {
        [SerializeField] private EnemyConfig config;
        [Tooltip("Who to chase. If empty, the player is found automatically.")]
        [SerializeField] private Transform target;

        private Rigidbody body;
        private Damageable targetHealth;
        private float attackCooldown;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            if (config == null)
            {
                Debug.LogError("EnemyController: no EnemyConfig assigned.", this);
                return;
            }

            GetComponent<Damageable>().Initialize(config.maxHealth);
        }

        private void Start()
        {
            if (target == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null) target = player.transform;
            }

            if (target != null) targetHealth = target.GetComponentInParent<Damageable>();
        }

        private void FixedUpdate()
        {
            if (config == null || target == null) return;

            float dt = Time.fixedDeltaTime;
            attackCooldown = Mathf.Max(0f, attackCooldown - dt);

            Vector3 toTarget = target.position - body.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;
            if (distance < 0.001f) return;

            Vector3 direction = toTarget / distance;
            body.MoveRotation(Quaternion.LookRotation(direction, Vector3.up));

            // Keep walking until just inside attack range.
            if (distance > config.attackRange * 0.9f)
            {
                body.MovePosition(body.position + direction * (config.moveSpeed * dt));
            }

            if (distance <= config.attackRange && attackCooldown <= 0f
                && targetHealth != null && !targetHealth.Health.IsDead)
            {
                targetHealth.TakeDamage(config.attackDamage);
                attackCooldown = 1f / config.attacksPerSecond;
            }
        }
    }
}
