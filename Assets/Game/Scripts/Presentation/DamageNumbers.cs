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
    /// Adds damage events together per target (Combined and Minimal modes, and overflow protection in All mode). Plain C#, no Unity types.
    /// </summary>
    public sealed class DamageAggregator
    {
        public struct Entry
        {
            public int key;
            public double amount;
            public int hits;
            public bool critical;
            public bool taken;
            public float firstTime;
            public Vector3 position;
        }

        private readonly List<Entry> entries = new List<Entry>();
        public int AggregatedEvents;

        public int PendingCount { get { return entries.Count; } }

        public void Add(int key, double amount, bool critical, bool taken, Vector3 position, float now)
        {
            AggregatedEvents++;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].key != key || entries[i].taken != taken) continue;
                Entry e = entries[i];
                e.amount += amount; e.hits++; e.critical |= critical; e.position = position;
                entries[i] = e;
                return;
            }
            entries.Add(new Entry { key = key, amount = amount, hits = 1, critical = critical, taken = taken, firstTime = now, position = position });
        }

        /// <summary>Moves every entry that is at least <paramref name="window"/> seconds old into <paramref name="output"/>.</summary>
        public void Flush(float now, float window, List<Entry> output)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (now - entries[i].firstTime < window) continue;
                output.Add(entries[i]);
                entries.RemoveAt(i);
            }
        }

        public void Clear() { entries.Clear(); }
    }

    /// <summary>
    /// Floating damage numbers (V2.6): pooled UI Toolkit labels on a display-only overlay (Barlow font, never intercepts the mouse). Numbers
    /// show the damage ACTUALLY applied (reported by Damageable). Display modes: All, Combined, Critical only, Minimal, Disabled. The number of live
    /// labels is capped; when the cap or the per-frame spawn limit is reached, new damage is merged into the aggregator instead of being
    /// queued, so nothing can grow without bound. Hidden and frozen while arena combat is paused.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        private class Live
        {
            public Label label;
            public Vector3 worldStart;
            public float age, duration, rise, baseFont, opacity, jitterX;
            public bool active;
        }

        private PresentationLibrary library;
        private EffectLimits limits;
        private UIDocument document;
        private VisualElement overlay;
        private Font font;
        private readonly List<Live> pool = new List<Live>();
        private readonly Stack<Live> free = new Stack<Live>();
        private readonly DamageAggregator aggregator = new DamageAggregator();
        private readonly List<DamageAggregator.Entry> flushBuffer = new List<DamageAggregator.Entry>(16);
        private Camera cam;
        private int spawnedThisFrame, lastSpawnFrame = -1;
        private bool triedCreate;

        public int ActiveCount { get; private set; }
        public int Capacity { get { return limits != null ? limits.maxDamageNumbers : 0; } }
        public int AggregatedEvents { get { return aggregator.AggregatedEvents; } }
        public int Recycled { get; private set; }
        public int Spawned { get; private set; }
        public int DroppedDisabled { get; private set; }

        public void Initialize(PresentationLibrary lib)
        {
            library = lib;
            limits = lib.limits ?? new EffectLimits();
        }

        private void OnEnable() { PresentationEvents.Damage -= OnDamage; PresentationEvents.Damage += OnDamage; }
        private void OnDisable() { PresentationEvents.Damage -= OnDamage; }

        private static bool IsTaken(Damageable t) { return t.TryGetComponent(out InfinityForge.Player.PlayerController _); }

        private void OnDamage(DamageEvent e)
        {
            if (e.target == null || e.amount <= 0d) return;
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
            if (!combine)
            {
                // All: show at once unless too many are alive / spawned this frame; then merge instead of queueing
                if (ActiveCount < limits.maxDamageNumbers && CanSpawnThisFrame()) { Spawn(e.amount, e.critical, taken, pos, 1, false); return; }
            }
            aggregator.Add(key, e.amount, e.critical, taken, pos, now);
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

            VisualPreferences p = VisualPreferencesStore.Current;
            float window = p.damageNumberMode == DamageNumberMode.Minimal ? 1.0f : 0.35f;
            if (p.damageNumberMode == DamageNumberMode.All) window = 0.1f;    // only overflow sits in the aggregator
            flushBuffer.Clear();
            aggregator.Flush(Time.time, window, flushBuffer);
            for (int i = 0; i < flushBuffer.Count; i++)
            {
                DamageAggregator.Entry en = flushBuffer[i];
                if (ActiveCount >= limits.maxDamageNumbers) RecycleOldest();
                Spawn(en.amount, en.critical, en.taken, en.position, en.hits, true);
            }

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
                float t = n.age / n.duration;
                float eased = 1f - (1f - t) * (1f - t);
                Vector3 world = n.worldStart + new Vector3(n.jitterX, n.rise * eased, 0f);
                Vector3 vp = c.WorldToViewportPoint(world);
                if (vp.z < 0f) { n.label.style.display = DisplayStyle.None; continue; }
                n.label.style.display = DisplayStyle.Flex;
                Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(overlay.panel, world, c);
                n.label.style.left = panelPos.x;
                n.label.style.top = panelPos.y;
                float fade = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                n.label.style.opacity = n.opacity * fade;
            }
        }

        private Camera Cam()
        {
            if (cam == null) cam = Camera.main;
            return cam;
        }

        private void Spawn(double amount, bool critical, bool taken, Vector3 pos, int hits, bool combined)
        {
            if (!EnsureOverlay()) return;
            VisualPreferences p = VisualPreferencesStore.Current;
            DamageNumberStyle style = critical ? library.damageCritical : (taken ? library.damageTaken : library.damageDealt);
            Live n = free.Count > 0 ? free.Pop() : null;
            if (n == null)
            {
                if (pool.Count >= limits.maxDamageNumbers) { RecycleOldest(); n = free.Count > 0 ? free.Pop() : null; }
                if (n == null) n = CreateLive();
            }

            bool minimal = p.damageNumberMode == DamageNumberMode.Minimal;
            bool reducedMotion = p.reducedMotion;
            n.active = true;
            n.age = 0f;
            n.duration = Mathf.Max(0.3f, style.duration * (minimal ? 0.8f : 1f) * (reducedMotion ? 0.8f : 1f));
            n.rise = reducedMotion ? 0f : style.rise;
            n.jitterX = reducedMotion ? 0f : Random.Range(-style.jitter, style.jitter);
            n.worldStart = pos;
            n.baseFont = style.fontSize * p.damageNumberSize * (minimal ? 0.8f : 1f) * (combined && hits > 3 ? 1.1f : 1f);
            n.opacity = Mathf.Clamp01(style.opacity * p.damageNumberOpacity);

            n.label.text = DamageNumberFormat.Format(amount) + (critical ? "!" : string.Empty);
            n.label.style.color = style.color;
            n.label.style.fontSize = n.baseFont;
            n.label.style.opacity = n.opacity;
            n.label.style.display = DisplayStyle.Flex;

            ActiveCount++;
            Spawned++;
            spawnedThisFrame++;
        }

        /// <summary>Developer/showcase: shows one number regardless of the display mode (still pooled and capped).</summary>
        public void ShowDemo(double amount, bool critical, bool taken, Vector3 position)
        {
            if (limits == null) return;
            if (ActiveCount >= limits.maxDamageNumbers) RecycleOldest();
            Spawn(amount, critical, taken, position, 1, false);
        }

        private Live CreateLive()
        {
            var label = new Label();
            label.pickingMode = PickingMode.Ignore;
            label.style.position = Position.Absolute;
            label.style.left = 0; label.style.top = 0;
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
            if (overlay != null) return true;     // the panel can attach a frame later; Update guards against a missing panel
            if (triedCreate) return false;
            triedCreate = true;

            UIDocument existing = null;
            foreach (UIDocument d in FindObjectsByType<UIDocument>())
                if (d != document && d.panelSettings != null) { existing = d; break; }
            if (existing == null) { Debug.LogWarning("[Presentation] No UIDocument with PanelSettings found: damage numbers are disabled in this scene."); return false; }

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

        /// <summary>Drops every number and pending aggregation (scene change).</summary>
        public void ClearTransient()
        {
            for (int i = 0; i < pool.Count; i++) if (pool[i].active) Release(pool[i]);
            aggregator.Clear();
            ActiveCount = 0;
            if (document != null) Destroy(document.gameObject);
            overlay = null; document = null; triedCreate = false;
            pool.Clear(); free.Clear();
        }
    }
}
