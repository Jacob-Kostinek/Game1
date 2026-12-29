using System.Collections.Generic;
using InfinityForge.Core;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>
    /// How one rarity looks on the ground (V2.6). Higher rarities add MORE THAN COLOUR: a taller and wider light beam, more and larger ground
    /// rings, orbiting crystal shards, rising embers and a pulse. The colour itself always comes from the existing rarity tier colour.
    /// </summary>
    public struct LootStyle
    {
        public float beamHeight, beamWidth, beamAlpha;
        public int rings;
        public float ringRadius, ringAlpha;
        public int shards;
        public float shardSize, shardOrbit, shardSpeed;
        public float embersPerSecond;
        public float pulse;          // 0..1 strength of the slow size pulse
        public bool halo;            // big faint ground glow

        /// <summary>Order = the Rarity enum: Common, Uncommon, Rare, Epic, Legendary, Mythic, Divine.</summary>
        public static readonly LootStyle[] ByRarity =
        {
            // Common: just a subtle dim ring, so piles of ordinary loot do not clutter the arena
            new LootStyle { beamHeight = 0f,  beamWidth = 0f,    beamAlpha = 0f,    rings = 1, ringRadius = 0.55f, ringAlpha = 0.22f, shards = 0, embersPerSecond = 0f },
            new LootStyle { beamHeight = 1.4f, beamWidth = 0.10f, beamAlpha = 0.28f, rings = 1, ringRadius = 0.65f, ringAlpha = 0.40f, shards = 0, embersPerSecond = 0f },
            new LootStyle { beamHeight = 2.6f, beamWidth = 0.14f, beamAlpha = 0.38f, rings = 1, ringRadius = 0.75f, ringAlpha = 0.55f, shards = 0, embersPerSecond = 1.5f },
            new LootStyle { beamHeight = 4.2f, beamWidth = 0.18f, beamAlpha = 0.48f, rings = 2, ringRadius = 0.85f, ringAlpha = 0.65f, shards = 2, shardSize = 0.22f, shardOrbit = 0.7f, shardSpeed = 70f, embersPerSecond = 3f },
            new LootStyle { beamHeight = 6.5f, beamWidth = 0.24f, beamAlpha = 0.58f, rings = 2, ringRadius = 1.0f, ringAlpha = 0.75f, shards = 3, shardSize = 0.28f, shardOrbit = 0.8f, shardSpeed = 90f, embersPerSecond = 5f, pulse = 0.15f },
            new LootStyle { beamHeight = 9.5f, beamWidth = 0.30f, beamAlpha = 0.68f, rings = 3, ringRadius = 1.15f, ringAlpha = 0.8f, shards = 4, shardSize = 0.32f, shardOrbit = 0.9f, shardSpeed = 110f, embersPerSecond = 8f, pulse = 0.25f, halo = true },
            new LootStyle { beamHeight = 14f, beamWidth = 0.40f, beamAlpha = 0.78f, rings = 3, ringRadius = 1.35f, ringAlpha = 0.9f, shards = 6, shardSize = 0.36f, shardOrbit = 1.0f, shardSpeed = 130f, embersPerSecond = 12f, pulse = 0.35f, halo = true }
        };

        public static LootStyle For(Rarity r)
        {
            int i = (int)r;
            if (i < 0) i = 0;
            if (i >= ByRarity.Length) i = ByRarity.Length - 1;
            return ByRarity[i];
        }
    }

    /// <summary>
    /// Put on a loot pickup (by LootSpawner). It asks the <see cref="LootVisuals"/> manager for a pooled effect object and gives it back when the
    /// pickup is collected, expires or the scene ends. It never touches the pickup's gameplay data.
    /// </summary>
    public sealed class LootVisual : MonoBehaviour
    {
        public Rarity Rarity { get; private set; }
        public Color Color { get; private set; }
        [System.NonSerialized] public LootVisuals.Active Handle;

        private bool configured;

        public static void Attach(GameObject pickup, Rarity rarity, Color color)
        {
            if (pickup == null) return;
            var v = pickup.GetComponent<LootVisual>();
            if (v == null) v = pickup.AddComponent<LootVisual>();   // OnEnable runs here, before the fields below are set: it skips (not configured yet)
            v.Rarity = rarity;
            v.Color = color;
            v.configured = true;
            if (LootVisuals.Instance != null) LootVisuals.Instance.Register(v);
        }

        private void OnEnable() { if (configured && LootVisuals.Instance != null) LootVisuals.Instance.Register(this); }
        private void OnDisable() { if (LootVisuals.Instance != null) LootVisuals.Instance.Unregister(this); }
    }

    /// <summary>
    /// Pooled loot effect objects (V2.6). Each is one GameObject with a beam, up to three rings, a halo and up to six shards, re-styled when it is
    /// handed out. A hard cap protects against huge piles: when full, a higher rarity replaces the lowest active one, otherwise the new pickup simply
    /// has no extra effect (its cube is still there). Far-away visuals are hidden, embers are emitted through the shared effects service.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LootVisuals : MonoBehaviour
    {
        public static LootVisuals Instance { get; private set; }

        public sealed class Active
        {
            public LootVisual owner;
            public FxObject fx;
            public Rarity rarity;
            public Color color;
            public Vector3 position;
            public float ageOffset, emberTimer;
        }

        public sealed class FxObject
        {
            public GameObject root;
            public Transform beam, halo;
            public Transform[] rings = new Transform[3];
            public Transform[] shards = new Transform[6];
            public MeshFilter beamFilter, haloFilter;
            public MeshFilter[] ringFilters = new MeshFilter[3];
            public MeshFilter[] shardFilters = new MeshFilter[6];
        }

        private EffectLimits limits;
        private readonly List<Active> actives = new List<Active>();
        private readonly Stack<FxObject> free = new Stack<FxObject>();
        private int created;
        private Camera cam;
        private float clock;

        public int ActiveCount { get { return actives.Count; } }
        public int PooledCount { get { return free.Count; } }
        public int Capacity { get { return limits != null ? limits.maxLootVisuals : 0; } }
        public int Recycled { get; private set; }
        public int Skipped { get; private set; }

        public void Initialize(PresentationLibrary lib)
        {
            Instance = this;
            limits = lib.limits ?? new EffectLimits();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Register(LootVisual v)
        {
            if (limits == null || v == null || v.Handle != null) return;
            if (actives.Count >= limits.maxLootVisuals)
            {
                Active lowest = null;
                for (int i = 0; i < actives.Count; i++) if (lowest == null || actives[i].rarity < lowest.rarity) lowest = actives[i];
                if (lowest == null || lowest.rarity >= v.Rarity) { Skipped++; return; }
                Detach(lowest);
                Recycled++;
            }

            var a = new Active { owner = v, rarity = v.Rarity, color = v.Color, position = new Vector3(v.transform.position.x, 0f, v.transform.position.z), ageOffset = Random.Range(0f, 10f) };
            a.fx = free.Count > 0 ? free.Pop() : CreateFx();
            if (a.fx == null) { Skipped++; return; }
            Style(a);
            a.fx.root.transform.position = a.position;
            v.Handle = a;
            actives.Add(a);
        }

        public void Unregister(LootVisual v)
        {
            if (v == null || v.Handle == null) return;
            Active a = v.Handle;
            v.Handle = null;
            if (actives.Remove(a)) Return(a.fx);
        }

        private void Detach(Active a)
        {
            actives.Remove(a);
            if (a.owner != null) a.owner.Handle = null;
            Return(a.fx);
        }

        private void Return(FxObject fx)
        {
            if (fx == null || fx.root == null) return;
            fx.root.SetActive(false);
            free.Push(fx);
        }

        public void ClearTransient()
        {
            for (int i = actives.Count - 1; i >= 0; i--) Detach(actives[i]);
        }

        // ---------------------------------------------------------------- building

        private FxObject CreateFx()
        {
            var fx = new FxObject();
            fx.root = new GameObject("Fx_Loot");
            fx.root.transform.SetParent(transform, false);
            Material mat = FxMaterials.Plain;
            fx.beam = Part(fx.root.transform, "Beam", mat, out fx.beamFilter);
            fx.halo = Part(fx.root.transform, "Halo", mat, out fx.haloFilter);
            for (int i = 0; i < fx.rings.Length; i++) fx.rings[i] = Part(fx.root.transform, "Ring" + i, mat, out fx.ringFilters[i]);
            for (int i = 0; i < fx.shards.Length; i++) fx.shards[i] = Part(fx.root.transform, "Shard" + i, mat, out fx.shardFilters[i]);
            created++;
            return fx;
        }

        private static Transform Part(Transform parent, string name, Material mat, out MeshFilter filter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            filter = go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private void Style(Active a)
        {
            LootStyle s = LootStyle.For(a.rarity);
            FxObject fx = a.fx;
            float inten = VisualPreferencesStore.Current.lootEffectIntensity;
            Color c = a.color;

            bool beam = s.beamHeight > 0f && inten > 0.05f;
            fx.beam.gameObject.SetActive(beam);
            if (beam)
            {
                fx.beamFilter.sharedMesh = FxMaterials.Beam(new Color(c.r, c.g, c.b, s.beamAlpha * Mathf.Lerp(0.4f, 1f, inten)));
                fx.beam.localScale = new Vector3(s.beamWidth, s.beamHeight, s.beamWidth);
                fx.beam.localPosition = new Vector3(0f, 0.05f, 0f);
            }

            fx.halo.gameObject.SetActive(s.halo && inten > 0.05f);
            if (s.halo)
            {
                fx.haloFilter.sharedMesh = FxMaterials.Ring(new Color(c.r, c.g, c.b, 0.35f * inten), 0.05f);
                fx.halo.localScale = new Vector3(s.ringRadius * 3.2f, 1f, s.ringRadius * 3.2f);
                fx.halo.localPosition = new Vector3(0f, 0.03f, 0f);
            }

            for (int i = 0; i < fx.rings.Length; i++)
            {
                bool on = i < s.rings && (inten > 0.05f || i == 0);
                fx.rings[i].gameObject.SetActive(on);
                if (!on) continue;
                float radius = s.ringRadius * (1f + i * 0.4f);
                float thin = Mathf.Lerp(0.82f, 0.9f, i / 2f);
                fx.ringFilters[i].sharedMesh = FxMaterials.Ring(new Color(c.r, c.g, c.b, s.ringAlpha * Mathf.Lerp(0.5f, 1f, inten) * (1f - i * 0.2f)), thin);
                fx.rings[i].localScale = new Vector3(radius * 2f, 1f, radius * 2f);
                fx.rings[i].localPosition = new Vector3(0f, 0.05f + i * 0.01f, 0f);
            }

            for (int i = 0; i < fx.shards.Length; i++)
            {
                bool on = i < s.shards && inten > 0.05f;
                fx.shards[i].gameObject.SetActive(on);
                if (!on) continue;
                fx.shardFilters[i].sharedMesh = FxMaterials.Shard(new Color(Mathf.Min(1f, c.r * 1.15f), Mathf.Min(1f, c.g * 1.15f), Mathf.Min(1f, c.b * 1.15f), 0.9f));
                fx.shards[i].localScale = Vector3.one * s.shardSize;
            }
            fx.root.SetActive(true);
        }

        // ---------------------------------------------------------------- per-frame animation

        private void Update()
        {
            if (limits == null || actives.Count == 0) return;
            bool paused = CombatPause.IsPaused;
            float dt = paused ? 0f : Time.deltaTime;
            clock += dt;

            VisualPreferences p = VisualPreferencesStore.Current;
            bool still = p.reducedMotion;           // Reduced Motion: no spinning, orbiting or pulsing
            bool noPulse = p.reducedMotion || p.reducedFlashes;
            float inten = p.lootEffectIntensity;
            Camera c = cam != null ? cam : (cam = Camera.main);
            EffectsService fxService = EffectsService.Instance;

            for (int i = actives.Count - 1; i >= 0; i--)
            {
                Active a = actives[i];
                if (a.owner == null) { Detach(a); continue; }
                FxObject fx = a.fx;

                bool near = true;
                if (c != null) near = (a.position - c.transform.position).sqrMagnitude < limits.cullDistance * limits.cullDistance;
                if (fx.root.activeSelf != near) fx.root.SetActive(near);
                if (!near) continue;

                LootStyle s = LootStyle.For(a.rarity);
                float t = clock + a.ageOffset;
                float pulse = (noPulse || s.pulse <= 0f) ? 1f : 1f + Mathf.Sin(t * 2.2f) * s.pulse * 0.25f;

                if (fx.beam.gameObject.activeSelf)
                {
                    float w = s.beamWidth * (noPulse ? 1f : 1f + Mathf.Sin(t * 1.7f) * s.pulse * 0.4f);
                    fx.beam.localScale = new Vector3(w, s.beamHeight, w);
                }
                for (int r = 0; r < fx.rings.Length; r++)
                {
                    if (!fx.rings[r].gameObject.activeSelf) continue;
                    float radius = s.ringRadius * (1f + r * 0.4f) * pulse * (r == 0 ? 1f : 1f + Mathf.Sin(t * 1.3f + r) * (noPulse ? 0f : 0.05f));
                    fx.rings[r].localScale = new Vector3(radius * 2f, 1f, radius * 2f);
                }
                for (int k = 0; k < fx.shards.Length; k++)
                {
                    if (!fx.shards[k].gameObject.activeSelf) continue;
                    float ang = (still ? 0f : t * s.shardSpeed) + k * (360f / Mathf.Max(1, s.shards));
                    float rad = ang * Mathf.Deg2Rad;
                    float bob = still ? 0f : Mathf.Sin(t * 2f + k) * 0.08f;
                    fx.shards[k].localPosition = new Vector3(Mathf.Cos(rad) * s.shardOrbit, 0.7f + bob + k * 0.04f, Mathf.Sin(rad) * s.shardOrbit);
                    fx.shards[k].localRotation = Quaternion.Euler(0f, still ? 0f : ang * 2f, 12f);
                }

                if (!paused && fxService != null && s.embersPerSecond > 0f && inten > 0.05f)
                {
                    a.emberTimer += dt * s.embersPerSecond * inten;
                    if (a.emberTimer >= 1f)
                    {
                        a.emberTimer -= 1f;
                        Vector2 disc = Random.insideUnitCircle * s.ringRadius * 0.6f;
                        fxService.PlayEmber(a.position + new Vector3(disc.x, 0.2f, disc.y), a.color, 0.09f, inten);
                    }
                }
            }
        }
    }
}
