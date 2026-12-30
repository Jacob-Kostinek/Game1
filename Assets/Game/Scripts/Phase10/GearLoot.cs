using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Extended
{
    /// <summary>
    /// Gear drops. The overall equipment drop chance is NOT changed: when the existing roll succeeds, a configurable category weight decides whether the
    /// drop is a weapon or a piece of gear (so adding categories never multiplies the total drop rate). Then type, set, rarity, level and roll are separate steps.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class GearLoot
    {
        /// <summary>Category weights (provisional): weapon / armour / accessory.</summary>
        public const double WeaponWeight = 55d, ArmorWeight = 33d, AccessoryWeight = 12d;
        /// <summary>Chance that a gear drop is a set piece (otherwise Standard armour). Accessories are never set pieces.</summary>
        public const double SetPieceChance = 0.45d;
        private static double[] baseRarityWeights;
        public static double[] BaseRarityWeights { get { return baseRarityWeights ?? (baseRarityWeights = new[] { 600d, 250d, 100d, 35d, 10d, 2.5d, 0.5d }); } }

        public static int ArenaIndex;           // set by the arena director before it rolls a kill/boss drop
        private static bool divertedFlag;
        private static IRandomSource rngStore;
        private static IRandomSource Rng { get { return rngStore ?? (rngStore = new SystemRandomSource()); } }
        public static void SetRandom(IRandomSource r) { rngStore = r; }

        public static bool ConsumeDivertFlag() { bool f = divertedFlag; divertedFlag = false; return f; }

        /// <summary>Called by the loot spawner after its drop roll succeeded. Returns true when this drop became a gear drop (so no weapon is created).</summary>
        public static bool TryDivert(UnityEngine.Vector3 position, int itemLevel, double rarityBonus, Loot.LootSpawner spawner)
        {
            double total = WeaponWeight + ArmorWeight + AccessoryWeight;
            if (total <= 0d || Rng.NextDouble() * total < WeaponWeight) return false;
            GearInstance g = Roll(Rng.NextDouble() * (ArmorWeight + AccessoryWeight) < ArmorWeight, ArenaIndex, itemLevel, rarityBonus);
            if (g == null) return false;
            GearPickup.Create(g, position, spawner);
            divertedFlag = true;
            return true;
        }

        public static GearInstance Roll(bool armor, int arenaIndex, int itemLevel, double rarityBonus)
        {
            var pool = new List<GearDef>();
            foreach (GearDef d in GearCatalog.All)
            {
                if (GearCatalog.IsArmor(d.type) != armor) continue;
                if (arenaIndex < d.minArena || arenaIndex > d.maxArena) continue;
                pool.Add(d);
            }
            if (pool.Count == 0) return null;
            GearDef pick;
            if (armor)
            {
                bool wantSet = Rng.NextDouble() < SetPieceChance;
                var filtered = pool.FindAll(d => wantSet ? d.setId != null : d.setId == null);
                if (filtered.Count == 0) filtered = pool;
                pick = filtered[Math.Min(filtered.Count - 1, (int)(Rng.NextDouble() * filtered.Count))];
            }
            else pick = pool[Math.Min(pool.Count - 1, (int)(Rng.NextDouble() * pool.Count))];
            return GearGenerator.GenerateRandom(pick, PickRarity(rarityBonus), Math.Max(1, itemLevel), Rng);
        }

        public static Weapons.Rarity PickRarity(double bonus)
        {
            double b = Math.Max(0d, bonus), total = 0d;
            var w = new double[7];
            for (int i = 0; i < 7; i++) { w[i] = BaseRarityWeights[i] * Math.Pow(1d + b, i); total += w[i]; }
            double r = Rng.NextDouble() * total;
            for (int i = 0; i < 7; i++) { r -= w[i]; if (r < 0d) return (Weapons.Rarity)i; }
            return Weapons.Rarity.Common;
        }
    }

    /// <summary>A gear item lying on the ground. Collected by walking over it (or by Auto Collection's magnet). Not persisted: it expires like any pickup if left behind.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class GearPickup : MonoBehaviour
    {
        public static readonly List<GearPickup> All = new List<GearPickup>();
        public GearInstance Gear { get; private set; }
        private float radius = 1.5f, expireAt; private Transform player; private float nextNotice;

        public static GearPickup Create(GearInstance g, Vector3 position, Loot.LootSpawner spawner)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Gear Pickup " + g.DisplayName;
            go.transform.position = new Vector3(position.x + UnityEngine.Random.Range(-0.5f, 0.5f), 0.55f, position.z + UnityEngine.Random.Range(-0.5f, 0.5f));
            go.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            go.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            Collider c = go.GetComponent<Collider>(); if (c != null) Destroy(c);
            Color color = ExtendedUi.RarityColor(g.Rarity);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                if (spawner != null && spawner.PickupMaterial != null) r.sharedMaterial = spawner.PickupMaterial;
                var block = new MaterialPropertyBlock(); r.GetPropertyBlock(block); block.SetColor("_BaseColor", color); block.SetColor("_Color", color); r.SetPropertyBlock(block);
            }
            GearPickup p = go.AddComponent<GearPickup>();
            p.Gear = g; p.expireAt = Time.time + 600f;
            if (spawner != null) p.radius = spawner.PickupRadius;
            Presentation.PresentationEvents.RaiseLootDropped(new Presentation.LootEvent { position = go.transform.position, rarity = g.Rarity, color = color });
            return p;
        }

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Update()
        {
            if (Gear == null) return;
            if (Time.time >= expireAt) { Destroy(gameObject); return; }
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            if (player == null) { PlayerInventory pi = FindAnyObjectByType<PlayerInventory>(); if (pi == null) return; player = pi.transform; }
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude <= radius * radius) TryCollect();
        }

        public bool TryCollect()
        {
            GearStore store = ExtendedRuntime.Gear;
            if (Gear != null && store.TryAdd(Gear))
            {
                ExtendedRuntime.OnGearFound(Gear);
                Gear = null; Destroy(gameObject); return true;
            }
            if (Time.time >= nextNotice) { nextNotice = Time.time + 4f; Presentation.PresentationEvents.RaiseInventoryFull(new Presentation.LootEvent { position = transform.position, rarity = Gear.Rarity, color = ExtendedUi.RarityColor(Gear.Rarity) }); }
            return false;
        }
    }
}
