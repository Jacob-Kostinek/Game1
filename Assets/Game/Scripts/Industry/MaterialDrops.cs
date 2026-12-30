using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Inventory;
using InfinityForge.Maps;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.World;
using UnityEngine;

namespace InfinityForge.Industry
{
    /// <summary>Pure drop logic (no scene access): which materials a kill produces. Chances come from the fixed drop tables; the Material Collection stat multiplies QUANTITY once, never the chance.</summary>
    public static class MaterialDropRoller
    {
        public static void RollKill(int arenaIndex, Classification cls, Func<double> rng, double quantityMultiplier, List<KeyValuePair<string, double>> into)
        {
            into.Clear();
            IReadOnlyList<DropRule> rules = DropTables.Rules;
            for (int i = 0; i < rules.Count; i++)
            {
                DropRule r = rules[i];
                if (arenaIndex < r.minArena || arenaIndex > r.maxArena) continue;
                double chance = DropTables.Chance(r, cls);
                if (chance <= 0d || rng() >= chance) continue;
                double qty = r.minQty + (r.maxQty - r.minQty) * rng();
                qty = Math.Round(qty * (1d + r.qtyPerArena * Math.Max(0, arenaIndex - r.minArena)) * Math.Max(0d, quantityMultiplier), 2);
                if (qty > 0d) into.Add(new KeyValuePair<string, double>(r.materialId, qty));
            }
        }

        /// <summary>Boss rewards: the boss material is guaranteed once per completed encounter. Larger quantity for the first clear.</summary>
        public static bool RollBoss(string bossId, bool firstClear, double quantityMultiplier, out string material, out double qty)
        {
            qty = 0d;
            if (!DropTables.BossDrop(bossId, out material, out double first, out double repeat)) return false;
            qty = Math.Round((firstClear ? first : repeat) * Math.Max(0d, quantityMultiplier), 2);
            return qty > 0d;
        }
    }

