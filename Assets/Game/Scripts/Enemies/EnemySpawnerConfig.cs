using UnityEngine;

namespace InfinityForge.Enemies
{
    /// <summary>Spawner values. Create via Assets > Create > Infinity Forge > Enemy Spawner Config.</summary>
    [CreateAssetMenu(fileName = "EnemySpawnerConfig", menuName = "Infinity Forge/Enemy Spawner Config")]
    public class EnemySpawnerConfig : ScriptableObject
    {
        [Tooltip("How many enemies the spawner tries to keep alive at once.")]
        [Min(0)] public int maxAlive = 3;

        [Tooltip("Seconds after an enemy dies before its replacement appears.")]
        [Min(0f)] public float respawnDelaySeconds = 2f;

        [Tooltip("Enemies will not spawn closer than this to the player.")]
        [Min(0f)] public float minDistanceFromPlayer = 10f;

        [Tooltip("Half the width (X) of the spawn area, centered on the spawner object.")]
        [Min(0.5f)] public float areaHalfWidth = 20f;

        [Tooltip("Half the depth (Z) of the spawn area, centered on the spawner object.")]
        [Min(0.5f)] public float areaHalfDepth = 20f;

        [Header("Placement (V6-V8 revision)")]
        [Tooltip("ON: the spawn area is the whole playable arena (read from the scene's arena definition) instead of the fixed area above. The fixed area is the fallback for scenes without an arena definition.")]
        public bool useArenaBounds = true;

        [Tooltip("Enemies spawn at most this far from the player (metres), so a big arena does not make them walk for a minute. 0 = anywhere in the arena. Together with the minimum distance this is a ring around the player.")]
        [Min(0f)] public float maxDistanceFromPlayer = 42f;

        [Tooltip("Prefer positions outside the gameplay camera's view. When none is found within the attempts, a visible position is used and the emergence effect plays.")]
        public bool preferOffCamera = true;

        [Tooltip("How far outside the screen edge a spawn must be to count as off camera (fraction of the screen, 0.1 = 10 %).")]
        [Range(0f, 0.4f)] public float offCameraMargin = 0.12f;

        [Tooltip("Positions tried per spawn (bounded). 6 to 64.")]
        [Range(6, 64)] public int positionAttempts = 24;

        [Tooltip("Most enemies created in one frame (a refill after a big kill stays smooth). 1 to 32.")]
        [Range(1, 32)] public int maxSpawnsPerFrame = 8;

        [Header("Spawn presentation and activation")]
        [Tooltip("Enemies that spawn inside the camera view rise out of the ground for this long (seconds) and can neither move nor attack until it ends. Off-camera spawns are active at once. 0 = no delay and no effect.")]
        [Range(0f, 2f)] public float visibleSpawnDelaySeconds = 0.8f;
    }
}
