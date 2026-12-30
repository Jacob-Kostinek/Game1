using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// A tall environment object (tree, arch, monolith) that the Tactical camera is allowed to "get out of the way" of (V6-V8).
    /// While the object sits between the camera and the player, <see cref="OcclusionFader"/> shrinks it smoothly (a canopy shrinks toward its
    /// own base, a stone structure is lowered), then restores it. PRESENTATION ONLY: the colliders live on the prefab root and are never
    /// touched, so projectiles and movement behave identically whether the object is faded or not.
    /// Shrinking instead of transparency is deliberate: the stylized shader is opaque, so this needs no shader or material change.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Fadeable : MonoBehaviour
    {
        private static readonly List<Fadeable> registry = new List<Fadeable>(256);

        /// <summary>Every enabled Fadeable (read by the fader; do not modify).</summary>
        public static List<Fadeable> All { get { return registry; } }

        [Tooltip("The transform that is scaled: a canopy part, or the model root of a structure.")]
        public Transform target;
        [Tooltip("True: scale in all directions (canopy). False: scale only the height (stone structures).")]
        public bool uniform = true;
        [Tooltip("Radius around the centre that counts as blocking the view (metres).")]
        public float radius = 2f;
        [Tooltip("Height of the blocking centre above the object's origin (metres).")]
        public float centerHeight = 3f;
        [Range(0.1f, 1f)] public float minScale = 0.3f;

        [System.NonSerialized] public float current = 1f;
        [System.NonSerialized] public float goal = 1f;
        [System.NonSerialized] public bool animating;
        [System.NonSerialized] private Vector3 baseScale = Vector3.one;
        [System.NonSerialized] private bool baseCaptured;

        public Vector3 CenterWorld { get { return transform.position + Vector3.up * centerHeight * transform.lossyScale.y; } }

        private void OnEnable()
        {
            if (target != null && !baseCaptured) { baseScale = target.localScale; baseCaptured = true; }
            registry.Add(this);
        }

        private void OnDisable()
        {
            registry.Remove(this);
            Apply(1f);
        }

        /// <summary>Sets the scale factor (1 = normal, minScale = fully faded).</summary>
        public void Apply(float factor)
        {
            current = factor;
            if (target == null) return;
            if (!baseCaptured) { baseScale = target.localScale; baseCaptured = true; }
            target.localScale = uniform ? baseScale * factor : new Vector3(baseScale.x, baseScale.y * factor, baseScale.z);
        }
    }
}
