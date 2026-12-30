using System.Collections;
using InfinityForge.Combat;
using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>
    /// Handles the player dying: input is disabled, then after a delay the player returns to a safe
    /// spawn point at full health. The player keeps all progression (death costs nothing permanent).
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerDeathHandler : MonoBehaviour
    {
        [SerializeField] private RespawnConfig config;
        [Tooltip("Where the player reappears. If empty, the player's starting position is used.")]
        [SerializeField] private Transform respawnPoint;

        private Damageable damageable;
        private PlayerController player;
        private CharacterController controller;
        private Vector3 startPosition;

        /// <summary>Where the player reappears (read-only; the minimap shows it).</summary>
        public Vector3 RespawnPosition { get { return respawnPoint != null ? respawnPoint.position : (Application.isPlaying ? startPosition : transform.position); } }

        public bool IsRespawning { get; private set; }

        /// <summary>Phase 8: moves the respawn point (arena travel).</summary>
        public void SetRespawnPosition(Vector3 position) { if (respawnPoint != null) respawnPoint.position = new Vector3(position.x, respawnPoint.position.y, position.z); startPosition = position; }
        public float RemainingSeconds { get; private set; }

        private void Awake()
        {
            damageable = GetComponent<Damageable>();
            player = GetComponent<PlayerController>();
            controller = GetComponent<CharacterController>();
            startPosition = transform.position;

            if (config == null) Debug.LogError("PlayerDeathHandler: no RespawnConfig assigned.", this);
        }

        private void Start() => damageable.Health.Died += OnDied;

        private void OnDestroy()
        {
            if (damageable != null && damageable.Health != null) damageable.Health.Died -= OnDied;
        }

        private void OnDied()
        {
            if (config == null || IsRespawning) return;
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            IsRespawning = true;
            player.BlockInput();
            RemainingSeconds = config.respawnDelaySeconds;

            while (RemainingSeconds > 0f)
            {
                RemainingSeconds -= Time.deltaTime;
                yield return null;
            }
            RemainingSeconds = 0f;

            Vector3 target = respawnPoint != null ? respawnPoint.position : startPosition;
            controller.enabled = false; // a CharacterController must be disabled to be teleported
            transform.position = target;
            controller.enabled = true;

            damageable.Health.RestoreFull();
            player.UnblockInput();
            IsRespawning = false;
        }
    }
}
