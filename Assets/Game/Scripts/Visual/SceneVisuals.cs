using UnityEngine;

namespace InfinityForge.Visual
{
    /// <summary>
    /// Production entry point of the visual system (Task V2.1). Put one in every playable scene (and later every dimension):
    /// it owns a <see cref="ProfileApplier"/> and applies the scene's <see cref="VisualProfile"/> (palette lighting, fog,
    /// shader switches, bloom, vignette, outlines). The profile is plain data, so each dimension can reference its own
    /// profile (Faceted Natural for Grasslands, Industrial Moody for facilities, ...) - nothing forces one look on every environment.
    ///
    /// Safe by design: with no profile, or when the InfinityForge shaders are missing/unsupported, it does nothing and the
    /// scene keeps rendering with its ordinary URP Lit materials and lighting. Touches no gameplay, economy or save data.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneVisuals : MonoBehaviour
    {
        [SerializeField] private VisualProfile profile;
        [SerializeField] private Light keyLight;
        [SerializeField] private Camera targetCamera;
        [Tooltip("ON: the profile also sets the key light, ambient, fog and background. OFF: only shader switches and post-processing.")]
        [SerializeField] private bool useProfileLighting = true;

        [System.NonSerialized] private ProfileApplier applier;
        [System.NonSerialized] private bool warned;

        public VisualProfile Profile { get { return profile; } }
        public ProfileApplier Applier { get { return applier; } }

        /// <summary>True when the InfinityForge shaders can be used on this machine/build.</summary>
        public static bool ShadersAvailable()
        {
            Shader s = Shader.Find(StyleMaterialFactory.StylizedShaderName);
            return s != null && s.isSupported;
        }

        private void OnEnable()
        {
            Apply(profile);
        }

        private void OnDisable()
        {
            if (applier != null) applier.Reset();
        }

        /// <summary>Applies another profile at runtime (e.g. when the player enters a different dimension).</summary>
        public void Apply(VisualProfile newProfile)
        {
            profile = newProfile;
            if (profile == null) { Warn("no VisualProfile assigned - scene keeps its default look."); return; }
            if (!ShadersAvailable()) { Warn("InfinityForge shaders unavailable - scene keeps its default URP Lit look."); return; }

            if (applier == null)
            {
                applier = GetComponent<ProfileApplier>();
                if (applier == null) applier = gameObject.AddComponent<ProfileApplier>();
            }
            if (targetCamera == null) targetCamera = Camera.main;
            applier.Configure(keyLight, targetCamera);
            applier.UseProfileLighting = useProfileLighting;
            applier.Apply(profile);
        }

        private void Warn(string message)
        {
            if (warned) return;
            warned = true;
            Debug.LogWarning("[SceneVisuals] " + message, this);
        }
    }
}
