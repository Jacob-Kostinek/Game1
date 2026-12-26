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
    }
}
