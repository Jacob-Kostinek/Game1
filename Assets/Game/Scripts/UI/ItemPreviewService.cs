using System.Collections.Generic;
using InfinityForge.Extended;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Renders thumbnails of the generated item models (Item_Pet_*, Item_Trophy_*, Item_Ore_*, Item_Mat_*, Item_Acc_*, Item_Mine_*, Item_Fab_*) for the UI.
    /// Same approach as WeaponPreviewService: one hidden stage far above the arena with its own camera that only renders on demand; every distinct
    /// (model, tint) is rendered ONCE into a small Texture2D and cached. Returns null when the model is not generated yet (callers keep their icon).
    /// Presentation only.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ItemPreviewService : MonoBehaviour
    {
        public const int Size = 128;
        private const float StageHeight = 4600f;
        private static ItemPreviewService instance;
        private static bool destroyedOnQuit;

        private Camera cam; private Transform stage; private RenderTexture target;
        private readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> missing = new HashSet<string>();

        public static int RenderCount { get; private set; }

        private static ItemPreviewService Get()
        {
            if (instance != null) return instance;
            if (destroyedOnQuit) return null;
            var host = new GameObject("ItemPreviewService") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            instance = host.AddComponent<ItemPreviewService>(); instance.Build();
            return instance;
        }

        private void Build()
        {
            stage = new GameObject("ItemStage").transform; stage.SetParent(transform, false); stage.position = new Vector3(300f, StageHeight, 0f);
            var camGo = new GameObject("ItemCamera"); camGo.transform.SetParent(stage, false);
            cam = camGo.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 26f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f; cam.allowHDR = false; cam.allowMSAA = false;
            var l = new GameObject("ItemLight"); l.transform.SetParent(stage, false); l.transform.localPosition = new Vector3(2f, 2.5f, -2.5f);
            Light light = l.AddComponent<Light>(); light.type = LightType.Point; light.range = 12f; light.intensity = 3.2f; light.color = new Color(1f, 0.97f, 0.92f); light.shadows = LightShadows.None;
            target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { name = "ItemPreviewTarget", antiAliasing = 1 };
        }

        private void OnDestroy() { if (target != null) target.Release(); if (instance == this) instance = null; }
        private void OnApplicationQuit() { destroyedOnQuit = true; }

        /// <summary>Cached thumbnail of a model with a body tint (the accent is derived from it), or null when the model does not exist.</summary>
        public static Texture2D Thumbnail(string modelName, Color tint)
        {
            ItemPreviewService s = Get(); if (s == null) return null;
            string key = modelName + "|" + ((int)(tint.r * 15f) << 8 | (int)(tint.g * 15f) << 4 | (int)(tint.b * 15f));
            if (s.cache.TryGetValue(key, out Texture2D tex) && tex != null) return tex;
            if (s.missing.Contains(key)) return null;
            tex = s.RenderOne(modelName, tint);
            if (tex == null) { s.missing.Add(key); return null; }
            s.cache[key] = tex; return tex;
        }

        private Texture2D RenderOne(string modelName, Color tint)
        {
            GameObject model = ItemModels.Spawn(modelName, stage, tint, Color.Lerp(tint, Color.white, 0.45f), 1f);
            if (model == null) return null;
            Bounds b = default; bool any = false;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) { Discard(model); return null; }
            model.transform.position += stage.position - b.center; b.center = stage.position;
            float radius = Mathf.Max(0.45f, b.extents.magnitude);
            float dist = radius / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            Quaternion look = Quaternion.Euler(22f, -35f, 0f);
            cam.transform.position = stage.position - look * Vector3.forward * dist; cam.transform.rotation = look;
            cam.aspect = 1f; cam.targetTexture = target; cam.Render(); cam.targetTexture = null; RenderCount++;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "ItemThumb_" + modelName, filterMode = FilterMode.Bilinear };
            RenderTexture prev = RenderTexture.active; RenderTexture.active = target;
            tex.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false); tex.Apply(false, true); RenderTexture.active = prev;
            Discard(model);
            return tex;
        }

        private static void Discard(GameObject go) { go.SetActive(false); Destroy(go); }

        /// <summary>A square element showing the thumbnail, or null when the model is not generated. Callers fall back to their icon.</summary>
        public static VisualElement Create(string modelName, Color tint, float size)
        {
            Texture2D t = Thumbnail(modelName, tint); if (t == null) return null;
            var el = new VisualElement { pickingMode = PickingMode.Ignore }; el.style.width = size; el.style.height = size; el.style.flexShrink = 0f;
            el.style.backgroundImage = new StyleBackground(t); el.style.unitySliceScale = 1f;
            return el;
        }

        public static void ClearCache()
        {
            if (instance == null) return;
            foreach (Texture2D t in instance.cache.Values) if (t != null) Destroy(t);
            instance.cache.Clear(); instance.missing.Clear();
        }
    }
}
