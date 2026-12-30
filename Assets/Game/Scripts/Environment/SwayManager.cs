using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>Moves the swaying canopies that are close to the player. Refreshes the "near" list twice a second.</summary>
    public sealed class SwayManager : MonoBehaviour
    {
        public const float NearDistance = 18f;
        public const float FarDistance = 30f;

        [System.NonSerialized] public Transform player;
        [System.NonSerialized] public float intensity = 1f;       // 0..1 (the Environment effects setting; 0 when reduced motion is on)
        [System.NonSerialized] private readonly List<VegetationSway> near = new List<VegetationSway>(64);
        [System.NonSerialized] private float refresh;

        /// <summary>Pure helper (tested): 1 inside NearDistance, 0 beyond FarDistance, smooth in between.</summary>
        public static float DistanceWeight(float distance)
        {
            if (distance <= NearDistance) return 1f;
            if (distance >= FarDistance) return 0f;
            float t = (distance - NearDistance) / (FarDistance - NearDistance);
            return 1f - t * t * (3f - 2f * t);
        }

        private void LateUpdate()
        {
            if (player == null) return;
            refresh -= Time.unscaledDeltaTime;
            if (refresh <= 0f)
            {
                refresh = 0.5f;
                Rebuild();
            }
            if (near.Count == 0) return;

            float t = Time.time;
            float k = Mathf.Clamp01(intensity);
            for (int i = near.Count - 1; i >= 0; i--)
            {
                VegetationSway s = near[i];
                if (s == null || s.target == null) { near.RemoveAt(i); continue; }
                float amp = s.degrees * s.weight * k;
                float a = Mathf.Sin(t * s.speed + s.phase) * amp + Mathf.Sin(t * s.speed * 2.3f + s.phase * 1.7f) * amp * 0.35f;
                float b = Mathf.Sin(t * s.speed * 0.8f + s.phase * 0.6f) * amp * 0.7f;
                s.target.localRotation = s.baseRotation * Quaternion.Euler(a, 0f, b);
            }
        }

        private void Rebuild()
        {
            // trees that left the near zone return to rest, newcomers start swaying
            for (int i = 0; i < near.Count; i++) near[i].active = false;
            near.Clear();
            var all = VegetationSway.All;
            Vector3 p = player.position;
            for (int i = 0; i < all.Count; i++)
            {
                VegetationSway s = all[i];
                float w = DistanceWeight(Vector3.Distance(s.transform.position, p));
                s.weight = w;
                if (w > 0.01f) { near.Add(s); s.active = true; }
                else if (s.target != null) s.target.localRotation = s.baseRotation;
            }
        }
    }
}
