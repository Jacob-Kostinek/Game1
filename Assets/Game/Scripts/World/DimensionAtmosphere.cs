using UnityEngine;

namespace InfinityForge.World
{
    /// <summary>
    /// Phase 11: tints the scene's ambient light, fog and camera background to the active dimension. It only changes RenderSettings and the camera clear colour
    /// (never the key light), remembers the originals the first time it runs and restores them when the player is back in Grasslands.
    /// Fog density is deliberately low so enemies and telegraphs stay readable at the camera distance.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class DimensionAtmosphere
    {
        private static bool saved, applied;
        private static Color ambient, fogColor, background;
        private static bool fog; private static float density; private static FogMode fogMode; private static UnityEngine.Rendering.AmbientMode ambientMode;

        public static bool Applied { get { return applied; } }

        public static void Apply(string dimensionId)
        {
            DimensionStyle s = WorldExpansion.StyleOf(dimensionId);
            if (s == null) { Restore(); return; }
            Save();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = s.ambient;
            RenderSettings.fog = s.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = s.fogColor;
            RenderSettings.fogDensity = s.fogDensity;
            Camera cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = s.background; }
            applied = true;
        }

        /// <summary>The pooled ambient particle style of a dimension (null for the Grasslands, which keep their own authored style).</summary>
        public static InfinityForge.EnvironmentKit.AmbientStyle ParticleStyle(string dimensionId)
        {
            var s = new InfinityForge.EnvironmentKit.AmbientStyle();
            switch (dimensionId)
            {
                case "wasteland": s.color = new Color(0.55f, 0.45f, 0.35f, 0.5f); s.secondaryColor = new Color(0.3f, 0.26f, 0.22f, 0.4f); s.ratePerSecond = 10f; s.size = 0.12f; s.drift = new Vector3(0.9f, 0.05f, 0.3f); s.turbulence = 0.6f; break;
                case "forgotten_sands": s.color = new Color(0.9f, 0.75f, 0.45f, 0.5f); s.secondaryColor = new Color(0.8f, 0.6f, 0.3f, 0.35f); s.ratePerSecond = 18f; s.size = 0.1f; s.drift = new Vector3(2.2f, 0.1f, 0.6f); s.turbulence = 0.9f; s.lifetime = 6f; break;
                case "frozen_realm": s.color = new Color(0.95f, 0.98f, 1f, 0.85f); s.secondaryColor = new Color(0.7f, 0.85f, 1f, 0.6f); s.ratePerSecond = 22f; s.size = 0.09f; s.drift = new Vector3(0.4f, -0.9f, 0.2f); s.turbulence = 0.5f; s.area = new Vector3(18f, 6f, 18f); break;
                case "inferno": s.color = new Color(1f, 0.55f, 0.15f, 0.9f); s.secondaryColor = new Color(1f, 0.25f, 0.05f, 0.7f); s.ratePerSecond = 14f; s.size = 0.07f; s.drift = new Vector3(0.2f, 1.1f, 0.1f); s.turbulence = 0.8f; s.lifetime = 5f; break;
                case "cyberworld": s.color = new Color(0.2f, 0.95f, 1f, 0.8f); s.secondaryColor = new Color(0.9f, 0.3f, 1f, 0.6f); s.ratePerSecond = 12f; s.size = 0.06f; s.drift = new Vector3(0f, 0.7f, 0f); s.turbulence = 0.15f; break;
                case "void": s.color = new Color(0.6f, 0.35f, 1f, 0.7f); s.secondaryColor = new Color(0.25f, 0.1f, 0.5f, 0.5f); s.ratePerSecond = 9f; s.size = 0.14f; s.drift = new Vector3(0.05f, 0.12f, 0.05f); s.turbulence = 1.1f; s.lifetime = 14f; break;
                case "celestial_realm": s.color = new Color(1f, 0.9f, 0.5f, 0.85f); s.secondaryColor = new Color(1f, 1f, 1f, 0.7f); s.ratePerSecond = 12f; s.size = 0.08f; s.drift = new Vector3(0.05f, 0.35f, 0.05f); s.turbulence = 0.4f; break;
                default: return null;
            }
            return s;
        }

        /// <summary>Swaps the ambient particle style to the dimension's, or back to the scene's authored one (Grasslands).</summary>
        public static void ApplyParticles(string dimensionId)
        {
            InfinityForge.EnvironmentKit.EnvironmentRuntime env = InfinityForge.EnvironmentKit.EnvironmentRuntime.Instance;
            if (env == null || env.Ambient == null) return;
            InfinityForge.Player.PlayerController pc = Object.FindAnyObjectByType<InfinityForge.Player.PlayerController>();
            if (pc == null) return;
            InfinityForge.EnvironmentKit.AmbientStyle style = ParticleStyle(dimensionId);
            if (style == null) style = env.Current != null ? env.Current.ambient : null;
            env.Ambient.Configure(style, pc.transform);
        }

        public static void Restore()
        {
            if (!applied || !saved) return;
            RenderSettings.ambientMode = ambientMode; RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog; RenderSettings.fogMode = fogMode; RenderSettings.fogColor = fogColor; RenderSettings.fogDensity = density;
            Camera cam = Camera.main; if (cam != null) cam.backgroundColor = background;
            applied = false;
        }

        private static void Save()
        {
            if (saved && applied) return;                 // keep the very first (Grasslands) values
            ambient = RenderSettings.ambientLight; ambientMode = RenderSettings.ambientMode; fog = RenderSettings.fog; fogMode = RenderSettings.fogMode;
            fogColor = RenderSettings.fogColor; density = RenderSettings.fogDensity;
            Camera cam = Camera.main; background = cam != null ? cam.backgroundColor : Color.black;
            saved = true;
        }
    }
}
