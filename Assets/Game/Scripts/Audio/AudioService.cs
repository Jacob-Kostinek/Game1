using System.Collections.Generic;
using InfinityForge.EnvironmentKit;
using InfinityForge.Player;
using InfinityForge.Presentation;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.Audio
{
    /// <summary>
    /// The game's sound system (V6-V8). It creates itself (one hidden object kept across scenes), builds every clip procedurally on first use,
    /// plays them from a small pool of AudioSources with per-sound limits (so rapid fire cannot pile up), and listens to the same one-way
    /// presentation events as the visual effects plus the level-up event and the UI. It never reads or changes gameplay state:
    /// with the service missing the game behaves identically, only silent. Volumes come from <see cref="AudioPreferencesStore"/>.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class AudioService : MonoBehaviour
    {
        public const int PoolSize = 20;

        public static AudioService Instance { get; private set; }

        private readonly Dictionary<SoundId, AudioClip> clips = new Dictionary<SoundId, AudioClip>();
        private readonly List<AudioSource> pool = new List<AudioSource>(PoolSize);
        private readonly AudioLimiter limiter = new AudioLimiter((int)SoundId.Count);
        private readonly HashSet<VisualElement> hookedRoots = new HashSet<VisualElement>();
        private readonly System.Random rng = new System.Random();

        private AudioSource grassSource, facilitySource;
        private float grassWeight, facilityWeight;
        private Transform player;
        private CharacterLevel subscribedLevel;
        private float discoverTimer;
        private VisualElement lastHover;
        private int played, dropped;

        /// <summary>Counters for the diagnostics / tests.</summary>
        public int PlayedCount { get { return played; } }
        public int DroppedCount { get { return dropped; } }
        public int ActiveVoices
        {
            get { int n = 0; for (int i = 0; i < pool.Count; i++) if (pool[i] != null && pool[i].isPlaying) n++; return n; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            if (Application.isBatchMode) return;                 // no audio device needed for automated runs
            var go = new GameObject("AudioServices");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioService>();
        }

        private void Awake()
        {
            Instance = this;
            for (int i = 0; i < PoolSize; i++)
            {
                var child = new GameObject("Voice" + i);
                child.transform.SetParent(transform, false);
                AudioSource s = child.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.bypassEffects = false;
                pool.Add(s);
            }
            grassSource = MakeLoopSource("AmbienceGrasslands");
            facilitySource = MakeLoopSource("AmbienceFacility");
            dimensionSource = MakeLoopSource("AmbienceDimension");
        }

        private AudioSource dimensionSource;
        private int dimensionVariant = -1;
        private float dimensionWeight;

        private AudioSource MakeLoopSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        private void OnEnable()
        {
            PresentationEvents.Shot += OnShot;
            PresentationEvents.Impact += OnImpact;
            PresentationEvents.Damage += OnDamage;
            PresentationEvents.LootDropped += OnLootDropped;
            PresentationEvents.LootCollected += OnLootCollected;
            PresentationEvents.InventoryFull += OnInventoryFull;
        }

        private void OnDisable()
        {
            PresentationEvents.Shot -= OnShot;
            PresentationEvents.Impact -= OnImpact;
            PresentationEvents.Damage -= OnDamage;
            PresentationEvents.LootDropped -= OnLootDropped;
            PresentationEvents.LootCollected -= OnLootCollected;
            PresentationEvents.InventoryFull -= OnInventoryFull;
            if (subscribedLevel != null) { subscribedLevel.LevelUp -= OnLevelUp; subscribedLevel = null; }
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        // ------------------------------------------------------------------ playing

        /// <summary>Plays a sound if the limiter, the settings and the pool allow it. Returns true when it started.</summary>
        public bool Play(SoundId id, float extraVolume = 1f, float pitch = 1f)
        {
            SoundTable.Describe(id, out AudioBus bus, out float baseVolume, out int maxVoices, out float minInterval, out float jitter);
            float volume = SoundTable.Volume(AudioPreferencesStore.Current, id, extraVolume);
            if (volume <= 0.002f) return false;

            AudioClip clip = GetClip(id);
            if (clip == null) return false;
            float p = pitch * (1f + ((float)rng.NextDouble() * 2f - 1f) * jitter);
            if (!limiter.TryAcquire((int)id, Time.unscaledTime, clip.length / Mathf.Max(0.5f, p), maxVoices, minInterval)) { dropped++; return false; }

            AudioSource source = Acquire();
            if (source == null) { dropped++; return false; }
            source.clip = clip;
            source.volume = volume;
            source.pitch = p;
            source.Play();
            played++;
            return true;
        }

        private AudioSource Acquire()
        {
            for (int i = 0; i < pool.Count; i++) if (!pool[i].isPlaying) return pool[i];
            return null;
        }

        private AudioClip GetClip(SoundId id)
        {
            if (clips.TryGetValue(id, out AudioClip clip)) return clip;
            float[] data = ProceduralAudio.Generate(id);
            clip = AudioClip.Create("IF_" + id, data.Length, 1, ProceduralAudio.SampleRate, false);
            clip.SetData(data, 0);
            clips[id] = clip;
            return clip;
        }

        private float DistanceFactor(Vector3 position)
        {
            if (player == null) return 1f;
            Vector3 d = position - player.position; d.y = 0f;
            return Mathf.Lerp(1f, 0.45f, Mathf.Clamp01(d.magnitude / 35f));
        }

        // ------------------------------------------------------------------ events

        private void OnShot(ShotEvent e)
        {
            SoundId id = e.category == WeaponCategory.Pistol ? SoundId.ShotPistol : e.category == WeaponCategory.Smg ? SoundId.ShotSmg : SoundId.ShotRifle;
            Play(id);
        }

        private void OnImpact(ImpactEvent e)
        {
            SoundId id = e.surface == HitSurface.Enemy ? SoundId.ImpactEnemy : e.surface == HitSurface.Obstacle ? SoundId.ImpactObstacle : SoundId.ImpactGround;
            Play(id, DistanceFactor(e.point));
        }

        private void OnDamage(DamageEvent e)
        {
            if (e.target == null) return;
            if (IsPlayer(e.target.transform)) { Play(SoundId.PlayerDamage); return; }
            float far = DistanceFactor(e.position);
            if (e.killed) Play(SoundId.EnemyDeath, far);
            else if (e.critical) Play(SoundId.EnemyCritical, far);
        }

        private void OnLootDropped(LootEvent e)
        {
            if (e.rarity >= Rarity.Rare) Play(SoundId.LootRare, 0.55f * DistanceFactor(e.position), 1f + 0.03f * (int)e.rarity);
        }

        private void OnLootCollected(LootEvent e)
        {
            if (e.rarity >= Rarity.Epic) Play(SoundId.LootRare, 1f, 1f + 0.02f * (int)e.rarity);
            else Play(SoundId.LootPickup, 1f, 1f + 0.04f * (int)e.rarity);
        }

        private void OnInventoryFull(LootEvent e) { Play(SoundId.InventoryFull); }

        private void OnLevelUp(int level) { Play(SoundId.LevelUp); }

        private bool IsPlayer(Transform t)
        {
            return player != null && (t == player || t.IsChildOf(player));
        }

        // ------------------------------------------------------------------ frame work: discovery, ambience

        private void Update()
        {
            discoverTimer -= Time.unscaledDeltaTime;
            if (discoverTimer <= 0f) { discoverTimer = 1.5f; Discover(); }
            UpdateAmbience(Time.unscaledDeltaTime);
        }

        private void Discover()
        {
            if (player == null)
            {
                PlayerController pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) player = pc.transform;
            }

            PlayerCharacterLevel levelSource = FindAnyObjectByType<PlayerCharacterLevel>();
            if (levelSource != null && levelSource.Level != null && subscribedLevel != levelSource.Level)
            {
                if (subscribedLevel != null) subscribedLevel.LevelUp -= OnLevelUp;
                subscribedLevel = levelSource.Level;
                subscribedLevel.LevelUp += OnLevelUp;
            }

            foreach (UIDocument doc in FindObjectsByType<UIDocument>())
            {
                VisualElement root = doc != null ? doc.rootVisualElement : null;
                if (root == null || hookedRoots.Contains(root)) continue;
                hookedRoots.Add(root);
                root.RegisterCallback<ClickEvent>(OnUiClick, TrickleDown.TrickleDown);
                root.RegisterCallback<PointerOverEvent>(OnUiOver, TrickleDown.TrickleDown);
            }
        }

        private void UpdateAmbience(float dt)
        {
            AmbienceId wanted = AmbienceId.None;
            EnvironmentRuntime env = EnvironmentRuntime.Instance;
            string idName = env != null && env.Current != null ? env.Current.ambienceId : "grasslands";
            if (idName == "grasslands") wanted = AmbienceId.Grasslands;

            float grassGoal = wanted == AmbienceId.Grasslands ? (AudioContext.RangeViewOpen ? 0.15f : 1f) : 0f;
            float facilityGoal = AudioContext.RangeViewOpen ? 1f : 0f;
            grassWeight = Mathf.MoveTowards(grassWeight, grassGoal, dt * 0.8f);
            facilityWeight = Mathf.MoveTowards(facilityWeight, facilityGoal, dt * 0.8f);

            // dimensions beyond the Grasslands: one procedural loop per dimension, cross-faded when the variant changes
            int variant = -1;
            ArenaData arena = WorldRuntime.CurrentArena;
            if (arena != null && arena.dimensionId != null && arena.dimensionId != "grasslands" && !AudioContext.RangeViewOpen)
            {
                IReadOnlyList<DimensionData> dims = WorldCatalog.Dimensions;
                int n = 0;
                for (int i = 0; i < dims.Count; i++)
                {
                    if (dims[i].id == "grasslands") continue;
                    if (dims[i].id == arena.dimensionId) { variant = n; break; }
                    n++;
                }
            }
            if (variant >= 0 && idName == "grasslands") grassWeight = Mathf.MoveTowards(grassWeight, 0f, dt * 2f);
            float dimGoal = variant >= 0 ? 1f : 0f;
            if (variant >= 0 && variant != dimensionVariant)
            {
                if (dimensionWeight > 0.05f) dimGoal = 0f;                    // fade out the old loop, then swap
                else { dimensionVariant = variant; dimensionSource.clip = null; }
            }
            dimensionWeight = Mathf.MoveTowards(dimensionWeight, dimGoal, dt * 0.8f);
            AudioPreferences prefs = AudioPreferencesStore.Current;
            ApplyDimensionLoop(prefs);
            ApplyLoop(grassSource, grassWeight, prefs, true);
            ApplyLoop(facilitySource, facilityWeight, prefs, false);
        }

        private void ApplyDimensionLoop(AudioPreferences prefs)
        {
            float volume = SoundTable.AmbienceVolume(prefs, dimensionWeight) * 0.8f;
            dimensionSource.volume = volume;
            if (volume > 0.002f && dimensionVariant >= 0)
            {
                if (dimensionSource.clip == null)
                {
                    float[] data = ProceduralAudio.DimensionAmbience(dimensionVariant);
                    AudioClip clip = AudioClip.Create("IF_AmbienceDimension" + dimensionVariant, data.Length, 1, ProceduralAudio.SampleRate, false);
                    clip.SetData(data, 0);
                    dimensionSource.clip = clip;
                }
                if (!dimensionSource.isPlaying) dimensionSource.Play();
            }
            else if (dimensionSource.isPlaying) dimensionSource.Pause();
        }

        private void ApplyLoop(AudioSource source, float weight, AudioPreferences prefs, bool grass)
        {
            float volume = SoundTable.AmbienceVolume(prefs, weight) * (grass ? 0.8f : 0.7f);
            source.volume = volume;
            if (volume > 0.002f)
            {
                if (source.clip == null)
                {
                    float[] data = grass ? ProceduralAudio.GrasslandsAmbience() : ProceduralAudio.FacilityAmbience();
                    AudioClip clip = AudioClip.Create(grass ? "IF_AmbienceGrasslands" : "IF_AmbienceFacility", data.Length, 1, ProceduralAudio.SampleRate, false);
                    clip.SetData(data, 0);
                    source.clip = clip;
                }
                if (!source.isPlaying) source.Play();
            }
            else if (source.isPlaying) source.Pause();
        }

        // ------------------------------------------------------------------ interface sounds

        private void OnUiClick(ClickEvent evt)
        {
            if (FindInteractive(evt.target as VisualElement) != null) Play(SoundId.UiClick);
        }

        private void OnUiOver(PointerOverEvent evt)
        {
            VisualElement hit = FindInteractive(evt.target as VisualElement);
            if (hit == lastHover) return;
            lastHover = hit;
            if (hit != null && hit.enabledInHierarchy) Play(SoundId.UiHover);
        }

        /// <summary>The button, toggle, dropdown or tab chip an element belongs to (looks at most five levels up), else null.</summary>
        public static VisualElement FindInteractive(VisualElement element)
        {
            for (int depth = 0; element != null && depth < 5; depth++, element = element.parent)
                if (element is Button || element is Toggle || element is DropdownField || element.ClassListContains("tab")) return element;
            return null;
        }
    }
}
