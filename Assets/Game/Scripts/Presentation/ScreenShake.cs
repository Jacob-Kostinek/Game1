using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// Lightweight camera shake (V2.6). A single "trauma" value 0..1 decays over time; the camera offset is trauma squared times a small
    /// maximum, driven by smooth noise. Sources add trauma with a CAP, so a high-fire-rate weapon can never push the shake past its own
    /// small ceiling no matter how many shots per second. Position-only (no rotation) to keep aiming stable. Scaled by the Screen Shake
    /// preference and switched off by Reduced Motion. Presentation only: FollowCamera adds <see cref="Offset"/> as the very last step.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ScreenShake
    {
        /// <summary>Largest camera displacement in metres at full trauma and full preference.</summary>
        public const float MaxOffsetMetres = 0.35f;
        public const float DecayPerSecond = 2.2f;
        /// <summary>Continuous weapon fire never raises trauma above this.</summary>
        public const float WeaponCap = 0.30f;
        /// <summary>Hits, deaths and other significant events can raise it to this.</summary>
        public const float EventCap = 0.55f;

        private static float trauma;
        private static float clock;
        private static Vector3 offset;

        public static float Trauma { get { return trauma; } }
        public static Vector3 Offset { get { return offset; } }

        /// <summary>Adds trauma but never beyond <paramref name="cap"/> (a source below the cap can still not exceed it).</summary>
        public static void Add(float amount, float cap)
        {
            if (amount <= 0f) return;
            VisualPreferences p = VisualPreferencesStore.Current;
            if (p.reducedMotion || p.screenShake <= 0.001f) return;
            if (trauma >= cap) return;
            trauma = Mathf.Min(cap, trauma + amount);
        }

        public static void AddWeapon(float amount) { Add(amount, WeaponCap); }
        public static void AddEvent(float amount) { Add(amount, EventCap); }

        /// <summary>Advances the shake; call once per frame from the camera.</summary>
        public static Vector3 Tick(float unscaledDeltaTime)
        {
            VisualPreferences p = VisualPreferencesStore.Current;
            if (trauma <= 0.0001f || p.reducedMotion || p.screenShake <= 0.001f)
            {
                trauma = 0f; offset = Vector3.zero;
                return offset;
            }
            float dt = Mathf.Min(unscaledDeltaTime, 0.1f);
            clock += dt * 28f;
            trauma = Mathf.Max(0f, trauma - DecayPerSecond * dt);
            float amount = trauma * trauma * MaxOffsetMetres * p.screenShake;
            float x = Mathf.PerlinNoise(clock, 0.31f) * 2f - 1f;
            float z = Mathf.PerlinNoise(0.73f, clock) * 2f - 1f;
            offset = new Vector3(x, 0f, z) * amount;
            return offset;
        }

        public static void Clear() { trauma = 0f; offset = Vector3.zero; }
    }
}
