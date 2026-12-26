using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>Player death and respawn values. Create via Assets > Create > Infinity Forge > Respawn Config.</summary>
    [CreateAssetMenu(fileName = "RespawnConfig", menuName = "Infinity Forge/Respawn Config")]
    public class RespawnConfig : ScriptableObject
    {
        [Tooltip("Seconds between dying and respawning.")]
        [Min(0f)] public float respawnDelaySeconds = 5f;
    }
}
