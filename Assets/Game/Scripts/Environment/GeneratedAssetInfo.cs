using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>How an asset's source is maintained (V2.2). Generated = rebuilt by the pipeline from its script; ManuallyMaintained = the
    /// pipeline must never overwrite or rebuild it (the .blend or prefab was refined by hand).</summary>
    public enum AssetMaintenance
    {
        Generated = 0,
        ManuallyMaintained = 1
    }

    /// <summary>How an environment asset takes part in gameplay (V6-V8). Decided by the asset's generation script and verified by the tests.</summary>
    public enum EnvCollisionClass
    {
        /// <summary>No colliders: nothing is blocked (grass, flowers, bushes, ground pieces, platforms).</summary>
        Decorative = 0,
        /// <summary>Blocks movement; projectiles fly over it (collider top below the 1.0 m projectile band).</summary>
        Low = 1,
        /// <summary>Blocks movement and projectiles.</summary>
        Solid = 2
    }

    /// <summary>
    /// Metadata written onto a prefab created by the asset pipeline. Read-only information for tools (AssetPreview hover stats, the validator);
    /// it has no gameplay behaviour. Values come from the asset's JSON sidecar at prefab-build time.
    /// </summary>
    public class GeneratedAssetInfo : MonoBehaviour
    {
        public string assetId;
        public string assetName;
        public int triangles;
        public Vector3 size;
        public string[] materials;
        [Tooltip("Hash of the collider list in the sidecar when the prefab was built. The validator compares it to detect an out-of-date prefab.")]
        public int colliderSpecHash;
        [Tooltip("True when the asset blocks player movement (and, in a future navigation system, walkable space).")]
        public bool blocksMovement;
        [Tooltip("True when a projectile flying at the default chest height (1.0 m) is stopped by this asset.")]
        public bool blocksChestBand;
        [Tooltip("V6-V8: Decorative (no colliders), Low (blocks movement, projectiles pass over) or Solid (blocks both). Set from the sidecar when the prefab is built.")]
        public EnvCollisionClass collisionClass = EnvCollisionClass.Solid;
        [Tooltip("Generated: the pipeline may rebuild this prefab (explicit command). ManuallyMaintained: it never touches it.")]
        public AssetMaintenance maintenance = AssetMaintenance.Generated;
    }
}
