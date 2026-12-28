using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InfinityForge.StyleLab
{
    /// <summary>
    /// Applies a <see cref="VisualProfile"/> to the scene: sets the GLOBAL shader properties read by
    /// InfinityForge/Stylized and /Outline (so every IF material switches style without being touched),
    /// plus the key light, ambient, fog, camera background and a runtime bloom/vignette volume.
    /// Restores everything it changed on <see cref="Reset"/> / disable. Lives only in the Style Lab scene
    /// in V1.1; the playable Arena is not affected.
    /// </summary>
    public class ProfileApplier : MonoBehaviour
    {
        [SerializeField] private Light keyLight;
        [SerializeField] private Camera targetCamera;

        private static readonly int FacetingId = Shader.PropertyToID("_IF_Faceting");
        private static readonly int ToonBandsId = Shader.PropertyToID("_IF_ToonBands");
        private static readonly int RimId = Shader.PropertyToID("_IF_RimStrength");
        private static readonly int EmissionId = Shader.PropertyToID("_IF_EmissionScale");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_IF_OutlineWidth");
        private static readonly int OutlineStrengthId = Shader.PropertyToID("_IF_OutlineStrength");

        private readonly VisualIntensity intensity = new VisualIntensity();
        private VisualProfile current;

        // saved originals
        private bool saved;
        private Color origAmbient;
        private UnityEngine.Rendering.AmbientMode origAmbientMode;
        private bool origFog;
        private Color origFogColor;
        private FogMode origFogMode;
        private float origFogDensity;
        private Color origLightColor;
        private float origLightIntensity;
        private Quaternion origLightRotation;
        private CameraClearFlags origClearFlags;
        private Color origBackground;
        private bool origPostProcessing;

        private GameObject volumeObject;
        private VolumeProfile volumeProfile;
        private Bloom bloom;
        private Vignette vignette;

        public VisualIntensity Intensity { get { return intensity; } }
        public VisualProfile Current { get { return current; } }

        public void Configure(Light light, Camera cam)
        {
            keyLight = light;
            targetCamera = cam;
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

            if (keyLight != null)
            {
                keyLight.color = profile.keyLightColor;
                keyLight.intensity = profile.keyLightIntensity;
                keyLight.transform.rotation = Quaternion.Euler(profile.keyLightEuler);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = profile.ambientColor;
            RenderSettings.fog = profile.fog;
            RenderSettings.fogColor = profile.fogColor;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = profile.fogDensity;

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = profile.backgroundColor;
            }

            EnsureVolume();
            ReapplyIntensity();
        }

        /// <summary>Call after changing <see cref="Intensity"/> values to refresh outline/bloom strength.</summary>
        public void ReapplyIntensity()
        {
            if (current == null) return;
            Shader.SetGlobalFloat(OutlineStrengthId, current.outlineStrength * intensity.OutlineStrength);
            if (bloom != null) bloom.intensity.Override(current.bloomIntensity * intensity.BloomIntensity);
            if (vignette != null) vignette.intensity.Override(current.vignetteIntensity);
        }

        /// <summary>"Plain" mode: shader globals back to neutral, scene settings restored.</summary>
        public void Reset()
        {
            current = null;
            Shader.SetGlobalFloat(FacetingId, 0f);
            Shader.SetGlobalFloat(ToonBandsId, 0f);
            Shader.SetGlobalFloat(RimId, 0f);
            Shader.SetGlobalFloat(EmissionId, 0f);
            Shader.SetGlobalFloat(OutlineWidthId, 1f);
            Shader.SetGlobalFloat(OutlineStrengthId, 0f);

            if (volumeObject != null) volumeObject.SetActive(false);
            if (!saved) return;

            if (keyLight != null)
            {
                keyLight.color = origLightColor;
                keyLight.intensity = origLightIntensity;
                keyLight.transform.rotation = origLightRotation;
            }
            RenderSettings.ambientMode = origAmbientMode;
            RenderSettings.ambientLight = origAmbient;
            RenderSettings.fog = origFog;
            RenderSettings.fogColor = origFogColor;
            RenderSettings.fogMode = origFogMode;
            RenderSettings.fogDensity = origFogDensity;
            if (targetCamera != null)
            {
                targetCamera.clearFlags = origClearFlags;
                targetCamera.backgroundColor = origBackground;
                targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing = origPostProcessing;
            }
            saved = false;
        }

        private void SaveOriginals()
        {
            if (saved) return;
            saved = true;
            origAmbientMode = RenderSettings.ambientMode;
            origAmbient = RenderSettings.ambientLight;
            origFog = RenderSettings.fog;
            origFogColor = RenderSettings.fogColor;
            origFogMode = RenderSettings.fogMode;
            origFogDensity = RenderSettings.fogDensity;
            if (keyLight != null)
            {
                origLightColor = keyLight.color;
                origLightIntensity = keyLight.intensity;
                origLightRotation = keyLight.transform.rotation;
            }
            if (targetCamera != null)
            {
                origClearFlags = targetCamera.clearFlags;
                origBackground = targetCamera.backgroundColor;
                origPostProcessing = targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing;
            }
        }

        private void EnsureVolume()
        {
            if (targetCamera != null)
                targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            if (volumeObject == null)
            {
                volumeObject = new GameObject("StyleLab Volume (runtime)");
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
