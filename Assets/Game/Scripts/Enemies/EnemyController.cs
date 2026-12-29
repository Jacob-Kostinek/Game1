using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Economy;
using InfinityForge.Loot;
using InfinityForge.Player;
using InfinityForge.Progression;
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
        private Damageable selfHealth;
        private PlayerWallet wallet;
        private PlayerCharacterLevel playerLevel;
        private LootSpawner lootSpawner;
        private float attackCooldown;

        /// <summary>Raised each time this enemy lands an attack (presentation hook, e.g. the Swarmer's lunge animation). No gameplay effect.</summary>
        public event System.Action Attacked;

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

            selfHealth = GetComponent<Damageable>();
            selfHealth.Initialize(config.maxHealth);
        }

        private void Start()
        {
            if (config == null) return;

            wallet = FindAnyObjectByType<PlayerWallet>();
            playerLevel = FindAnyObjectByType<PlayerCharacterLevel>();
            lootSpawner = FindAnyObjectByType<LootSpawner>();
            selfHealth.Health.Died += OnDied;

            if (target == null)
            {
                PlayerController player = FindAnyObjectByType<PlayerController>();
                if (player != null) target = player.transform;
            }

            if (target != null) targetHealth = target.GetComponentInParent<Damageable>();
        }

        private void OnDestroy()
        {
            if (selfHealth != null && selfHealth.Health != null) selfHealth.Health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (wallet != null) wallet.Wallet.Add(config.moneyReward);
            if (playerLevel != null && playerLevel.Level != null) playerLevel.Level.AddXp(config.xpReward);
            if (lootSpawner != null && config.lootTable != null) lootSpawner.TryDrop(config.lootTable, transform.position);
        }

        private void FixedUpdate()
        {
            if (config == null || target == null || CombatPause.IsPaused) return;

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
                Attacked?.Invoke();
            }
        }
    }
}
