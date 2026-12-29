using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Player;
using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>
    /// Keeps a configured number of enemies alive. Each time one dies, a replacement is scheduled
    /// after a short delay at a random spot in the spawn area, away from the player.
    /// The spawner object's position sets the spawn height and area center.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        private const int PositionAttempts = 20;

        [SerializeField] private EnemySpawnerConfig config;
        [SerializeField] private EnemyController enemyPrefab;

        /// <summary>Read-only access for the dev benchmark tool (V2.7).</summary>
        public EnemyController EnemyPrefab => enemyPrefab;
        public EnemySpawnerConfig Config => config;

        private readonly List<float> pendingSpawnTimes = new List<float>();
        private Transform player;
        private bool wasPaused;
        private float pausedSince;

        private void Start()
        {
            if (config == null || enemyPrefab == null)
            {
                Debug.LogError("EnemySpawner: assign a config and an enemy prefab.", this);
                enabled = false;
                return;
            }

            PlayerController found = FindAnyObjectByType<PlayerController>();
            if (found != null) player = found.transform;

            for (int i = 0; i < config.maxAlive; i++) pendingSpawnTimes.Add(Time.time);
        }

        private void Update()
        {
            // While arena combat is paused nothing spawns. Waiting spawns are pushed back by the paused time.
            if (CombatPause.IsPaused)
            {
                if (!wasPaused)
                {
                    wasPaused = true;
                    pausedSince = Time.time;
                }
                return;
            }
            if (wasPaused)
            {
                wasPaused = false;
                float pausedFor = Time.time - pausedSince;
                for (int i = 0; i < pendingSpawnTimes.Count; i++) pendingSpawnTimes[i] += pausedFor;
            }

            for (int i = pendingSpawnTimes.Count - 1; i >= 0; i--)
            {
                if (Time.time >= pendingSpawnTimes[i] && TrySpawn()) pendingSpawnTimes.RemoveAt(i);
            }
        }

        private bool TrySpawn()
        {
            if (!TryPickPosition(out Vector3 position)) return false;

            EnemyController enemy = Instantiate(enemyPrefab, position, Quaternion.identity);
            enemy.GetComponent<Damageable>().Health.Died += OnEnemyDied;
            return true;
        }

        private void OnEnemyDied()
        {
            pendingSpawnTimes.Add(Time.time + config.respawnDelaySeconds);
        }

        private bool TryPickPosition(out Vector3 position)
        {
            Vector3 center = transform.position;
            position = center;

            for (int i = 0; i < PositionAttempts; i++)
            {
                Vector3 candidate = new Vector3(
                    center.x + Random.Range(-config.areaHalfWidth, config.areaHalfWidth),
                    center.y,
                    center.z + Random.Range(-config.areaHalfDepth, config.areaHalfDepth));

                if (player == null || FlatDistance(candidate, player.position) >= config.minDistanceFromPlayer)
                {
                    position = candidate;
                    return true;
                }
            }
            return false; // try again next frame
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
