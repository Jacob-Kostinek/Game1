using InfinityForge.Core;
using InfinityForge.EnvironmentKit;
using InfinityForge.Player;
using InfinityForge.UI;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace InfinityForge.Maps
{
    /// <summary>
    /// The production minimap and the expanded arena map (V6-V8 revision). One hidden object that survives scene loads, like the audio and environment
    /// services, so no scene setup is needed. It adds two elements to the existing V3 HUD (hud-root): the compact minimap under the currency display and
    /// the full-screen arena map (key M). Both show a pre-baked picture of the arena plus live markers drawn by <see cref="MinimapRaster"/> into a pixel
    /// array that is uploaded to one reused texture at a configurable rate (default 10 Hz). There is no second camera and no per-frame allocation.
    ///
    /// Display only: the map reads positions and never writes gameplay state. While the expanded map is open it reports the pointer as "over the interface"
    /// every frame, so clicks and the mouse wheel never fire the weapon or zoom the camera.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MapService : MonoBehaviour
    {
        public static MapService Instance { get; private set; }

        private const int ExpandedTexture = 480;

        // binding
        private HudView hud;
        private VisualElement hudRoot;
        private PlayerController player;
        private PlayerDeathHandler death;
        private ArenaMapData mapData;
        private MinimapRaster raster;
        private float bindTimer;
        private bool bound;

        // compact minimap
        private VisualElement compact;
        private Image compactImage;
        private Label compactCaption;
        private Texture2D compactTexture;
        private Color32[] compactBuffer;
        private int compactSize;
        private float nextCompact;

        // expanded map
        private VisualElement expandedRoot;
        private Image expandedImage;
        private Label expandedTitle, expandedZoomLabel;
        private Texture2D expandedTexture;
        private Color32[] expandedBuffer;
        private bool expanded;
        private float expandedZoom = 1f;
        private float nextExpanded;

        private readonly MapFrame frame = new MapFrame();
        private readonly MapFrame bigFrame = new MapFrame();

        /// <summary>Counters of the last redraw (benchmark overlay and tests).</summary>
        public int LastDrawnEnemies { get { return frame.drawnEnemies; } }
        public int LastDrawnLoot { get { return frame.drawnLoot; } }
        public bool IsExpanded { get { return expanded; } }
        public bool IsBound { get { return bound; } }
        public int CompactRedraws { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (Instance != null || Application.isBatchMode) return;
            var go = new GameObject("MapServices");
            DontDestroyOnLoad(go);
            go.AddComponent<MapService>();
        }

        private void Awake() { Instance = this; }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            MapPreferencesStore.Changed += OnPreferencesChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            MapPreferencesStore.Changed -= OnPreferencesChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (compactTexture != null) Destroy(compactTexture);
            if (expandedTexture != null) Destroy(expandedTexture);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Unbind(); }

        /// <summary>Phase 8: after an arena change the map data is rebuilt from the new environment (the next update binds again).</summary>
        public void Rebind() { Unbind(); }

        private void Unbind()
        {
            if (compact != null && compact.parent != null) compact.RemoveFromHierarchy();
            if (expandedRoot != null && expandedRoot.parent != null) expandedRoot.RemoveFromHierarchy();
            compact = null; expandedRoot = null; hudRoot = null; hud = null;
            expanded = false; bound = false; bindTimer = 0f; compactSize = 0;
        }

        private void OnPreferencesChanged() { nextCompact = 0f; ApplyCompactLayout(); }

        // ------------------------------------------------------------------------------------------------ binding

        private void TryBind()
        {
            hud = FindAnyObjectByType<HudView>();
            player = FindAnyObjectByType<PlayerController>();
            if (hud == null || player == null) return;
            UIDocument doc = hud.GetComponent<UIDocument>();
            if (doc == null || doc.rootVisualElement == null) return;
            VisualElement root = doc.rootVisualElement.Q("hud-root");
            if (root == null) return;
            hudRoot = root;
            death = player.GetComponent<PlayerDeathHandler>();

            ArenaBounds bounds = ArenaRuntime.Current;
            Vector3 spawn = death != null ? death.RespawnPosition : player.transform.position;
            mapData = ArenaMapData.FromScene(FindAnyObjectByType<EnvironmentRoot>(), bounds, new Vector2(spawn.x, spawn.z));
            raster = new MinimapRaster(mapData);

            BuildCompact();
            BuildExpanded();
            ApplyCompactLayout();
            bound = true;
        }

        private void BuildCompact()
        {
            compact = new VisualElement { name = "minimap" };
            compact.AddToClassList("minimap");
            compact.pickingMode = PickingMode.Ignore;
            compactImage = new Image { name = "minimap-image", scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            compactImage.AddToClassList("minimap__image");
            compactCaption = new Label(mapData.displayName + "   M: map") { pickingMode = PickingMode.Ignore };
            compactCaption.AddToClassList("minimap__caption");
            compact.Add(compactImage);
            compact.Add(compactCaption);
            hudRoot.Add(compact);
        }

        private void BuildExpanded()
        {
            expandedRoot = new VisualElement { name = "arena-map" };
            expandedRoot.AddToClassList("arena-map");
            expandedRoot.style.display = DisplayStyle.None;
            expandedRoot.pickingMode = PickingMode.Position;       // swallows the mouse so it never reaches combat

            var panel = new VisualElement();
            panel.AddToClassList("arena-map__panel");
            expandedTitle = new Label(mapData.displayName);
            expandedTitle.AddToClassList("arena-map__title");
            var hint = new Label("Mouse wheel or + / -: zoom      M or Esc: close");
            hint.AddToClassList("arena-map__hint");
            expandedImage = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            expandedImage.AddToClassList("arena-map__image");

            var legend = new VisualElement();
            legend.AddToClassList("arena-map__legend");
            AddLegend(legend, MapMarkerStyle.PlayerColor, "You");
            AddLegend(legend, MapMarkerStyle.RespawnColor, "Respawn");
            AddLegend(legend, MapMarkerStyle.EnemyColor, "Enemies");
            AddLegend(legend, new Color32(150, 220, 120, 255), "Loot (rarity colour)");
            AddLegend(legend, MapMarkerStyle.LandmarkColor, "Landmarks");

            var row = new VisualElement();
            row.AddToClassList("arena-map__buttons");
            var minus = new Button(() => ZoomExpanded(1f / 1.35f)) { text = "-" };
            var plus = new Button(() => ZoomExpanded(1.35f)) { text = "+" };
            expandedZoomLabel = new Label("1.0x");
            expandedZoomLabel.AddToClassList("arena-map__zoom");
            var close = new Button(() => SetExpanded(false)) { text = "Close" };
            minus.AddToClassList("arena-map__button"); plus.AddToClassList("arena-map__button"); close.AddToClassList("arena-map__button");
            row.Add(minus); row.Add(expandedZoomLabel); row.Add(plus); row.Add(close);

            panel.Add(expandedTitle);
            panel.Add(hint);
            panel.Add(expandedImage);
            panel.Add(legend);
            panel.Add(row);
            expandedRoot.Add(panel);
            hudRoot.Add(expandedRoot);
        }

        private static void AddLegend(VisualElement parent, Color32 color, string text)
        {
            var item = new VisualElement();
            item.AddToClassList("arena-map__legend-item");
            var swatch = new VisualElement();
            swatch.AddToClassList("arena-map__swatch");
            swatch.style.backgroundColor = new Color(color.r / 255f, color.g / 255f, color.b / 255f, 1f);
            var label = new Label(text);
            label.AddToClassList("arena-map__legend-label");
            item.Add(swatch); item.Add(label);
            parent.Add(item);
        }

        // ------------------------------------------------------------------------------------------------ preferences / layout

        private void ApplyCompactLayout()
        {
            if (compact == null) return;
            MapPreferences p = MapPreferencesStore.Current;
            compact.style.display = p.enabled ? DisplayStyle.Flex : DisplayStyle.None;
            compact.style.opacity = p.opacity;
            if (compactSize != p.sizePixels)
            {
                compactSize = p.sizePixels;
                if (compactTexture != null) Destroy(compactTexture);
                compactTexture = NewTexture(compactSize);
                compactBuffer = new Color32[compactSize * compactSize];
                compactImage.image = compactTexture;
                compactImage.style.width = compactSize;
                compactImage.style.height = compactSize;
            }
        }

        private static Texture2D NewTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        }

        // ------------------------------------------------------------------------------------------------ update

        private void Update()
        {
            if (!bound)
            {
                bindTimer -= Time.unscaledDeltaTime;
                if (bindTimer > 0f) return;
                bindTimer = 0.5f;
                TryBind();
                if (!bound) return;
            }
            if (hudRoot == null || player == null) { Unbind(); return; }

            HandleInput();

            bool hudHidden = hudRoot.style.display.value == DisplayStyle.None;
            if (hudHidden) return;

            MapPreferences prefs = MapPreferencesStore.Current;
            float now = Time.unscaledTime;

            if (expanded)
            {
                UiPointer.ReportOver();                  // no firing, no camera zoom while the map is up
                ReadExpandedWheel();
                if (now >= nextExpanded) { nextExpanded = now + 1f / Mathf.Max(4f, prefs.updateHz * 0.5f); DrawExpanded(prefs); }
            }

            if (prefs.enabled && compactTexture != null && now >= nextCompact)
            {
                nextCompact = now + 1f / Mathf.Clamp(prefs.updateHz, 2f, 30f);
                DrawCompact(prefs);
            }
        }

        private void HandleInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null || InfinityForge.Core.KeyBindings.Capturing) return;
            InfinityForge.Core.KeyBindings.Define("map_toggle", "Open or close the arena map", "Interface", Key.M);
            Key mapKey = InfinityForge.Core.KeyBindings.Get("map_toggle", Key.M);

            if (expanded)
            {
                if (CombatPause.IsPaused || kb.escapeKey.wasPressedThisFrame || kb[mapKey].wasPressedThisFrame) SetExpanded(false);
                else if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) ZoomExpanded(1.35f);
                else if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) ZoomExpanded(1f / 1.35f);
                return;
            }

            if (kb[mapKey].wasPressedThisFrame && !UiTextFocus.Active && !CombatPause.IsPaused && Application.isFocused) SetExpanded(true);
        }

        /// <summary>Opens or closes the expanded map. Public so the benchmark and tests can drive it.</summary>
        public void SetExpanded(bool open)
        {
            if (expandedRoot == null || open == expanded) return;
            expanded = open;
            expandedRoot.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open)
            {
                if (expandedTexture == null)
                {
                    expandedTexture = NewTexture(ExpandedTexture);
                    expandedBuffer = new Color32[ExpandedTexture * ExpandedTexture];
                    expandedImage.image = expandedTexture;
                }
                float side = Mathf.Clamp(Screen.height * 0.62f, 320f, 640f);
                expandedImage.style.width = side;
                expandedImage.style.height = side;
                expandedZoom = 1f;
                nextExpanded = 0f;
            }
        }

        private void ZoomExpanded(float factor)
        {
            expandedZoom = Mathf.Clamp(expandedZoom * factor, 1f, 6f);
            nextExpanded = 0f;
        }

        private void ReadExpandedWheel()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) ZoomExpanded(wheel > 0f ? 1.2f : 1f / 1.2f);
        }

        // ------------------------------------------------------------------------------------------------ drawing

        private void FillCommon(MapFrame f, MapPreferences prefs)
        {
            Vector3 pp = player.transform.position;
            f.player = new Vector2(pp.x, pp.z);
            Vector3 aim = player.AimDirection;
            f.aim = new Vector2(aim.x, aim.z);
            f.showEnemies = prefs.showEnemies;
            f.showLoot = prefs.showLoot;
            f.showLandmarks = prefs.showLandmarks;
            f.minLootRarity = prefs.minLootRarity;
            f.maxEnemyMarkers = prefs.maxEnemyMarkers;
            f.maxLootMarkers = prefs.maxLootMarkers;
            f.clusterCell = prefs.clusterCellPixels;
            f.drawPlayer = true;
        }

        private void DrawCompact(MapPreferences prefs)
        {
            FillCommon(frame, prefs);
            frame.viewCenter = frame.player;
            frame.spanMetres = prefs.ViewSpanMetres;
            raster.Compose(compactBuffer, compactSize, compactSize, frame, MapMarkerRegistry.All);
            compactTexture.SetPixelData(compactBuffer, 0);
            compactTexture.Apply(false);
            CompactRedraws++;
        }

        private void DrawExpanded(MapPreferences prefs)
        {
            FillCommon(bigFrame, prefs);
            ArenaBounds b = mapData.bounds;
            float span = b.LargestSpan / expandedZoom;
            bigFrame.spanMetres = span;
            bigFrame.viewCenter = new Vector2(CenterAxis(bigFrame.player.x, b.center.x, b.halfWidth, span), CenterAxis(bigFrame.player.y, b.center.y, b.halfDepth, span));
            bigFrame.clusterCell = Mathf.Max(3, prefs.clusterCellPixels);
            bigFrame.maxEnemyMarkers = prefs.maxEnemyMarkers * 2;
            bigFrame.maxLootMarkers = prefs.maxLootMarkers * 2;
            raster.Compose(expandedBuffer, ExpandedTexture, ExpandedTexture, bigFrame, MapMarkerRegistry.All);
            expandedTexture.SetPixelData(expandedBuffer, 0);
            expandedTexture.Apply(false);
            if (expandedZoomLabel != null) expandedZoomLabel.text = expandedZoom.ToString("0.0") + "x";
        }

        /// <summary>The window centre on one axis: the arena centre while the whole arena fits, otherwise the player, kept inside the arena.</summary>
        public static float CenterAxis(float player, float arenaCentre, float arenaHalf, float span)
        {
            if (span >= arenaHalf * 2f) return arenaCentre;
            return Mathf.Clamp(player, arenaCentre - arenaHalf + span * 0.5f, arenaCentre + arenaHalf - span * 0.5f);
        }
    }
}
