using UnityEngine;

namespace InfinityForge.StyleLab
{
    public enum ColorAccessibilityMode
    {
        Default = 0,
        // Reserved for later (e.g. colour-blind friendly rarity cues). Not implemented in V1.
        HighContrast = 1
    }

    /// <summary>
    /// Central, architecture-ready multipliers for visual effects (Task V1.1). NO settings UI yet:
    /// later tasks (particles V5, damage numbers V5, camera shake, ...) must read these values instead of
    /// hard-coding strengths, so accessibility options can be added without touching those systems.
    /// Plain C# class; the <see cref="ProfileApplier"/> owns one instance.
    /// </summary>
    public class VisualIntensity
    {
        private float particleDensity = 1f;
        private float bloomIntensity = 1f;
        private float screenShake = 1f;
        private float damageNumberVisibility = 1f;
        private float outlineStrength = 1f;
        private float uiScale = 1f;

        /// <summary>0..1 multiplier for particle counts / emission rates.</summary>
        public float ParticleDensity { get { return particleDensity; } set { particleDensity = Mathf.Clamp01(value); } }
        /// <summary>0..1 multiplier applied to the profile's bloom.</summary>
        public float BloomIntensity { get { return bloomIntensity; } set { bloomIntensity = Mathf.Clamp01(value); } }
        /// <summary>0..1 multiplier for camera shake.</summary>
        public float ScreenShake { get { return screenShake; } set { screenShake = Mathf.Clamp01(value); } }
        /// <summary>0..1 multiplier for floating damage number opacity/size (numbers arrive in V5).</summary>
        public float DamageNumberVisibility { get { return damageNumberVisibility; } set { damageNumberVisibility = Mathf.Clamp01(value); } }
        /// <summary>0..1 multiplier for outline strength.</summary>
        public float OutlineStrength { get { return outlineStrength; } set { outlineStrength = Mathf.Clamp01(value); } }
        /// <summary>UI scale multiplier (0.75 .. 1.5).</summary>
        public float UiScale { get { return uiScale; } set { uiScale = Mathf.Clamp(value, 0.75f, 1.5f); } }
        /// <summary>When true, effects must avoid rapid flashing (muzzle/hit/screen flashes).</summary>
        public bool ReducedFlashing { get; set; }
        public ColorAccessibilityMode ColorMode { get; set; }
    }
}
