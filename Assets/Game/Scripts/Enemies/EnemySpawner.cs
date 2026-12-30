using System.Collections.Generic;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.EnvironmentKit;
using InfinityForge.Player;
using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>
    /// Keeps a configured number of enemies alive. Each time one dies, a replacement is scheduled after a short delay.
    /// V6-V8 revision: positions are chosen inside the playable arena (read from the scene's arena definition, not hard-coded), in a ring around the player
    /// so a larger arena does not mean longer walks, avoiding scenery and the player, and preferring places outside the gameplay camera's view. When an
    /// enemy has to spawn in view it rises out of the ground (spawn presentation) and is held still for a short, configurable time.
    /// Population, respawn delays, rewards and balance are unchanged. The spawner object's height sets the spawn height.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private EnemySpawnerConfig config;
        [SerializeField] private EnemyController enemyPrefab;

        /// <summary>Read-only access for the dev benchmark tool (V2.7).</summary>
        public EnemyController EnemyPrefab => enemyPrefab;
        public EnemySpawnerConfig Config => config;

        /// <summary>Counters for tests and the benchmark overlay.</summary>
        public int SpawnedOffCamera { get; private set; }
        public int SpawnedInView { get; private set; }
        public int RelaxedSpawns { get; private set; }

        /// <summary>Phase 8: when true the ArenaDirector owns population and respawns; this component then only provides placement (<see cref="TryPickSpawnPosition"/>).</summary>
        public bool ManagedByDirector { get; set; }

        public bool TryPickSpawnPosition(bool relaxed, out Vector3 position, out bool visible)
        {
            if (player == null) { PlayerController found = FindAnyObjectByType<PlayerController>(); if (found != null) player = found.transform; }
            return TryPickPosition(relaxed, out position, out visible);
        }

        private readonly List<float> pendingSpawnTimes = new List<float>();
        private Transform player;
        private Camera gameplayCamera;
        private bool wasPaused;
        private float pausedSince;
        private int failedFrames;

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
            if (ManagedByDirector) return;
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

            int created = 0;
            bool anyFailed = false;
            for (int i = pendingSpawnTimes.Count - 1; i >= 0 && created < config.maxSpawnsPerFrame; i--)
            {
                if (Time.time < pendingSpawnTimes[i]) continue;
                if (TrySpawn()) { pendingSpawnTimes.RemoveAt(i); created++; }
                else anyFailed = true;
            }
            failedFrames = anyFailed && created == 0 ? failedFrames + 1 : 0;
        }

        private bool TrySpawn()
        {
            bool relaxed = failedFrames >= SpawnPlanner.RelaxAfterFailedFrames;
            if (!TryPickPosition(relaxed, out Vector3 position, out bool visible)) return false;

            EnemyController enemy = Instantiate(enemyPrefab, position, Quaternion.identity);
            enemy.GetComponent<Damageable>().Health.Died += OnEnemyDied;
            if (relaxed) RelaxedSpawns++;

            if (visible && config.visibleSpawnDelaySeconds > 0f)
            {
                // inside the camera view: rise out of the ground, held still (and harmless) for a short time
                enemy.BeginSpawnDelay(config.visibleSpawnDelaySeconds);
                EnvironmentRuntime services = EnvironmentRuntime.Instance;
                if (services != null && services.Spawns != null) services.Spawns.Begin(enemy.transform, config.visibleSpawnDelaySeconds, SpawnTier.Normal);
                SpawnedInView++;
            }
            else SpawnedOffCamera++;
            return true;
        }

        private void OnEnemyDied()
        {
            pendingSpawnTimes.Add(Time.time + config.respawnDelaySeconds);
        }

        // ------------------------------------------------------------------------------------------------ placement

        private bool TryPickPosition(bool relaxed, out Vector3 position, out bool visible)
        {
            Vector3 centre = transform.position;
            position = centre;
            visible = false;

            bool useArena = config.useArenaBounds && ArenaRuntime.HasArena;
            ArenaBounds arena = ArenaRuntime.Current;
            float margin = useArena && ArenaRuntime.Definition != null ? ArenaRuntime.Definition.spawnEdgeMargin : 2f;

            Camera cam = GameplayCamera();
            float minR = config.minDistanceFromPlayer, maxR = config.maxDistanceFromPlayer;
            bool ring = player != null && maxR > minR + 0.5f;

            bool found = false;
            int bestScore = int.MaxValue;
            int attempts = Mathf.Max(6, config.positionAttempts);
            int total = attempts + attempts / 2;           // the last third ignores the ring, so an unusual player position never blocks respawning
            for (int i = 0; i < total; i++)
            {
                Vector3 candidate;
                if (ring && i < attempts)
                {
                    Vector2 p = SpawnPlanner.RingPoint(new Vector2(player.position.x, player.position.z), minR, maxR, Random.value, Random.value);
                    candidate = new Vector3(p.x, centre.y, p.y);
                }
                else if (useArena)
                {
                    candidate = arena.Sample(Random.value, Random.value, margin, centre.y);
                }
                else
                {
                    candidate = new Vector3(centre.x + Random.Range(-config.areaHalfWidth, config.areaHalfWidth), centre.y,
                                            centre.z + Random.Range(-config.areaHalfDepth, config.areaHalfDepth));
                }

                if (useArena) { if (!arena.Contains(candidate, margin)) continue; }
                else if (Mathf.Abs(candidate.x - centre.x) > config.areaHalfWidth || Mathf.Abs(candidate.z - centre.z) > config.areaHalfDepth) continue;

                if (player != null && FlatDistance(candidate, player.position) < minR) continue;
                if (!relaxed && !IsSpawnClear(candidate)) continue;

                bool inView = cam != null && IsVisible(cam, candidate, config.offCameraMargin);
                bool lineClear = relaxed || player == null || LineClear(candidate, player.position);
                int score = config.preferOffCamera ? SpawnPlanner.Score(inView, lineClear) : SpawnPlanner.Score(false, lineClear);
                if (score < bestScore)
                {
                    bestScore = score; position = candidate; visible = inView; found = true;
                    if (score == 0) break;
                }
            }
            return found;
        }

        private Camera GameplayCamera()
        {
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            return gameplayCamera;
        }

        /// <summary>Uses the actual camera (whatever its zoom and angle): visible when the feet or the head fall inside the screen plus a margin.</summary>
        private static bool IsVisible(Camera cam, Vector3 ground, float margin)
        {
            return SpawnPlanner.InView(cam.WorldToViewportPoint(ground), margin)
                || SpawnPlanner.InView(cam.WorldToViewportPoint(ground + Vector3.up * 2f), margin);
        }

        /// <summary>No tall scenery between the spawn point and the player (enemies walk in a straight line). Other creatures do not count as blockers.</summary>
        private static bool LineClear(Vector3 from, Vector3 to)
        {
            Vector3 a = new Vector3(from.x, from.y + 0.9f, from.z), b = new Vector3(to.x, from.y + 0.9f, to.z);
            if (!Physics.Linecast(a, b, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<Damageable>() != null;
        }

        /// <summary>
        /// A spawn point inside scenery (a tree trunk, a boulder, a ruin wall) is rejected so enemies never start stuck in it.
        /// Placement only: enemy movement and AI are unchanged. Ground (the Floor) is lower than the probe, so it never counts.
        /// </summary>
        private static bool IsSpawnClear(Vector3 p)
        {
            return !Physics.CheckSphere(new Vector3(p.x, p.y + 0.9f, p.z), SpawnClearRadius, ~0, QueryTriggerInteraction.Ignore);
        }

        private const float SpawnClearRadius = 0.7f;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
