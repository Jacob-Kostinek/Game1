using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// The ambient particles of an environment (pollen, dust, sparks...). ONE pooled particle system with a hard particle cap that follows the
    /// player; no per-frame allocations. The emission rate is scaled by the Environment effects and Particle density settings and is zero
    /// with Reduced motion. Presentation only.
    /// </summary>
    public sealed class AmbientEffects : MonoBehaviour
    {
        [System.NonSerialized] private ParticleSystem system;
        [System.NonSerialized] private Transform follow;
        [System.NonSerialized] private AmbientStyle style;
        [System.NonSerialized] private float lastRate = -1f;

        public bool IsEmitting { get { return system != null && system.emission.enabled && system.emission.rateOverTime.constant > 0.001f; } }
        public int ParticleCount { get { return system != null ? system.particleCount : 0; } }

        /// <summary>The emission rate a style gives under the given preferences (pure; tested).</summary>
        public static float EffectiveRate(AmbientStyle s, VisualPreferences p)
        {
            if (s == null || !s.enabled || p == null || p.reducedMotion) return 0f;
            return s.ratePerSecond * Mathf.Clamp01(p.environmentEffects) * Mathf.Clamp01(p.particleDensity);
        }

        public void Configure(AmbientStyle newStyle, Transform followTarget)
        {
            follow = followTarget;
            if (newStyle == null || !newStyle.enabled) { style = null; if (system != null) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); return; }
            style = newStyle;
            if (system == null) Build();
            Restyle();
            ApplyPreferences();
            if (!system.isPlaying) system.Play();
        }

        private void OnEnable() { VisualPreferencesStore.Changed += ApplyPreferences; }
        private void OnDisable() { VisualPreferencesStore.Changed -= ApplyPreferences; }

        private void Build()
        {
            var go = new GameObject("Fx_Ambient");
            go.transform.SetParent(transform, false);
            system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;

            var shape = system.shape; shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Box;
            var noise = system.noise; noise.enabled = true; noise.quality = ParticleSystemNoiseQuality.Low; noise.frequency = 0.25f; noise.scrollSpeed = 0.15f;
            var col = system.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = FxMaterials.Particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void Restyle()
        {
            var main = system.main;
            main.maxParticles = style.maxParticles;
            main.startLifetime = style.lifetime;
            main.startSize = new ParticleSystem.MinMaxCurve(style.size * 0.6f, style.size);
            main.startColor = new ParticleSystem.MinMaxGradient(style.color, style.secondaryColor);
            var shape = system.shape; shape.scale = new Vector3(style.area.x * 2f, style.area.y * 2f, style.area.z * 2f);
            var vel = system.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = style.drift.x; vel.y = style.drift.y; vel.z = style.drift.z;
            var noise = system.noise; noise.strength = style.turbulence;
        }

        private void ApplyPreferences()
        {
            if (system == null || style == null) return;
            float rate = EffectiveRate(style, VisualPreferencesStore.Current);
            if (Mathf.Approximately(rate, lastRate)) return;
            lastRate = rate;
            var em = system.emission;
            em.enabled = rate > 0.001f;
            em.rateOverTime = rate;
            if (rate <= 0.001f) system.Clear(true);
        }

        private void LateUpdate()
        {
            if (system == null || follow == null) return;
            Vector3 p = follow.position;
            system.transform.position = new Vector3(p.x, p.y + 1.5f, p.z);
        }
    }
}
