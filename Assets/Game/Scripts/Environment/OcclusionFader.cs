using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// Keeps the player visible under tall scenery (V6-V8). Ten times a second it checks every registered <see cref="Fadeable"/> within range
    /// against the line from the camera to the player; objects that cross that line are shrunk, others restored. The cost is one distance
    /// test per tall object a few times per second (no physics queries, no allocations). Presentation only: it reads positions and scales
    /// renderers' parents, nothing else. Reduced motion makes the change instant instead of smooth.
    /// </summary>
    public sealed class OcclusionFader : MonoBehaviour
    {
        public const float TickSeconds = 0.1f;
        public const float MaxDistance = 40f;
        public const float Margin = 0.6f;

        [System.NonSerialized] public Transform player;
        [System.NonSerialized] public Camera viewCamera;
        [System.NonSerialized] private float timer;
        [System.NonSerialized] private int lastFaded;

        /// <summary>How many objects were faded at the last check (diagnostics / tests).</summary>
        public int FadedCount { get { return lastFaded; } }

        /// <summary>The pure test: does an object centred at <paramref name="center"/> (with this radius) hide the player from the camera?</summary>
        public static bool Blocks(Vector3 cameraPos, Vector3 playerPoint, Vector3 center, float radius)
        {
            Vector3 ab = playerPoint - cameraPos;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.01f) return false;
            float t = Vector3.Dot(center - cameraPos, ab) / len2;
            if (t < 0.02f || t > 0.995f) return false;           // behind the camera or behind the player
            Vector3 closest = cameraPos + ab * t;
            return (center - closest).sqrMagnitude < (radius + Margin) * (radius + Margin);
        }

        private void LateUpdate()
        {
            if (player == null || viewCamera == null) return;
            float dt = Time.unscaledDeltaTime;
            timer += dt;
            if (timer >= TickSeconds) { timer = 0f; Evaluate(); }
            Animate(dt);
        }

        private void Evaluate()
        {
            Vector3 cam = viewCamera.transform.position;
            Vector3 p = player.position + Vector3.up * 1.0f;
            int faded = 0;
            var list = Fadeable.All;
            for (int i = 0; i < list.Count; i++)
            {
                Fadeable f = list[i];
                if (f == null) continue;
                Vector3 c = f.CenterWorld;
                bool block = (c - player.position).sqrMagnitude < MaxDistance * MaxDistance && Blocks(cam, p, c, f.radius);
                f.goal = block ? f.minScale : 1f;
                if (block) faded++;
                if (!Mathf.Approximately(f.current, f.goal)) f.animating = true;
            }
            lastFaded = faded;
        }

        private void Animate(float dt)
        {
            bool instant = VisualPreferencesStore.Current.reducedMotion;
            var list = Fadeable.All;
            for (int i = 0; i < list.Count; i++)
            {
                Fadeable f = list[i];
                if (f == null || !f.animating) continue;
                float next = instant ? f.goal : Mathf.MoveTowards(f.current, f.goal, dt * 3.5f);
                f.Apply(next);
                if (Mathf.Approximately(next, f.goal)) f.animating = false;
            }
        }
    }
}
