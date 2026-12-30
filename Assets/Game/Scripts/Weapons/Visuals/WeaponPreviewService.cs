using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Weapons
{
    /// <summary>
    /// Renders weapon artwork for the UI (V4/V5): small cached thumbnails for list rows and cards, plus one reusable large render texture for the
    /// rotatable preview. There is NO live camera per item. A single hidden stage (far away from the arena, its own camera that renders only on
    /// demand) is reused; each (weapon type x rarity) thumbnail is rendered once into a Texture2D and cached (3 types x 7 rarities = 21 images).
    /// Created on first use; owns nothing in the gameplay scene. Presentation only.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class WeaponPreviewService : MonoBehaviour
    {
        public const int ThumbWidth = 192, ThumbHeight = 120, LargeWidth = 800, LargeHeight = 450;
        private const float StageHeight = 4000f;

        private static WeaponPreviewService instance;

        private WeaponVisualCatalog visualCatalog;
        private WeaponCatalog weaponCatalog;
        private Camera cam;
        private Transform stage;
        private Light fill;
        private RenderTexture thumbTarget, largeTarget;
        private readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>();
        private GameObject cachedModel;
        private string cachedModelKey;

        public static int RenderCount { get; private set; }
        public static int CachedCount => instance != null ? instance.thumbs.Count : 0;

        public static WeaponPreviewService Get(WeaponVisualCatalog visuals, WeaponCatalog weapons)
        {
            if (instance == null)
            {
                var host = new GameObject("WeaponPreviewService") { hideFlags = HideFlags.HideInHierarchy };
                instance = host.AddComponent<WeaponPreviewService>();
                instance.Build();
            }
            if (visuals != null) instance.visualCatalog = visuals;
            if (weapons != null) instance.weaponCatalog = weapons;
            return instance;
        }

        public bool HasVisual(WeaponDefinition definition)
        {
            WeaponVisualEntry e;
            return visualCatalog != null && definition != null && visualCatalog.TryGetEntry(definition.id, definition.category, out e);
        }

        /// <summary>Cached thumbnail for a weapon type + rarity (rendered on first request). Null when the type has no visual.</summary>
        public Texture2D GetThumbnail(WeaponDefinition definition, Rarity rarity)
        {
            if (definition == null) return null;
            string key = definition.id + "|" + (int)rarity;
            Texture2D tex;
            if (thumbs.TryGetValue(key, out tex) && tex != null) return tex;
            if (!Render(definition, rarity, thumbTarget, -28f, 8f)) return null;
            tex = new Texture2D(ThumbWidth, ThumbHeight, TextureFormat.RGBA32, false) { name = "WeaponThumb_" + key, filterMode = FilterMode.Bilinear };
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = thumbTarget;
            tex.ReadPixels(new Rect(0, 0, ThumbWidth, ThumbHeight), 0, 0, false);
            tex.Apply(false, true);
            RenderTexture.active = previous;
            thumbs[key] = tex;
            return tex;
        }

        /// <summary>Renders the large preview into the shared render texture at the given turntable angle. Returns the texture, or null.</summary>
        public RenderTexture RenderLarge(WeaponDefinition definition, Rarity rarity, float yaw, float pitch)
        {
            return Render(definition, rarity, largeTarget, yaw, pitch) ? largeTarget : null;
        }

        public void ClearCache()
        {
            foreach (Texture2D t in thumbs.Values) if (t != null) Destroy(t);
            thumbs.Clear();
            DiscardModel();
            cachedModelKey = null;
            RarityMaterials.Clear();
        }

        // ------------------------------------------------------------ internals

        private void Build()
        {
            stage = new GameObject("PreviewStage").transform;
            stage.SetParent(transform, false);
            stage.position = new Vector3(0f, StageHeight, 0f);

            var camGo = new GameObject("PreviewCamera");
            camGo.transform.SetParent(stage, false);
            cam = camGo.AddComponent<Camera>();
            cam.enabled = false;                         // rendered manually, only when a preview is requested
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 20f;
            cam.allowHDR = false;
            cam.allowMSAA = false;

            var lightGo = new GameObject("PreviewFill");
            lightGo.transform.SetParent(stage, false);
            lightGo.transform.localPosition = new Vector3(1.4f, 1.2f, -1.2f);
            fill = lightGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 6f;
            fill.intensity = 2.2f;
            fill.color = new Color(1f, 0.97f, 0.92f);
            fill.shadows = LightShadows.None;

            thumbTarget = new RenderTexture(ThumbWidth, ThumbHeight, 24, RenderTextureFormat.ARGB32) { name = "WeaponThumbTarget", antiAliasing = 1 };
            largeTarget = new RenderTexture(LargeWidth, LargeHeight, 24, RenderTextureFormat.ARGB32) { name = "WeaponPreviewLarge", antiAliasing = 1 };
        }

        private bool Render(WeaponDefinition definition, Rarity rarity, RenderTexture target, float yaw, float pitch)
        {
            WeaponVisualEntry entry;
            if (visualCatalog == null || definition == null || !visualCatalog.TryGetEntry(definition.id, definition.category, out entry)) return false;

            // model: reuse the staged instance while the same type + rarity is shown (dragging only rotates), rebuild otherwise
            string key = definition.id + "|" + (int)rarity;
            if (cachedModel == null || cachedModelKey != key)
            {
                DiscardModel();
                cachedModel = Instantiate(entry.prefab, stage);
                cachedModel.name = "PreviewWeapon";
                cachedModel.transform.localPosition = Vector3.zero;
                cachedModel.transform.localRotation = Quaternion.identity;
                WeaponVisualRig rig = WeaponVisualRig.Bind(cachedModel);
                RarityTier tier = weaponCatalog != null ? weaponCatalog.FindTier(rarity) : null;
                rig.ApplyRarity(rarity, tier != null ? tier.color : Color.white, visualCatalog.GetProfile(rarity));
                rig.SetSimplified(true);
                cachedModelKey = key;
            }

            Transform t = cachedModel.transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localPosition = Vector3.zero;

            // frame the model
            Bounds b = default; bool any = false;
            Renderer[] rs = cachedModel.GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < rs.Length; i++)
            {
                if (!any) { b = rs[i].bounds; any = true; } else b.Encapsulate(rs[i].bounds);
            }
            if (!any) return false;
            t.position += stage.position - b.center;       // centre the model on the stage origin
            b.center = stage.position;
            // Frame by a shared minimum size so a pistol looks smaller than a rifle (each weapon is NOT stretched to fill the picture).
            bool large = target == largeTarget;
            float radius = Mathf.Max(large ? LargeMinFrameRadius : MinFrameRadius, b.extents.magnitude);
            float aspect = (float)target.width / target.height;
            float fov = cam.fieldOfView * Mathf.Deg2Rad;
            float fitV = radius / Mathf.Tan(fov * 0.5f);
            float dist = fitV * 0.62f / Mathf.Max(0.2f, entry.previewZoom) + radius;
            if (large)
            {
                // Large preview: frame by the bounding sphere against the HORIZONTAL field of view (weapons are long and thin), so the model
                // is as big as it can be at every turntable angle without being cut off and without being stretched. The camera only moves closer.
                float halfH = Mathf.Atan(Mathf.Tan(fov * 0.5f) * aspect);
                float fitH = radius / Mathf.Sin(halfH) * 1.1f / Mathf.Max(0.2f, entry.previewZoom);
                dist = Mathf.Min(dist, Mathf.Max(fitH, radius * 1.6f));
            }
            Quaternion look = Quaternion.Euler(pitch, -90f, 0f);       // looks along -X from the +X side so the muzzle (+Z) points to the right
            cam.transform.position = stage.position - look * Vector3.forward * dist;
            cam.transform.rotation = look;
            cam.aspect = aspect;
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = null;
            RenderCount++;
            return true;
        }

        private const float MinFrameRadius = 0.62f, LargeMinFrameRadius = 0.5f;

        /// <summary>Removes the staged model NOW. Destroy() is deferred to the end of the frame, so the old model would still be drawn
        /// on top of the next one when several thumbnails are rendered in the same frame (overlapping weapons, wrong decoration).</summary>
        private void DiscardModel()
        {
            if (cachedModel == null) return;
            cachedModel.SetActive(false);
            Destroy(cachedModel);
            cachedModel = null;
        }

        private void OnDestroy()
        {
            if (thumbTarget != null) thumbTarget.Release();
            if (largeTarget != null) largeTarget.Release();
            if (instance == this) instance = null;
        }
    }
}
