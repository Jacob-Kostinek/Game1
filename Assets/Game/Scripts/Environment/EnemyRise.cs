using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// The "emerging from the ground" animation of a spawning enemy (V6-V8 revision): the enemy starts below the floor and rises to its spawn point
    /// with an ease-out curve, then this component removes itself. Added by <see cref="SpawnPresentation"/> only for enemies that spawn inside the camera
    /// view. The enemy's own controller holds it still for the same time (EnemyController.BeginSpawnDelay), so the two always agree. Presentation only.
    /// </summary>
    public sealed class EnemyRise : MonoBehaviour
    {
        [System.NonSerialized] private float elapsed;
        [System.NonSerialized] private float duration = 0.8f;
        [System.NonSerialized] private float depth = 1.7f;
        [System.NonSerialized] private float groundY;
        [System.NonSerialized] private bool started;

        public void Begin(float seconds, float riseDepth)
        {
            duration = Mathf.Max(0.05f, seconds);
            depth = Mathf.Max(0f, riseDepth);
            groundY = transform.position.y;
            elapsed = 0f;
            started = true;
            Apply(0f);
        }

        private void Update()
        {
            if (!started) return;
            elapsed += Time.deltaTime;
            float k = Mathf.Clamp01(elapsed / duration);
            Apply(k);
            if (k >= 1f) Destroy(this);
        }

        private void OnDisable()
        {
            // never leave an enemy underground (for example if it is deactivated mid-rise)
            if (started) { Apply(1f); started = false; }
        }

        private void Apply(float k)
        {
            Vector3 p = transform.position;
            p.y = groundY + RiseOffset(k, depth);
            transform.position = p;
        }

        /// <summary>Vertical offset (metres, 0 or negative) at progress k in 0..1: -depth at the start, 0 at the end, fast at first then easing out.</summary>
        public static float RiseOffset(float k, float depth)
        {
            k = Mathf.Clamp01(k);
            float inv = 1f - k;
            return -depth * inv * inv * inv;
        }
    }
}
