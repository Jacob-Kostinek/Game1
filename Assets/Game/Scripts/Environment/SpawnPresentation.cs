using InfinityForge.Presentation;
using UnityEngine;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// The enemy spawn presentation service (V6-V8 revision). It lives on the hidden EnvironmentServices object and draws the look of
    /// <see cref="SpawnStyle"/> (Grasslands: dust puffs and grass blades thrown up while the enemy rises out of the ground). Two shared, capped particle
    /// systems are fed with Emit(), so a spawn costs no GameObjects and no allocation. Counts follow the Environment effects and Particle density settings and
    /// are zero with Reduced motion. Each dimension supplies its own style through its EnvironmentDefinition; elite and boss tiers scale the effect up.
    /// Presentation only: it never changes who spawns, where or when.
    /// </summary>
    public sealed class SpawnPresentation : MonoBehaviour
    {
        [System.NonSerialized] private ParticleSystem dust;
        [System.NonSerialized] private ParticleSystem accent;
        [System.NonSerialized] private SpawnStyle style = new SpawnStyle();

        public SpawnStyle Style { get { return style; } set { style = value ?? new SpawnStyle(); } }
        public int Plays { get; private set; }

        /// <summary>Starts the rise animation on a freshly created enemy and emits the burst. The caller keeps the enemy still for <paramref name="seconds"/>.</summary>
        public void Begin(Transform enemy, float seconds, SpawnTier tier)
        {
            if (enemy == null) return;
            float depth = style.riseDepth * (tier == SpawnTier.Boss ? 1.6f : tier == SpawnTier.Elite ? 1.2f : 1f);
            Vector3 ground = enemy.position;                      // before the rise moves the enemy below the floor
            EnemyRise rise = enemy.GetComponent<EnemyRise>();
            if (rise == null) rise = enemy.gameObject.AddComponent<EnemyRise>();
            rise.Begin(seconds, depth);
            EmitBurst(ground, tier);
        }

        /// <summary>Particles only (no animation). Public so the benchmark can stress it.</summary>
        public void EmitBurst(Vector3 groundPoint, SpawnTier tier)
        {
            Plays++;
            VisualPreferences prefs = VisualPreferencesStore.Current;
            int dustCount = EffectiveCount(style.dustCount, prefs, tier);
            int accentCount = EffectiveCount(style.accentCount, prefs, tier);
            if (dustCount == 0 && accentCount == 0) return;
            EnsureSystems();

            float tierScale = TierScale(tier);
            float size = style.particleSize * tierScale;
            Color dustColor = style.dustColor, accentColor = style.accentColor;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < dustCount; i++)
            {
                float a = Random.value * Mathf.PI * 2f, speed = Random.Range(0.8f, 2.0f) * tierScale;
                ep.position = groundPoint + new Vector3(Mathf.Cos(a) * 0.35f, 0.08f, Mathf.Sin(a) * 0.35f);
                ep.velocity = new Vector3(Mathf.Cos(a) * speed, Random.Range(0.4f, 1.2f), Mathf.Sin(a) * speed);
                ep.startSize = size * Random.Range(0.7f, 1.3f);
                ep.startLifetime = Random.Range(0.55f, 0.95f);
                ep.startColor = dustColor;
                dust.Emit(ep, 1);
            }
            for (int i = 0; i < accentCount; i++)
            {
                float a = Random.value * Mathf.PI * 2f, speed = Random.Range(0.3f, 1.4f) * tierScale;
                ep.position = groundPoint + new Vector3(Mathf.Cos(a) * 0.25f, 0.1f, Mathf.Sin(a) * 0.25f);
                ep.velocity = new Vector3(Mathf.Cos(a) * speed, Random.Range(2.2f, 3.8f) * Mathf.Sqrt(tierScale), Mathf.Sin(a) * speed);
                ep.startSize = size * Random.Range(0.25f, 0.45f);
                ep.startLifetime = Random.Range(0.7f, 1.1f);
                ep.startColor = Color.Lerp(accentColor, Color.white, Random.Range(0f, 0.35f));
                ep.rotation = Random.Range(0f, 360f);
                accent.Emit(ep, 1);
            }
        }

        /// <summary>Particles for one spawn under the given preferences (pure; tested). Zero with Reduced motion; scaled by Particle density and Environment effects; capped.</summary>
        public static int EffectiveCount(int baseCount, VisualPreferences p, SpawnTier tier)
        {
            if (baseCount <= 0 || p == null || p.reducedMotion) return 0;
            float k = Mathf.Clamp01(p.particleDensity) * Mathf.Clamp01(p.environmentEffects) * TierScale(tier);
            return Mathf.Clamp(Mathf.RoundToInt(baseCount * k), 0, 48);
        }

        /// <summary>Elite and boss spawns are bigger (no gameplay behind them yet).</summary>
        public static float TierScale(SpawnTier tier)
        {
            return tier == SpawnTier.Boss ? 2.2f : tier == SpawnTier.Elite ? 1.5f : 1f;
        }

        private void EnsureSystems()
        {
            if (dust == null) dust = BuildSystem("Fx_SpawnDust", 0.15f, 1.5f, 160);
            if (accent == null) accent = BuildSystem("Fx_SpawnBlades", 1.4f, 1f, 120);
        }

        private ParticleSystem BuildSystem(string name, float gravity, float endScale, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max; main.gravityModifier = gravity; main.startSpeed = 0f;
            var emission = system.emission; emission.enabled = false;
            var shape = system.shape; shape.enabled = false;
            var col = system.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = system.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, endScale)));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = FxMaterials.Particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            system.Play();
            return system;
        }
    }
}
