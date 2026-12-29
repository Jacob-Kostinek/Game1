using UnityEngine;

namespace InfinityForge.Presentation
{
    public enum ChannelKind { Flash, Spark, Puff, Ember }

    /// <summary>
    /// One long-lived, shared ParticleSystem for one kind of particle (V2.6). Effects do not create objects: they call Emit, which adds
    /// individually coloured/sized particles to the shared system (one draw call per kind, particle memory pre-allocated by maxParticles).
    /// The system's own particle cap is the hard limit; EffectBudget adds the logical per-kind limit above it.
    /// </summary>
    public sealed class ParticleChannel
    {
        public readonly ParticleSystem system;
        public readonly ChannelKind kind;
        private ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
        private bool paused;

        public ParticleChannel(ChannelKind kind, Transform parent, int maxParticles)
        {
            this.kind = kind;
            var go = new GameObject("Fx_" + kind);
            go.transform.SetParent(parent, false);
            system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(8, maxParticles);
            main.startLifetime = 0.3f;
            main.startSize = 0.1f;
            main.startSpeed = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.gravityModifier = kind == ChannelKind.Spark ? 0.5f : (kind == ChannelKind.Ember ? -0.15f : 0f);
            main.stopAction = ParticleSystemStopAction.None;

            var em = system.emission; em.enabled = false;
            var shape = system.shape; shape.enabled = false;

            var col = system.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(kind == ChannelKind.Puff ? 0.8f : 1f, 0.35f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var size = system.sizeOverLifetime;
            size.enabled = true;
            AnimationCurve curve = kind == ChannelKind.Puff ? AnimationCurve.Linear(0f, 0.5f, 1f, 1.3f)
                                 : kind == ChannelKind.Flash ? AnimationCurve.Linear(0f, 1f, 1f, 0.35f)
                                 : AnimationCurve.Linear(0f, 1f, 1f, 0.25f);
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = FxMaterials.Particle;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.renderMode = kind == ChannelKind.Spark ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (kind == ChannelKind.Spark) { r.velocityScale = 0.04f; r.lengthScale = 2.2f; }
            r.sortingFudge = kind == ChannelKind.Puff ? 2f : (kind == ChannelKind.Flash ? -2f : 0f);

            system.Play();
        }

        /// <summary>Adds one particle. Velocity is in metres/second, size in metres, life in seconds.</summary>
        public void Emit(Vector3 position, Vector3 velocity, float size, float life, Color color, float rotationDegrees = 0f)
        {
            emit.position = position;
            emit.velocity = velocity;
            emit.startSize = size;
            emit.startLifetime = life;
            emit.startColor = color;
            emit.rotation = rotationDegrees;
            system.Emit(emit, 1);
        }

        public int ParticleCount { get { return system != null ? system.particleCount : 0; } }

        public void SetPaused(bool value)
        {
            if (system == null || paused == value) return;
            paused = value;
            if (value) system.Pause(false); else system.Play();
        }

        public void Clear()
        {
            if (system != null) system.Clear(true);
        }
    }
}
