using UnityEngine;

namespace InfinityForge.Player
{
    /// <summary>
    /// Data-driven player movement values. Create via Assets > Create > Infinity Forge > Player Movement Config.
    /// Keep tunable values here instead of hard-coding them in scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Infinity Forge/Player Movement Config")]
    public class PlayerMovementConfig : ScriptableObject
    {
        [Tooltip("Movement speed in world units per second.")]
        [Min(0f)] public float moveSpeed = 6f;

        [Tooltip("Downward acceleration applied to keep the player on the ground.")]
        public float gravity = -20f;
    }
}
