using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace InfinityForge.Core
{
    /// <summary>
    /// Phase 11: graphics settings, stored in their own file (graphics_preferences.json), never in the character save. Every field here is APPLIED by
    /// <see cref="GraphicsApplier"/>; nothing is displayed that has no effect. Written, not yet compiled or run by the author.
    /// </summary>
    [Serializable]
    public sealed class GraphicsPreferences
    {
        public const int CurrentVersion = 1;
        public static readonly int[] FpsOptions = { 0, 30, 60, 90, 120, 144, 165, 240 };          // 0 = unlimited
        public static readonly float[] RenderScaleOptions = { 0.5f, 0.6f, 0.75f, 0.85f, 1f, 1.25f, 1.5f };
        public static readonly int[] MsaaOptions = { 1, 2, 4, 8 };
        public static readonly float[] ShadowDistances = { 0f, 20f, 40f, 70f, 110f };            // Off, Low, Medium, High, Ultra
        public static readonly string[] ShadowNames = { "Off", "Low", "Medium", "High", "Ultra" };
        public static readonly string[] ModeNames = { "Fullscreen", "Borderless window", "Windowed" };

        public int version = CurrentVersion;
        public bool hasResolution;                 // false = keep whatever the player/Unity launched with
        public int width, height;
        public int windowMode = 0;                 // 0 exclusive fullscreen, 1 borderless (fullscreen window), 2 windowed
        public bool vsync = true;
        public int fpsLimit = 0;
        public int qualityPreset = -1;             // -1 = leave the project's current quality level
        public int shadowQuality = 3;
        public float renderScale = 1f;
        public int msaa = 4;
        public bool postProcessing = true;
        public float environmentDetail = 1f;       // 0.5..1.5: scales how far decoration is drawn (DecorCuller distance)

        public void Clamp()
        {
            windowMode = Mathf.Clamp(windowMode, 0, 2); fpsLimit = Mathf.Max(0, fpsLimit); shadowQuality = Mathf.Clamp(shadowQuality, 0, ShadowNames.Length - 1);
            renderScale = Mathf.Clamp(renderScale, 0.5f, 1.5f); environmentDetail = Mathf.Clamp(environmentDetail, 0.5f, 1.5f);
            if (Array.IndexOf(MsaaOptions, msaa) < 0) msaa = 4;
            if (width < 640 || height < 360) hasResolution = false;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GraphicsPreferencesStore
    {
        public const string FileName = "graphics_preferences.json";
        private static GraphicsPreferences current;
        public static event Action Changed;
        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        public static GraphicsPreferences Current { get { if (current == null) current = Load(); return current; } }
        public static void NotifyChanged() { Changed?.Invoke(); }

        private static GraphicsPreferences Load()
        {
            var p = new GraphicsPreferences();
            try { if (File.Exists(FilePath)) JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), p); }
            catch (Exception e) { Debug.LogWarning("[Graphics] Could not read graphics settings (defaults used): " + e.Message); p = new GraphicsPreferences(); }
            p.Clamp(); return p;
        }

        public static void Save()
        {
            try { Directory.CreateDirectory(Application.persistentDataPath); File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true)); }
            catch (Exception e) { Debug.LogWarning("[Graphics] Could not save graphics settings: " + e.Message); }
        }

        public static void ResetToDefaults() { current = new GraphicsPreferences(); Save(); NotifyChanged(); }
    }

    /// <summary>
    /// Applies <see cref="GraphicsPreferences"/> at startup and whenever they change. URP asset values changed at runtime are RESTORED when the game or the editor play
    /// session ends, so playing in the editor never rewrites the project's render pipeline asset.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GraphicsApplier : MonoBehaviour
    {
        private static GraphicsApplier instance;
        private bool captured; private float origScale, origShadow; private int origMsaa;
        private UniversalRenderPipelineAsset asset;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("GraphicsApplier"); DontDestroyOnLoad(go); instance = go.AddComponent<GraphicsApplier>();
        }

        private void OnEnable() { GraphicsPreferencesStore.Changed += Apply; Apply(); }
        private void OnDisable() { GraphicsPreferencesStore.Changed -= Apply; }
        private void OnApplicationQuit() { Restore(); }
        private void OnDestroy() { Restore(); if (instance == this) instance = null; }

        private void Restore()
        {
            if (!captured || asset == null) return;
            asset.renderScale = origScale; asset.shadowDistance = origShadow; asset.msaaSampleCount = origMsaa; captured = false;
        }

        public static void ApplyNow() { if (instance != null) instance.Apply(); }

        private void Apply()
        {
            GraphicsPreferences p = GraphicsPreferencesStore.Current;
            if (p.qualityPreset >= 0 && p.qualityPreset < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != p.qualityPreset) QualitySettings.SetQualityLevel(p.qualityPreset, true);

            QualitySettings.vSyncCount = p.vsync ? 1 : 0;
            Application.targetFrameRate = p.vsync ? -1 : (p.fpsLimit > 0 ? p.fpsLimit : -1);      // with vsync on the monitor sets the rate; the limit applies with vsync off

            FullScreenMode mode = p.windowMode == 0 ? FullScreenMode.ExclusiveFullScreen : p.windowMode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (p.hasResolution) { if (Screen.width != p.width || Screen.height != p.height || Screen.fullScreenMode != mode) Screen.SetResolution(p.width, p.height, mode); }
            else if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;

            asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset != null)
            {
                if (!captured) { origScale = asset.renderScale; origShadow = asset.shadowDistance; origMsaa = asset.msaaSampleCount; captured = true; }
                asset.renderScale = p.renderScale;
                asset.shadowDistance = GraphicsPreferences.ShadowDistances[Mathf.Clamp(p.shadowQuality, 0, GraphicsPreferences.ShadowDistances.Length - 1)];
                asset.msaaSampleCount = p.msaa;
            }
            Camera cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = p.postProcessing;
            }
        }

        private float nextCameraCheck;
        private void Update()
        {
            if (Time.unscaledTime < nextCameraCheck) return; nextCameraCheck = Time.unscaledTime + 2f;
            Camera cam = Camera.main; if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null && data.renderPostProcessing != GraphicsPreferencesStore.Current.postProcessing) data.renderPostProcessing = GraphicsPreferencesStore.Current.postProcessing;
        }
    }
}
