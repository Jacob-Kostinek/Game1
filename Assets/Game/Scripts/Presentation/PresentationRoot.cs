using InfinityForge.Player;
using InfinityForge.Visual;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// Creates and owns every presentation service (V2.6) at runtime, so no scene setup is needed: one hidden "PresentationServices" object
    /// (kept across scenes) with the effects service, damage numbers, loot visuals, the preferences applier and, in development builds, the
    /// diagnostics overlay. It listens to scene changes to clear transient effects, and to preference changes to push camera / ground-ring /
    /// intensity values into the existing systems. Presentation only: gameplay never reads anything from here.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PresentationRoot : MonoBehaviour
    {
        public static PresentationRoot Instance { get; private set; }

        public PresentationLibrary Library { get; private set; }
        public EffectsService Effects { get; private set; }
        public DamageNumbers Numbers { get; private set; }
        public LootVisuals Loot { get; private set; }

        private float lastAppliedZoom = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("PresentationServices");
            DontDestroyOnLoad(go);
            go.AddComponent<PresentationRoot>();
        }

        private void Awake()
        {
            Instance = this;
            Library = Resources.Load<PresentationLibrary>("Presentation/PresentationLibrary");
            if (Library == null) Library = PresentationLibrary.CreateDefault();

            Effects = gameObject.AddComponent<EffectsService>();
            Effects.Initialize(Library);
            Numbers = gameObject.AddComponent<DamageNumbers>();
            Numbers.Initialize(Library);
            Loot = gameObject.AddComponent<LootVisuals>();
            Loot.Initialize(Library);
#if UNITY_EDITOR || DEBUG
            gameObject.AddComponent<PresentationDiagnostics>();
#endif
        }

        private void OnEnable()
        {
            VisualPreferencesStore.Changed -= ApplyPreferences; VisualPreferencesStore.Changed += ApplyPreferences;
            SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded; SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDisable()
        {
            VisualPreferencesStore.Changed -= ApplyPreferences;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start() { ApplyPreferences(); }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            lastAppliedZoom = -1f;
            ApplyPreferences();
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (Effects != null) Effects.ClearTransient();
            if (Numbers != null) Numbers.ClearTransient();
            if (Loot != null) Loot.ClearTransient();
        }

        /// <summary>Pushes the current preferences into the existing camera, ground ring and visual intensity. Safe to call at any time.</summary>
        public void ApplyPreferences()
        {
            VisualPreferences p = VisualPreferencesStore.Current;

            ProfileApplier profile = FindAnyObjectByType<ProfileApplier>();
            if (profile != null)
            {
                VisualIntensity vi = profile.Intensity;
                vi.ParticleDensity = p.particleDensity;
                vi.ScreenShake = p.reducedMotion ? 0f : p.screenShake;
                vi.DamageNumberVisibility = p.damageNumberMode == DamageNumberMode.Disabled ? 0f : p.damageNumberOpacity;
                vi.ReducedFlashing = p.reducedFlashes;
            }

            FollowCamera follow = FindAnyObjectByType<FollowCamera>();
            if (follow != null)
            {
                follow.WheelZoomEnabled = p.mouseWheelZoom;
                if (!Mathf.Approximately(lastAppliedZoom, p.cameraDefaultZoom))
                {
                    follow.Zoom = p.cameraDefaultZoom;     // 1.0 = the approved C1 Tactical distance
                    lastAppliedZoom = p.cameraDefaultZoom;
                }
            }

            PlayerGroundRing ring = FindAnyObjectByType<PlayerGroundRing>();
            if (ring != null)
            {
                ring.Visible = p.groundRingVisible;
                ring.Opacity = p.groundRingOpacity;
                ring.Size = p.groundRingSize;
            }
        }
    }
}
