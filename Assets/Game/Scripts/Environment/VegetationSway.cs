using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// A canopy that sways a little in the wind (V6-V8). The component only holds the settings and registers itself; the
    /// <see cref="SwayManager"/> moves the few that are near the player (cheap: a handful of sine waves per frame, nothing for far trees).
    /// Rotation happens around the canopy's own pivot (its base), so the trunk stays still. Presentation only.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VegetationSway : MonoBehaviour
    {
        private static readonly List<VegetationSway> registry = new List<VegetationSway>(128);
        public static List<VegetationSway> All { get { return registry; } }

        public Transform target;
        [Range(0f, 6f)] public float degrees = 1.6f;
        [Range(0.1f, 2f)] public float speed = 0.55f;

        [System.NonSerialized] public float phase;
        [System.NonSerialized] public Quaternion baseRotation = Quaternion.identity;
        [System.NonSerialized] public float weight;      // 0 = at rest (too far away), 1 = full sway
        [System.NonSerialized] public bool active;

        private void OnEnable()
        {
            if (target == null) { enabled = false; return; }
            baseRotation = target.localRotation;
            Vector3 p = transform.position;
            phase = Mathf.Repeat(p.x * 0.37f + p.z * 0.61f, 6.2831f);
            registry.Add(this);
        }

        private void OnDisable()
        {
            registry.Remove(this);
            if (target != null) target.localRotation = baseRotation;
        }
    }
}