    /// <summary>
    /// Ground piles of materials. One pile per material per small area (drops merge), a hard cap of piles per arena, pooled visuals, one minimap marker per pile. Manual collection by
    /// walking over a pile; the loot magnet pulls and automatic collection picks up only once those automations are unlocked and enabled. Piles stay with their arena (like equipment)
    /// while you are away and are lost on quit; leaving an arena asks for confirmation when something valuable is on the ground (see ArenaDirector).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MaterialDrops : MonoBehaviour
    {
        private sealed class Pile { public string id; public double amount; public Vector3 pos; public float expireAt; public GameObject go; public MapMarker marker; public float spin; }

        public const int MaxPilesPerArena = 60;
        public const float MergeRadius = 2.0f, PickupRadius = 1.6f, Lifetime = 600f;

        private static MaterialDrops instance;
        private readonly Dictionary<string, List<Pile>> byArena = new Dictionary<string, List<Pile>>();
        private List<Pile> current = new List<Pile>();
        private string currentArenaId;
        private readonly Stack<GameObject> pool = new Stack<GameObject>();
        private readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        private Transform player;
        private readonly Dictionary<string, double> pendingToast = new Dictionary<string, double>();
        private float toastAt;
        private static System.Random rngStore;

        public static int PileCount { get { return instance != null ? instance.current.Count : 0; } }
        public static double PileTotal { get { double t = 0d; if (instance != null) foreach (Pile p in instance.current) t += p.amount; return t; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoAttach()
        {
            if (FindAnyObjectByType<MaterialDrops>() != null) return;
            var go = new GameObject("MaterialDrops"); go.AddComponent<MaterialDrops>();
        }

        private void Awake() { instance = this; }
        private void OnDestroy() { if (instance == this) instance = null; }

        private static double Rand() { if (rngStore == null) rngStore = new System.Random(); return rngStore.NextDouble(); }

        // ---------------------------------------------------------------------------------- entry points (called by the arena director, once per kill / boss)

        public static void OnKill(ArenaData arena, Classification cls, Vector3 position)
        {
            if (arena == null) return;
            var list = new List<KeyValuePair<string, double>>();
            MaterialDropRoller.RollKill(arena.index, cls, Rand, IndustryContext.Stat(StatId.MaterialCollection), list);
            for (int i = 0; i < list.Count; i++) Spawn(arena.id, list[i].Key, list[i].Value, position);
        }

        public static void OnBoss(ArenaData arena, BossData boss, bool first, Vector3 position)
        {
            if (arena == null || boss == null) return;
            if (MaterialDropRoller.RollBoss(boss.id, first, IndustryContext.Stat(StatId.MaterialCollection), out string mat, out double qty)) Spawn(arena.id, mat, qty, position);
        }

        public static void Spawn(string arenaId, string materialId, double amount, Vector3 position)
        {
            if (instance == null || amount <= 0d || double.IsNaN(amount) || !MaterialCatalog.TryGet(materialId, out _)) return;
            instance.AddPile(arenaId, materialId, amount, position);
        }

        /// <summary>Called when the active arena changes: piles of the old arena are kept for its return and hidden; piles of the new arena are shown again.</summary>
        public static void SetArena(string arenaId) { if (instance != null) instance.SwitchArena(arenaId); }
        public static void ClearAll() { if (instance != null) instance.DestroyAll(); }

        // ---------------------------------------------------------------------------------- piles

        private void AddPile(string arenaId, string id, double amount, Vector3 pos)
        {
            if (currentArenaId == null) SwitchArena(arenaId);
            List<Pile> list = arenaId == currentArenaId ? current : ListFor(arenaId);
            Pile best = null; float bestD = MergeRadius * MergeRadius;
            for (int i = 0; i < list.Count; i++) { if (list[i].id != id) continue; float d = (list[i].pos - pos).sqrMagnitude; if (d <= bestD) { bestD = d; best = list[i]; } }
            if (best != null) { best.amount += amount; best.expireAt = Time.time + Lifetime; return; }
            if (list.Count >= MaxPilesPerArena)
            {
                // at the cap: merge into the nearest pile of the same material
                Pile same = null; float sd = float.MaxValue;
                for (int i = 0; i < list.Count; i++) if (list[i].id == id) { float d = (list[i].pos - pos).sqrMagnitude; if (d < sd) { sd = d; same = list[i]; } }
                if (same != null) { same.amount += amount; return; }
                Pile oldest = list[0]; IndustryRuntime.Materials.Add(oldest.id, oldest.amount, MaterialSource.Drop); RemovePile(list, 0, false);   // practically unreachable (cap 60 with no pile of this material): the oldest pile is banked, never destroyed
            }
            var p = new Pile { id = id, amount = amount, pos = pos, expireAt = Time.time + Lifetime };
            list.Add(p);
            if (list == current) Show(p);
        }

        private List<Pile> ListFor(string arenaId) { if (!byArena.TryGetValue(arenaId, out List<Pile> l)) { l = new List<Pile>(); byArena[arenaId] = l; } return l; }

        private void SwitchArena(string arenaId)
        {
            if (arenaId == currentArenaId && current != null) return;
            if (currentArenaId != null) { foreach (Pile p in current) Hide(p); byArena[currentArenaId] = current; }
            currentArenaId = arenaId; current = ListFor(arenaId);
            foreach (Pile p in current) Show(p);
        }

        private void DestroyAll() { foreach (Pile p in current) Hide(p); current.Clear(); byArena.Clear(); }

        private void RemovePile(List<Pile> list, int index, bool silentLoss)
        {
            Pile p = list[index]; list.RemoveAt(index); if (list == current) Hide(p);
        }

        // ---------------------------------------------------------------------------------- visuals (pooled; presentation only)

        private Material MaterialFor(Color c)
        {
            int key = ((int)(c.r * 255f) << 16) | ((int)(c.g * 255f) << 8) | (int)(c.b * 255f);
            if (materials.TryGetValue(key, out Material m) && m != null) return m;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh); m.color = c; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            materials[key] = m; return m;
        }

        private void Show(Pile p)
        {
            if (p.go != null) return;
            GameObject go;
            if (pool.Count > 0) { go = pool.Pop(); go.SetActive(true); }
            else { go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "MaterialPile"; Collider col = go.GetComponent<Collider>(); if (col != null) Destroy(col); go.transform.SetParent(transform, false); }
            go.GetComponent<MeshFilter>().sharedMesh = MaterialPileMeshes.For(InfinityForge.UI.MaterialIconCatalog.KindOf(p.id));
            MaterialDef d = MaterialCatalog.Get(p.id); Color c = d != null ? d.color : Color.white;
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(c);
            go.transform.position = p.pos + Vector3.up * 0.45f; p.go = go;
            p.marker = MapMarkerRegistry.RegisterPoint(p.pos, MapMarkerKind.Loot, (Color32)c, 0);
            ApplyScale(p);
        }

        private void Hide(Pile p)
        {
            if (p.go != null) { p.go.SetActive(false); pool.Push(p.go); p.go = null; }
            if (p.marker != null) { MapMarkerRegistry.Unregister(p.marker); p.marker = null; }
        }

        private static void ApplyScale(Pile p) { if (p.go != null) p.go.transform.localScale = Vector3.one * Mathf.Clamp(0.3f + 0.08f * Mathf.Log10((float)Math.Max(1d, p.amount) + 1f) * 3f, 0.3f, 0.7f); }

        // ---------------------------------------------------------------------------------- collection

        private void Update()
        {
            if (current.Count == 0) { FlushToast(false); return; }
            if (player == null) { PlayerController pc = FindAnyObjectByType<PlayerController>(); if (pc != null) player = pc.transform; if (player == null) return; }
            Vector3 pp = player.position;
            AutomationState auto = IndustryRuntime.Automation;
            bool magnet = auto.Active("loot_magnet") && (auto.magnetCategories & 1) != 0; float magnetR = (float)FacilityService.MagnetRadius;
            bool collectAuto = auto.Active("auto_collect") && auto.collectMaterials; const float autoR = 3.2f;
            for (int i = current.Count - 1; i >= 0; i--)
            {
                Pile p = current[i];
                if (p.expireAt > 0f && Time.time >= p.expireAt) { RemovePile(current, i, true); continue; }
                Vector3 off = pp - p.pos; off.y = 0f; float d2 = off.sqrMagnitude;
                if (magnet && d2 <= magnetR * magnetR && d2 > 0.0001f) { p.pos += off.normalized * Mathf.Min(Mathf.Sqrt(d2), 9f * Time.deltaTime); off = pp - p.pos; off.y = 0f; d2 = off.sqrMagnitude; if (p.marker != null) { MapMarkerRegistry.Unregister(p.marker); p.marker = null; } }
                if (d2 <= PickupRadius * PickupRadius || (collectAuto && d2 <= autoR * autoR)) { Collect(i, d2 > PickupRadius * PickupRadius); continue; }
                if (p.go != null) { p.spin += 90f * Time.deltaTime; p.go.transform.position = p.pos + Vector3.up * (0.45f + 0.08f * Mathf.Sin(Time.time * 2f + p.pos.x)); p.go.transform.rotation = Quaternion.Euler(0f, p.spin, 0f); }
            }
            FlushToast(false);
        }

        private void Collect(int index, bool automated)
        {
            Pile p = current[index]; current.RemoveAt(index); Hide(p);
            double added = IndustryRuntime.Materials.Add(p.id, p.amount, MaterialSource.Drop);
            if (added <= 0d) return;
            pendingToast.TryGetValue(p.id, out double v); pendingToast[p.id] = v + added;
            InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.MaterialPickup);
            if (!IndustryRuntime.SuppressStatistics)
            {
                IndustryRuntime.AddCount(automated ? "auto_collected" : "manual_collected", added);
                ProgressionRuntime.GrantSkillXp("scavenging", Math.Min(added, 50d) * 0.6d, added);
            }
            IndustryRuntime.RaiseChanged();
        }

        /// <summary>Pickup notifications are aggregated: one toast per second at most, listing every material gathered in that second.</summary>
        private void FlushToast(bool force)
        {
            if (pendingToast.Count == 0 || (!force && Time.unscaledTime < toastAt)) return;
            toastAt = Time.unscaledTime + 1f; var sb = new System.Text.StringBuilder("+"); bool first = true;
            foreach (var kv in pendingToast) { if (!first) sb.Append(", "); first = false; sb.Append(Math.Floor(kv.Value + 0.0001d) > 0d ? Math.Floor(kv.Value + 0.0001d).ToString("0") : kv.Value.ToString("0.#")).Append(' ').Append(MaterialCatalog.NameOf(kv.Key)); }
            pendingToast.Clear(); IndustryRuntime.RaiseToast(sb.ToString());
        }
    }
}
