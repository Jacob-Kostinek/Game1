using System.Collections.Generic;
using System.Globalization;
using InfinityForge.Combat;
using InfinityForge.Core;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.Presentation
{
    /// <summary>Number text for damage: small values keep a decimal, thousands are grouped, millions and up use the project's NumberFormatter.</summary>
    public static class DamageNumberFormat
    {
        public static string Format(double value)
        {
            if (double.IsNaN(value)) return "?";
            double abs = System.Math.Abs(value);
            if (abs < 10d) return value.ToString("0.#", CultureInfo.InvariantCulture);
            if (abs < 1_000_000d) return System.Math.Round(value).ToString("N0", CultureInfo.InvariantCulture);
            return NumberFormatter.Format(value);
        }
    }

    /// <summary>
    /// Combines hits on the same target into ONE floating number without ever delaying the first one (V2.6 timing fix). Plain C#, no Unity types.
    /// The first hit is shown at once by the caller and registered with <see cref="Begin"/>. Further hits on the same target (and the same
    /// "taken" flag) that arrive before the window ends are merged into that entry and the caller updates the existing number with the running
    /// total. After the window a new number starts. The window is separate from how long a number stays on screen.
    /// </summary>
    public sealed class DamageCombiner
    {
        public sealed class Entry
        {
            public int key;
            public bool taken;
            public double total;
            public int hits;
            public float windowEnd;
            public object handle;     // the on-screen number this entry belongs to (opaque here)
        }

        private readonly List<Entry> entries = new List<Entry>(32);
        private readonly Stack<Entry> spare = new Stack<Entry>();
        public int Merged;

        public int Count { get { return entries.Count; } }

        /// <summary>Merges <paramref name="amount"/> into a still-open entry of this target. Returns false if there is none (the caller then shows a new number).</summary>
        public bool TryMerge(int key, bool taken, double amount, float now, out Entry entry)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (e.key != key || e.taken != taken) continue;
                if (now >= e.windowEnd || e.handle == null) { Recycle(i); break; }   // window over: this target starts a new number
                e.total += amount;
                e.hits++;
                Merged++;
                entry = e;
                return true;
            }
            entry = null;
            return false;
        }

        /// <summary>Registers a newly shown number so later hits inside <paramref name="window"/> seconds can update it.</summary>
        public Entry Begin(int key, bool taken, double amount, float now, float window, object handle)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].key == key && entries[i].taken == taken) { Recycle(i); break; }
            Entry e = spare.Count > 0 ? spare.Pop() : new Entry();
            e.key = key; e.taken = taken; e.total = amount; e.hits = 1; e.windowEnd = now + window; e.handle = handle;
            entries.Add(e);
            return e;
        }

        /// <summary>The number was removed from the screen: its entry can no longer take hits.</summary>
        public void Forget(object handle)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                if (ReferenceEquals(entries[i].handle, handle)) Recycle(i);
        }

        /// <summary>Drops entries whose window is over (keeps the list small).</summary>
        public void Prune(float now)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
                if (now >= entries[i].windowEnd) Recycle(i);
        }

        public void Clear()
        {
            for (int i = entries.Count - 1; i >= 0; i--) Recycle(i);
        }

        private void Recycle(int index)
        {
            Entry e = entries[index];
            e.handle = null;
            entries.RemoveAt(index);
            spare.Push(e);
        }
    }

    /// <summary>
    /// Floating damage numbers (V2.6): pooled UI Toolkit labels on a display-only overlay (Barlow font, never intercepts the mouse). Numbers
    /// show the damage ACTUALLY applied (reported by Damageable) and appear in the same frame as the confirmed hit (V2.6 timing fix).
    /// Display modes: All (one number per hit), Combined (first hit at once, later hits on the same target within the aggregation window update
    /// that number), Critical only, Minimal (damage dealt only, first hit at once, longer per-target window), Disabled. The number of live labels
    /// is capped (oldest is recycled); when the per-frame spawn limit is hit the hit is merged into a live number of the same target if there
    /// is one, otherwise skipped. Nothing is queued, so nothing is ever shown late and nothing can grow without bound.
    /// Hidden and frozen while arena combat is paused.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        private class Live
        {
            public Label label;
            public Vector3 worldStart;
            public float age, duration, rise, baseFont, opacity, jitterX;
            public bool active, placed, critical, taken;
            public double total;
            public int hits;
        }

        private const int MaxCreateAttempts = 8;

        private PresentationLibrary library;
        private EffectLimits limits;
        private DamageNumberTiming timing;
        private UIDocument document;
        private VisualElement overlay;
        private Font font;
        private readonly List<Live> pool = new List<Live>();
        private readonly Stack<Live> free = new Stack<Live>();
        private readonly DamageCombiner combiner = new DamageCombiner();
        private Camera cam;
        private int spawnedThisFrame, lastSpawnFrame = -1;
        private int createAttempts;

        public int ActiveCount { get; private set; }
        public int Capacity { get { return limits != null ? limits.maxDamageNumbers : 0; } }
        /// <summary>Hits folded into an already visible number instead of getting their own.</summary>
        public int AggregatedEvents { get { return combiner.Merged; } }
        public int Recycled { get; private set; }
        public int Spawned { get; private set; }
        public int DroppedDisabled { get; private set; }
        /// <summary>Hits not shown because the per-frame spawn limit was hit and no live number of that target could take them.</summary>
        public int SkippedOverflow { get; private set; }

        public void Initialize(PresentationLibrary lib)
        {
            library = lib;
            limits = lib.limits ?? new EffectLimits();
            timing = lib.damageTiming ?? new DamageNumberTiming();
        }

        private void OnEnable() { PresentationEvents.Damage -= OnDamage; PresentationEvents.Damage += OnDamage; }
        private void OnDisable() { PresentationEvents.Damage -= OnDamage; }

        private static bool IsTaken(Damageable t) { return t.TryGetComponent(out InfinityForge.Player.PlayerController _); }

        private float WindowFor(DamageNumberMode mode)
        {
            return mode == DamageNumberMode.Minimal ? timing.MinimalWindow : timing.CombinedWindow;
        }

        private void OnDamage(DamageEvent e)
        {
            if (limits == null || e.target == null || e.amount <= 0d) return;
            VisualPreferences p = VisualPreferencesStore.Current;
            DamageNumberMode mode = p.damageNumberMode;
            if (mode == DamageNumberMode.Disabled) { DroppedDisabled++; return; }
            bool taken = IsTaken(e.target);
            if (mode == DamageNumberMode.CriticalOnly && !e.critical) return;
            if (mode == DamageNumberMode.Minimal && taken) return;

            Vector3 pos = e.position + Vector3.up * 0.9f;
            int key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(e.target);   // identity key (GetInstanceID is obsolete)
            float now = Time.time;
            bool combine = mode == DamageNumberMode.Combined || mode == DamageNumberMode.Minimal;

            DamageCombiner.Entry entry;
            if (combine && combiner.TryMerge(key, taken, e.amount, now, out entry))
            {
                ApplyMerge((Live)entry.handle, entry, e.critical);
                return;
            }

            if (!CanSpawnThisFrame())
            {
                // Per-frame limit: fold into this target's live number if its window is still open, otherwise skip (never delay).
                if (!combine && combiner.TryMerge(key, taken, e.amount, now, out entry)) ApplyMerge((Live)entry.handle, entry, e.critical);
                else SkippedOverflow++;
                return;
            }

            if (ActiveCount >= limits.maxDamageNumbers) RecycleOldest();
            Live n = Spawn(e.amount, e.critical, taken, pos, mode);
            if (n != null) combiner.Begin(key, taken, e.amount, now, WindowFor(mode), n);
        }

        private bool CanSpawnThisFrame()
        {
            if (lastSpawnFrame != Time.frameCount) { lastSpawnFrame = Time.frameCount; spawnedThisFrame = 0; }
            return spawnedThisFrame < limits.maxNewNumbersPerFrame;
        }

        private void Update()
        {
            if (limits == null) return;
            bool paused = CombatPause.IsPaused;
            if (overlay != null) overlay.style.display = paused ? DisplayStyle.None : DisplayStyle.Flex;
            if (paused) return;

            // Create the overlay before the first hit so the first number never pays for it.
            if (overlay == null && createAttempts < MaxCreateAttempts) EnsureOverlay();

            combiner.Prune(Time.time);

            if (ActiveCount == 0) return;
            Camera c = Cam();
            if (c == null || overlay == null || overlay.panel == null) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                Live n = pool[i];
                if (!n.active) continue;
                n.age += dt;
                if (n.age >= n.duration) { Release(n); continue; }
                Place(n, c);
            }
        }

        /// <summary>Positions and fades one number. Returns false while the camera or panel is not ready (the label stays hidden until then).</summary>
        private bool Place(Live n, Camera c)
        {
            if (c == null || overlay == null || overlay.panel == null) return false;
            float t = Mathf.Clamp01(n.age / n.duration);
            float eased = 1f - (1f - t) * (1f - t);
            Vector3 world = n.worldStart + new Vector3(n.jitterX, n.rise * eased, 0f);
            Vector3 vp = c.WorldToViewportPoint(world);
            if (vp.z < 0f) { n.label.style.display = DisplayStyle.None; return true; }
            Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(overlay.panel, world, c);
            n.label.style.left = panelPos.x;
            n.label.style.top = panelPos.y;
            float fade = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            n.label.style.opacity = n.opacity * fade;
            n.label.style.display = DisplayStyle.Flex;     // shown only after it has a position (no flash at the top-left corner)
            n.placed = true;
            return true;
        }

        private Camera Cam()
        {
            if (cam == null) cam = Camera.main;
            return cam;
        }

        private DamageNumberStyle StyleFor(bool critical, bool taken)
        {
            return critical ? library.damageCritical : (taken ? library.damageTaken : library.damageDealt);
        }

        private string TextFor(Live n)
        {
            return DamageNumberFormat.Format(n.total) + (n.critical ? "!" : string.Empty);
        }

        private void ApplyMerge(Live n, DamageCombiner.Entry entry, bool critical)
        {
            if (n == null || !n.active) return;
            n.total = entry.total;
            n.hits = entry.hits;
            if (critical && !n.critical)
            {
                n.critical = true;
                DamageNumberStyle s = library.damageCritical;
                n.label.style.color = s.color;
                n.baseFont = s.fontSize * VisualPreferencesStore.Current.damageNumberSize;
                n.label.style.fontSize = n.baseFont;
            }
            n.label.text = TextFor(n);
        }

        private Live Spawn(double amount, bool critical, bool taken, Vector3 pos, DamageNumberMode mode)
        {
            if (!EnsureOverlay()) return null;
            VisualPreferences p = VisualPreferencesStore.Current;
            DamageNumberStyle style = StyleFor(critical, taken);
            Live n = free.Count > 0 ? free.Pop() : null;
            if (n == null)
            {
                if (pool.Count >= limits.maxDamageNumbers) { RecycleOldest(); n = free.Count > 0 ? free.Pop() : null; }
                if (n == null) n = CreateLive();
            }

            bool minimal = mode == DamageNumberMode.Minimal;
            bool reducedMotion = p.reducedMotion;
            n.active = true;
            n.placed = false;
            n.age = 0f;
            n.critical = critical;
            n.taken = taken;
            n.total = amount;
            n.hits = 1;
            n.duration = Mathf.Max(0.3f, style.duration * (minimal ? 0.8f : 1f) * (reducedMotion ? 0.8f : 1f));
            n.rise = reducedMotion ? 0f : style.rise;
            n.jitterX = reducedMotion ? 0f : Random.Range(-style.jitter, style.jitter);
            n.worldStart = pos;
            n.baseFont = style.fontSize * p.damageNumberSize * (minimal ? 0.8f : 1f);
            n.opacity = Mathf.Clamp01(style.opacity * p.damageNumberOpacity);

            n.label.text = TextFor(n);
            n.label.style.color = style.color;
            n.label.style.fontSize = n.baseFont;
            n.label.style.opacity = n.opacity;
            n.label.style.display = DisplayStyle.None;      // hidden until positioned, then shown by Place

            ActiveCount++;
            Spawned++;
            spawnedThisFrame++;
            Place(n, Cam());                                 // visible in the same frame as the hit when the panel is ready
            return n;
        }

        /// <summary>Developer/showcase: shows one number regardless of the display mode (still pooled and capped).</summary>
        public void ShowDemo(double amount, bool critical, bool taken, Vector3 position)
        {
            if (limits == null) return;
            if (ActiveCount >= limits.maxDamageNumbers) RecycleOldest();
            Spawn(amount, critical, taken, position, DamageNumberMode.All);
        }

        private Live CreateLive()
        {
            var label = new Label();
            label.pickingMode = PickingMode.Ignore;
            label.style.position = Position.Absolute;
            label.style.left = 0; label.style.top = 0;
            label.style.display = DisplayStyle.None;
            label.style.translate = new Translate(Length.Percent(-50f), Length.Percent(-50f));
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.85f);
            label.style.unityTextOutlineWidth = 1.2f;
            if (font != null) label.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(font));
            overlay.Add(label);
            var n = new Live { label = label };
            pool.Add(n);
            return n;
        }

        private void Release(Live n)
        {
            n.active = false;
            n.label.style.display = DisplayStyle.None;
            combiner.Forget(n);
            free.Push(n);
            ActiveCount = Mathf.Max(0, ActiveCount - 1);
        }

        private void RecycleOldest()
        {
            Live oldest = null;
            for (int i = 0; i < pool.Count; i++)
                if (pool[i].active && (oldest == null || pool[i].age > oldest.age)) oldest = pool[i];
            if (oldest != null) { Release(oldest); Recycled++; }
        }

        private bool EnsureOverlay()
        {
            if (overlay != null) return true;     // the panel can attach a frame later; Place guards against a missing panel
            if (createAttempts >= MaxCreateAttempts) return false;
            createAttempts++;

            UIDocument existing = null;
            foreach (UIDocument d in FindObjectsByType<UIDocument>())
                if (d != document && d.panelSettings != null) { existing = d; break; }
            if (existing == null)
            {
                if (createAttempts >= MaxCreateAttempts) Debug.LogWarning("[Presentation] No UIDocument with PanelSettings found: damage numbers are disabled in this scene.");
                return false;
            }

            font = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");
            if (font == null) Debug.LogWarning("[Presentation] Barlow Condensed Bold not found in Resources/Fonts; damage numbers use the default font.");

            var go = new GameObject("DamageNumbersUI");
            go.transform.SetParent(transform, false);
            document = go.AddComponent<UIDocument>();
            document.panelSettings = existing.panelSettings;
            document.sortingOrder = 40;
            overlay = document.rootVisualElement;   // available right after AddComponent for a runtime document
            overlay.pickingMode = PickingMode.Ignore;
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0; overlay.style.top = 0; overlay.style.right = 0; overlay.style.bottom = 0;
            return true;
        }

        /// <summary>Drops every number and open aggregation window (scene change).</summary>
        public void ClearTransient()
        {
            for (int i = 0; i < pool.Count; i++) if (pool[i].active) Release(pool[i]);
            combiner.Clear();
            ActiveCount = 0;
            if (document != null) Destroy(document.gameObject);
            overlay = null; document = null; createAttempts = 0;
            pool.Clear(); free.Clear();
        }
    }
}
