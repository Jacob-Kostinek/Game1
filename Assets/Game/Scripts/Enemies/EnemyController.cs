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

        /// <summary>The enemy's config (read-only; the benchmark tools use it to reach the loot table).</summary>
        public EnemyConfig Config { get { return config; } }
        [Tooltip("Who to chase. If empty, the player is found automatically.")]
        [SerializeField] private Transform target;

        private Rigidbody body;
        private Damageable targetHealth;
        private Damageable selfHealth;
        private PlayerWallet wallet;
        private PlayerCharacterLevel playerLevel;
        private LootSpawner lootSpawner;
        private float attackCooldown;

        private float activeAt;
        private InfinityForge.Maps.MapMarker mapMarker;

        /// <summary>True while a spawn animation is still running: the enemy neither moves nor attacks (V6-V8 revision).</summary>
        public bool IsSpawning { get { return Time.time < activeAt; } }

        /// <summary>Holds the enemy still for this many seconds (the spawn animation). Called by the spawner right after creating it.</summary>
        public void BeginSpawnDelay(float seconds) { activeAt = seconds > 0f ? Time.time + seconds : 0f; }

        /// <summary>Phase 8: when true an ArenaEnemy component runs this enemy's movement, attacks and rewards; this class then only provides the body, health and marker.</summary>
        public bool ExternalControl { get; set; }
        public Damageable Damage { get { return selfHealth; } }
        public void RaiseAttacked() { Attacked?.Invoke(); }

        /// <summary>Phase 8: re-registers the minimap marker with another kind (elite, rare, boss ...). Display only.</summary>
        public void ReplaceMarker(InfinityForge.Maps.MapMarkerKind kind, Color32 color)
        {
            InfinityForge.Maps.MapMarkerRegistry.Unregister(mapMarker);
            mapMarker = InfinityForge.Maps.MapMarkerRegistry.Register(transform, kind, color, 0, GetComponent<Damageable>());
        }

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
            // Skill XP scales with enemy strength (reference enemy = 5 XP). Fixed per enemy type, never scaled to the player.
            selfHealth.RewardScale = System.Math.Max(0.1d, System.Math.Min(1e6d, config.xpReward / 5d));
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

        private void OnEnable()
        {
            // Minimap (V6-V8 revision): a display-only marker that disappears with the enemy. Nothing here affects gameplay.
            mapMarker = InfinityForge.Maps.MapMarkerRegistry.Register(transform, InfinityForge.Maps.MapMarkerKind.Enemy, InfinityForge.Maps.MapMarkerStyle.EnemyColor, 0, GetComponent<Damageable>());
        }

        private void OnDisable()
        {
            InfinityForge.Maps.MapMarkerRegistry.Unregister(mapMarker);
            mapMarker = null;
        }

        private void OnDestroy()
        {
            if (selfHealth != null && selfHealth.Health != null) selfHealth.Health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (ExternalControl) return;   // Phase 8: ArenaEnemy pays the rewards
            // Phase 7: Fortune/talents scale combat money only, Intelligence/talents scale character XP only (never skill XP), Luck/talents act in the loot spawner.
            if (wallet != null) wallet.Wallet.Add(InfinityForge.Progression.ProgressionRuntime.CombatMoney(config.moneyReward));
            if (playerLevel != null && playerLevel.Level != null)
            {
                long xp = InfinityForge.Progression.ProgressionRuntime.CharacterXpWhole(config.xpReward);
                if (xp > 0L) playerLevel.Level.AddXp(xp);
            }
            if (lootSpawner != null && config.lootTable != null) lootSpawner.TryDrop(config.lootTable, transform.position);
        }

        private void FixedUpdate()
        {
            if (ExternalControl || config == null || target == null || CombatPause.IsPaused) return;
            if (Time.time < activeAt) return;   // spawn animation still running: no movement, no attack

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
