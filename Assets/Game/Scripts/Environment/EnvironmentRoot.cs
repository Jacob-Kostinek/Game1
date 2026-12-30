using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// Marks the root object of an environment in a scene and points to its <see cref="EnvironmentDefinition"/> (the look of the dimension) and its
    /// <see cref="ArenaDefinition"/> (the size of the playable rectangle). On load it publishes the arena to <see cref="ArenaRuntime"/>. No other logic.
    /// </summary>
    public sealed class EnvironmentRoot : MonoBehaviour
    {
        public EnvironmentDefinition definition;
        [Tooltip("Size and spawn point of the playable arena. Empty = the original 50 x 50 m arena.")]
        public ArenaDefinition arena;

        private void Awake() { ArenaRuntime.Set(arena); }
        private void OnDestroy() { ArenaRuntime.Clear(arena); }
    }
}
