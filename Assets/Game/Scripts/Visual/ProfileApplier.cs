using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InfinityForge.Visual
{
    /// <summary>Scene lighting/atmosphere values (light, ambient, fog, background).</summary>
    public struct LookData
    {
        public Color lightColor;
        public float lightIntensity;
        public Vector3 lightEuler;
        public Color ambient;
        public bool fog;
        public Color fogColor;
        public float fogDensity;
        public Color background;
    }

    /// <summary>
    /// Applies a <see cref="VisualProfile"/> to the scene: sets the GLOBAL shader properties read by
    /// InfinityForge/Stylized and /Outline (so every IF material switches style without being touched),
    /// plus a runtime bloom/vignette volume and (optionally) the profile's own lighting/atmosphere.
    ///
    /// V1.2: the lab can set an environment "base look" (<see cref="SetBaseLook"/>). With
    /// <see cref="UseProfileLighting"/> OFF (default in the lab) every style is shown under that same base
    /// lighting, so styles are compared under identical scene conditions; ON lets each profile bring its own
    /// lighting/fog/background. Restores everything it changed on <see cref="Reset"/> / disable.
    /// Production code since V2.1 (namespace InfinityForge.Visual): used by the Style Lab scenes and, through
    /// <see cref="SceneVisuals"/>, by the playable scenes.
    /// </summary>
    public class ProfileApplier : MonoBehaviour
    {
        [SerializeField] private Light keyLight;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private bool useProfileLighting = true;

        private static readonly int FacetingId = Shader.PropertyToID("_IF_Faceting");
        private static readonly int ToonBandsId = Shader.PropertyToID("_IF_ToonBands");
        private static readonly int RimId = Shader.PropertyToID("_IF_RimStrength");
        private static readonly int EmissionId = Shader.PropertyToID("_IF_EmissionScale");
        private static readonly int AddLightId = Shader.PropertyToID("_IF_AddLightStrength");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_IF_OutlineWidth");
        private static readonly int OutlineStrengthId = Shader.PropertyToID("_IF_OutlineStrength");
        private static readonly int OutlineSpecialId = Shader.PropertyToID("_IF_OutlineSpecialStrength");
        private static readonly int SmoothId = Shader.PropertyToID("_IF_SmoothCharacters");

        private readonly VisualIntensity intensity = new VisualIntensity();
        private VisualProfile current;
        private bool extraLightsEnabled = true;
        private bool hasBase;
        private LookData baseLook;

        // saved originals (used when no base look was set)
        private bool saved;
        private LookData original;
        private UnityEngine.Rendering.AmbientMode origAmbientMode;
        private FogMode origFogMode;
        private CameraClearFlags origClearFlags;
        private bool origPostProcessing;

        private GameObject volumeObject;
        private VolumeProfile volumeProfile;
        private Bloom bloom;
        private Vignette vignette;

        public VisualIntensity Intensity { get { return intensity; } }
        public VisualProfile Current { get { return current; } }

        /// <summary>Environmental effect multiplier of the active profile (1 when no profile) times the central particle density.</summary>
        public float EnvironmentEffects { get { return (current != null ? current.environmentEffectIntensity : 1f) * intensity.ParticleDensity; } }

        public bool UseProfileLighting
        {
            get { return useProfileLighting; }
            set { useProfileLighting = value; Refresh(); }
        }

        public bool ExtraLightsEnabled
        {
            get { return extraLightsEnabled; }
            set { extraLightsEnabled = value; PushAddLight(); }
        }

        public void Configure(Light light, Camera cam)
        {
            keyLight = light;
            targetCamera = cam;
        }

        public static LookData LookFromProfile(VisualProfile p)
        {
            LookData l = new LookData();
            l.lightColor = p.keyLightColor;
            l.lightIntensity = p.keyLightIntensity;
            l.lightEuler = p.keyLightEuler;
            l.ambient = p.ambientColor;
            l.fog = p.fog;
            l.fogColor = p.fogColor;
            l.fogDensity = p.fogDensity;
            l.background = p.backgroundColor;
            return l;
        }

        /// <summary>Sets the environment's own lighting; used whenever profile lighting is off.</summary>
        public void SetBaseLook(LookData look)
        {
            SaveOriginals();
            baseLook = look;
            hasBase = true;
            Refresh();
        }

        public void Apply(VisualProfile profile)
        {
            if (profile == null) { Reset(); return; }
            SaveOriginals();
            current = profile;

            Shader.SetGlobalFloat(FacetingId, profile.faceting ? 1f : 0f);
            Shader.SetGlobalFloat(ToonBandsId, profile.toonBands);
            Shader.SetGlobalFloat(RimId, profile.rimStrength);
            Shader.SetGlobalFloat(EmissionId, Mathf.Max(0.01f, profile.emissionScale));
            Shader.SetGlobalFloat(OutlineWidthId, profile.outlineWidth);
            Shader.SetGlobalFloat(SmoothId, profile.smoothCharacters ? 1f : 0f);
            PushAddLight();

            if (useProfileLighting || !hasBase) ApplyLook(LookFromProfile(profile));
            else ApplyLook(baseLook);

            EnsureVolume();
            ReapplyIntensity();
        }

        private void Refresh()
        {
            if (current != null) Apply(current);
            else if (hasBase) ApplyLook(baseLook);
        }

        private void PushAddLight()
        {
            float strength = current != null ? current.additionalLightStrength : 1f;
            Shader.SetGlobalFloat(AddLightId, extraLightsEnabled ? strength : 0f);
        }

        private void ApplyLook(LookData l)
        {
            if (keyLight != null)
            {
                keyLight.color = l.lightColor;
                keyLight.intensity = l.lightIntensity;
                keyLight.transform.rotation = Quaternion.Euler(l.lightEuler);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = l.ambient;
            RenderSettings.fog = l.fog;
            RenderSettings.fogColor = l.fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = l.fogDensity;
            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = l.background;
            }
        }

        /// <summary>Call after changing <see cref="Intensity"/> values to refresh outline/bloom strength.</summary>
        public void ReapplyIntensity()
        {
            if (current == null) return;
            Shader.SetGlobalFloat(OutlineStrengthId, current.outlineStrength * intensity.OutlineStrength);
            Shader.SetGlobalFloat(OutlineSpecialId, current.specialOutlineStrength * intensity.OutlineStrength);
            if (bloom != null) bloom.intensity.Override(current.bloomIntensity * intensity.BloomIntensity);
            if (vignette != null) vignette.intensity.Override(current.vignetteIntensity);
        }

        /// <summary>"Plain" mode: shader globals neutral, base look (or the scene's original look) restored.</summary>
        public void Reset()
        {
            current = null;
            Shader.SetGlobalFloat(FacetingId, 0f);
            Shader.SetGlobalFloat(ToonBandsId, 0f);
            Shader.SetGlobalFloat(RimId, 0f);
            Shader.SetGlobalFloat(EmissionId, 0f);
            Shader.SetGlobalFloat(OutlineWidthId, 1f);
            Shader.SetGlobalFloat(OutlineStrengthId, 0f);
            Shader.SetGlobalFloat(OutlineSpecialId, 1f);
            Shader.SetGlobalFloat(SmoothId, 0f);
            PushAddLight();

            if (volumeObject != null) volumeObject.SetActive(false);
            if (!saved) return;

            if (hasBase) ApplyLook(baseLook);
            else
            {
                ApplyLook(original);
                RenderSettings.ambientMode = origAmbientMode;
                RenderSettings.fogMode = origFogMode;
                if (targetCamera != null) targetCamera.clearFlags = origClearFlags;
            }
            if (targetCamera != null)
                targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing = origPostProcessing;
        }

        private void SaveOriginals()
        {
            if (saved) return;
            saved = true;
            origAmbientMode = RenderSettings.ambientMode;
            origFogMode = RenderSettings.fogMode;
            original.ambient = RenderSettings.ambientLight;
            original.fog = RenderSettings.fog;
            original.fogColor = RenderSettings.fogColor;
            original.fogDensity = RenderSettings.fogDensity;
            if (keyLight != null)
            {
                original.lightColor = keyLight.color;
                original.lightIntensity = keyLight.intensity;
                original.lightEuler = keyLight.transform.rotation.eulerAngles;
            }
            if (targetCamera != null)
            {
                origClearFlags = targetCamera.clearFlags;
                original.background = targetCamera.backgroundColor;
                origPostProcessing = targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing;
            }
        }

        private void EnsureVolume()
        {
            if (targetCamera != null)
                targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            if (volumeObject == null)
            {
                volumeObject = new GameObject("Visual Profile Volume (runtime)");
                volumeObject.transform.SetParent(transform, false);
                Volume volume = volumeObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 100f;
                volumeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                bloom = volumeProfile.Add<Bloom>(true);
                bloom.threshold.Override(1f);
                bloom.scatter.Override(0.6f);
                vignette = volumeProfile.Add<Vignette>(true);
                vignette.smoothness.Override(0.4f);
                volume.sharedProfile = volumeProfile;
            }
            volumeObject.SetActive(true);
        }

        private void OnDisable()
        {
            Reset();
        }

        private void OnDestroy()
        {
            if (volumeProfile != null) Destroy(volumeProfile);
        }
    }
}
