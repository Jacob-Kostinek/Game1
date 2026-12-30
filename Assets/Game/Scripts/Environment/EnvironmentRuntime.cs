using InfinityForge.Player;
using InfinityForge.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.EnvironmentKit
{
    /// <summary>
    /// Creates the runtime services every environment shares (V6-V8), with no scene setup: the occlusion fader (tall scenery steps out of the
    /// camera's way), the wind sway manager and the ambient particles. Like PresentationRoot it lives on one hidden object that survives scene
    /// loads and re-binds itself whenever a scene (or the player / camera) changes. The environment's own settings come from the scene's
    /// <see cref="EnvironmentRoot"/> / <see cref="EnvironmentDefinition"/>; with none the services simply idle. Presentation only.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnvironmentRuntime : MonoBehaviour
    {
        public static EnvironmentRuntime Instance { get; private set; }

        public OcclusionFader Fader { get; private set; }
        public SwayManager Sway { get; private set; }
        public AmbientEffects Ambient { get; private set; }
        public SpawnPresentation Spawns { get; private set; }
        public EnvironmentDefinition Current { get; private set; }

        private float bindTimer;
        private bool bound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("EnvironmentServices");
            DontDestroyOnLoad(go);
            go.AddComponent<EnvironmentRuntime>();
        }

        private void Awake()
        {
            Instance = this;
            Fader = gameObject.AddComponent<OcclusionFader>();
            Sway = gameObject.AddComponent<SwayManager>();
            Ambient = gameObject.AddComponent<AmbientEffects>();
            Spawns = gameObject.AddComponent<SpawnPresentation>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            VisualPreferencesStore.Changed += ApplyPreferences;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            VisualPreferencesStore.Changed -= ApplyPreferences;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { bound = false; bindTimer = 0f; }

        private void Update()
        {
            if (bound && Fader.player != null && Fader.viewCamera != null) return;
            bindTimer -= Time.unscaledDeltaTime;
            if (bindTimer > 0f) return;
            bindTimer = 0.5f;
            Bind();
        }

        /// <summary>Finds the player, camera and the scene's environment definition. Called until it succeeds, again after a scene load.</summary>
        public void Bind()
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            Camera cam = Camera.main;
            if (player == null || cam == null) { bound = false; return; }

            Fader.player = player.transform;
            Fader.viewCamera = cam;
            Sway.player = player.transform;

            EnvironmentRoot root = FindAnyObjectByType<EnvironmentRoot>();
            Current = root != null ? root.definition : null;
            Ambient.Configure(Current != null && Current.ambient != null ? Current.ambient : null, player.transform);
            Spawns.Style = Current != null ? Current.spawn : null;
            ApplyPreferences();
            bound = true;
        }

        private void ApplyPreferences()
        {
            VisualPreferences p = VisualPreferencesStore.Current;
            bool sway = Current != null && Current.windSway && !p.reducedMotion;
            Sway.intensity = sway ? Mathf.Clamp01(p.environmentEffects) : 0f;
        }
    }
}
