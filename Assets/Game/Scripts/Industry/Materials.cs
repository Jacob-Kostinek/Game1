using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfinityForge.Industry
{
    public enum MaterialCategory { Raw = 0, Refined, Component, Fragment, Boss, Research }

    /// <summary>Where units came from (lifetime statistics only; never changes a quantity).</summary>
    public enum MaterialSource { Drop = 0, Salvage, Mining, Manufacturing, Crafting, Refund, Reward, Dev }

    /// <summary>One material as data. Nothing in the game refers to a material by anything but its stable id.</summary>
    public sealed class MaterialDef
    {
        public string id, name, description, icon, sources;
        public MaterialCategory category;
        public int tier;                       // 1 = Grasslands early .. 8 = Grasslands end game (future dimensions continue upward)
        public string dimensionId = "grasslands";
        public Color color = Color.white;
    }

    /// <summary>A quantity of one material (recipe input, cost or output).</summary>
    public readonly struct Cost
    {
        public readonly string id; public readonly long amount;
        public Cost(string id, long amount) { this.id = id; this.amount = amount; }
    }

    /// <summary>The material catalog. Built once from tables. A self-test verifies every material has a source and a use.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MaterialCatalog
    {
        private static List<MaterialDef> listStore;
        private static Dictionary<string, MaterialDef> byIdStore;
        public static IReadOnlyList<MaterialDef> All { get { Ensure(); return listStore; } }
        public static bool TryGet(string id, out MaterialDef d) { Ensure(); d = null; return id != null && byIdStore.TryGetValue(id, out d); }
        public static MaterialDef Get(string id) { TryGet(id, out MaterialDef d); return d; }
        public static string NameOf(string id) { MaterialDef d = Get(id); return d != null ? d.name : id; }

        public static readonly string[] FragmentIds = { "fragment_common", "fragment_uncommon", "fragment_rare", "fragment_epic", "fragment_legendary", "fragment_mythic", "fragment_divine" };
        public static string FragmentFor(InfinityForge.Weapons.Rarity r) { return FragmentIds[Mathf.Clamp((int)r, 0, 6)]; }

        private static void Ensure()
        {
            if (listStore != null && byIdStore != null) return;
            listStore = new List<MaterialDef>(); byIdStore = new Dictionary<string, MaterialDef>();
            // raw
            Add("iron_ore", "Iron Ore", MaterialCategory.Raw, 1, "Mined from Iron deposits; rare drop from tougher enemies.", "Mining, enemy drops", 0.62f, 0.45f, 0.38f);
            Add("copper_ore", "Copper Ore", MaterialCategory.Raw, 1, "Mined from Copper deposits.", "Mining", 0.85f, 0.45f, 0.2f);
            Add("coal", "Coal", MaterialCategory.Raw, 1, "Fuel for smelting. Mined from Coal seams.", "Mining", 0.2f, 0.2f, 0.22f);
            Add("wood", "Wood", MaterialCategory.Raw, 1, "Cut from lumber stands.", "Mining (lumber), enemy drops", 0.55f, 0.4f, 0.2f);
            Add("stone", "Stone", MaterialCategory.Raw, 1, "Quarried from stone deposits.", "Mining", 0.55f, 0.55f, 0.55f);
            Add("metal_scrap", "Metal Scrap", MaterialCategory.Raw, 1, "Left over from broken weapons and machines.", "Salvaging, enemy drops", 0.5f, 0.55f, 0.6f);
            Add("monster_essence", "Monster Essence", MaterialCategory.Raw, 2, "Distilled from fallen monsters.", "Enemy drops, salvaging", 0.45f, 0.8f, 0.4f);
            Add("arcane_crystal", "Arcane Crystal", MaterialCategory.Raw, 3, "Humming crystal found in deep deposits.", "Mining, rare enemy drops", 0.55f, 0.4f, 0.95f);
            // refined
            Add("iron_ingot", "Iron Ingot", MaterialCategory.Refined, 1, "Smelted iron.", "Manufacturing (Smelter)", 0.7f, 0.7f, 0.75f);
            Add("copper_ingot", "Copper Ingot", MaterialCategory.Refined, 1, "Smelted copper.", "Manufacturing (Smelter)", 0.9f, 0.55f, 0.3f);
            Add("steel_ingot", "Steel Ingot", MaterialCategory.Refined, 2, "Iron hardened with coal.", "Manufacturing (Smelter)", 0.6f, 0.7f, 0.85f);
            Add("iron_plate", "Iron Plate", MaterialCategory.Refined, 1, "Pressed iron sheet.", "Manufacturing (Press)", 0.65f, 0.65f, 0.7f);
            Add("steel_plate", "Steel Plate", MaterialCategory.Refined, 2, "Pressed steel sheet.", "Manufacturing (Press)", 0.55f, 0.65f, 0.8f);
            Add("copper_wire", "Copper Wire", MaterialCategory.Refined, 1, "Drawn copper wire.", "Manufacturing (Wire Mill)", 0.95f, 0.6f, 0.35f);
            Add("processed_wood", "Processed Wood", MaterialCategory.Refined, 1, "Planed and seasoned timber.", "Manufacturing (Press)", 0.7f, 0.55f, 0.3f);
            Add("refined_essence", "Refined Essence", MaterialCategory.Refined, 3, "Purified monster essence.", "Manufacturing (Refinery)", 0.5f, 0.95f, 0.5f);
            Add("refined_crystal", "Refined Crystal", MaterialCategory.Refined, 4, "Cut and tuned arcane crystal.", "Manufacturing (Refinery)", 0.7f, 0.55f, 1f);
            // components
            Add("mechanical_components", "Mechanical Components", MaterialCategory.Component, 2, "Gears, springs and fittings.", "Manufacturing (Assembler), crafting", 0.7f, 0.7f, 0.7f);
            Add("electrical_components", "Electrical Components", MaterialCategory.Component, 2, "Wired parts for powered devices.", "Manufacturing (Assembler)", 0.95f, 0.7f, 0.35f);
            Add("weapon_components", "Weapon Components", MaterialCategory.Component, 3, "Barrels, triggers and receivers.", "Manufacturing (Assembler)", 0.8f, 0.8f, 0.85f);
            Add("advanced_weapon_components", "Advanced Weapon Components", MaterialCategory.Component, 5, "Precision weapon assemblies.", "Manufacturing (Assembler)", 0.5f, 0.8f, 1f);
            Add("circuit_boards", "Circuit Boards", MaterialCategory.Component, 3, "Printed boards for machines and robots.", "Manufacturing (Assembler)", 0.4f, 0.85f, 0.45f);
            Add("machine_parts", "Machine Parts", MaterialCategory.Component, 3, "Heavy parts for facility machinery.", "Manufacturing (Assembler)", 0.75f, 0.6f, 0.4f);
            Add("precision_components", "Precision Components", MaterialCategory.Component, 5, "Finely machined parts.", "Manufacturing (Assembler)", 0.85f, 0.85f, 0.95f);
            Add("robot_components", "Robot Components", MaterialCategory.Component, 4, "Actuators and controllers for robots.", "Manufacturing (Assembler)", 0.9f, 0.5f, 0.5f);
            Add("research_data", "Research Data", MaterialCategory.Research, 2, "Processed knowledge. The currency of the Research Laboratory.", "Manufacturing (Research Processor)", 0.4f, 0.8f, 1f);
            // fragments
            Color[] fc = { new Color(0.75f, 0.75f, 0.75f), new Color(0.35f, 0.85f, 0.4f), new Color(0.3f, 0.55f, 1f), new Color(0.7f, 0.35f, 0.95f), new Color(1f, 0.65f, 0.15f), new Color(1f, 0.3f, 0.3f), new Color(1f, 0.95f, 0.6f) };
            string[] rn = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
            for (int i = 0; i < 7; i++)
                Add(FragmentIds[i], rn[i] + " Fragment", MaterialCategory.Fragment, 1 + i, "Essence of " + rn[i] + " equipment.", i == 0 ? "Salvaging" : "Salvaging " + rn[i] + " equipment, converting lower fragments", fc[i].r, fc[i].g, fc[i].b);
            // bosses (one per Phase 8 boss)
            Add("swarmer_core", "Swarmer Core", MaterialCategory.Boss, 1, "Dropped by the Swarmer King.", "Boss: Swarmer King", 0.5f, 0.9f, 0.4f);
            Add("broodmother_essence", "Broodmother Essence", MaterialCategory.Boss, 2, "Dropped by the Broodmother.", "Boss: Broodmother", 0.9f, 0.8f, 0.3f);
            Add("sentinel_fragment", "Sentinel Fragment", MaterialCategory.Boss, 3, "Dropped by the Ruin Sentinel.", "Boss: Ruin Sentinel", 0.7f, 0.7f, 0.8f);
            Add("behemoth_core", "Behemoth Core", MaterialCategory.Boss, 4, "Dropped by the Wildwood Behemoth.", "Boss: Wildwood Behemoth", 0.6f, 0.45f, 0.25f);
            Add("ancient_essence", "Ancient Essence", MaterialCategory.Boss, 5, "Dropped by the Ancient Elder.", "Boss: Ancient Elder", 0.6f, 0.85f, 0.7f);
            Add("corrupted_crystal", "Corrupted Crystal", MaterialCategory.Boss, 6, "Dropped by the Corrupted Guardian.", "Boss: Corrupted Guardian", 0.6f, 0.3f, 0.7f);
            Add("colossus_core", "Colossus Core", MaterialCategory.Boss, 7, "Dropped by the Grand Colossus.", "Boss: Grand Colossus", 0.85f, 0.75f, 0.4f);
            Add("heart_of_the_wild", "Heart of the Wild", MaterialCategory.Boss, 8, "Dropped by the Heart of the Wild.", "Boss: Heart of the Wild", 0.4f, 1f, 0.5f);
            // Phase 11: per-dimension raw drops and the refined material made from them in the Refinery
            int dt = 9;
            foreach (string[] m in InfinityForge.World.WorldExpansion.DimMaterials)
            {
                Color dc = InfinityForge.World.WorldCatalog.TryDimension(m[0], out InfinityForge.World.DimensionData dd) ? dd.color : Color.white;
                string dn = dd != null ? dd.name : m[0];
                Add(m[1], m[2], MaterialCategory.Raw, dt, "Dropped by enemies in " + dn + ".", "Enemy drops in " + dn, dc.r, dc.g, dc.b);
                Add(m[3], m[4], MaterialCategory.Raw, dt, "Dropped by tougher enemies in " + dn + ".", "Enemy drops in " + dn, dc.r * 0.8f, dc.g * 0.8f, dc.b * 0.8f);
                Add(m[5], m[6], MaterialCategory.Refined, dt + 1, "Refined from " + m[2] + " and " + m[4] + ". Forged into fragments.", "Manufacturing (Refinery)", Mathf.Min(1f, dc.r * 1.2f), Mathf.Min(1f, dc.g * 1.2f), Mathf.Min(1f, dc.b * 1.2f));
                listStore[listStore.Count - 1].dimensionId = m[0]; listStore[listStore.Count - 2].dimensionId = m[0]; listStore[listStore.Count - 3].dimensionId = m[0];
                dt += 2;
            }
            // Phase 11: one exclusive trophy material per new boss (see WorldExpansion.Trophies)
            foreach (InfinityForge.World.WorldExpansion.Trophy t in InfinityForge.World.WorldExpansion.Trophies())
                Add(t.materialId, t.name, MaterialCategory.Boss, t.tier, "Dropped only by " + t.bossName + ".", "Boss: " + t.bossName, t.color.r, t.color.g, t.color.b);
        }

        private static void Add(string id, string name, MaterialCategory cat, int tier, string desc, string sources, float r, float g, float b)
        {
            var d = new MaterialDef { id = id, name = name, category = cat, tier = tier, description = desc, sources = sources, icon = "material_" + cat.ToString().ToLowerInvariant(), color = new Color(r, g, b) };
            listStore.Add(d); byIdStore[id] = d;
        }
    }

    [Serializable]
    public sealed class SavedMaterial
    {
        public string id;
        public long whole;
        public double fraction;
        public double acquired, consumed;
        public double fromDrops, fromSalvage, fromMining, fromManufacturing, fromCrafting;
    }

    /// <summary>
    /// Material storage, separate from the weapon inventory. Quantity = whole units (long) + a separate fractional remainder, so slow machines never lose
    /// partial units and large totals stay exact. Nothing can go negative. There is no global cap. Spending is whole units only and atomic across a list.
    /// </summary>
    public sealed class MaterialStore
    {
        public sealed class Entry
        {
            public long whole; public double fraction;
            public double acquired, consumed;
            public double[] bySource = new double[8];
        }

        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        private Dictionary<string, SavedMaterial> unknown = new Dictionary<string, SavedMaterial>();
        public event Action Changed;
        public event Action<string, double, MaterialSource> Gained;

        public const long MaxWhole = long.MaxValue / 4L;

        public Entry Peek(string id) { entries.TryGetValue(id ?? "", out Entry e); return e; }
        public long Get(string id) { Entry e = Peek(id); return e != null ? e.whole : 0L; }
        public double GetExact(string id) { Entry e = Peek(id); return e != null ? e.whole + e.fraction : 0d; }
        public double Acquired(string id) { Entry e = Peek(id); return e != null ? e.acquired : 0d; }
        public double Consumed(string id) { Entry e = Peek(id); return e != null ? e.consumed : 0d; }
        public IEnumerable<KeyValuePair<string, Entry>> Entries { get { return entries; } }

        /// <summary>Adds a (possibly fractional) amount. Returns the amount really added (0 for invalid input).</summary>
        public double Add(string id, double amount, MaterialSource source, bool raiseEvents = true)
        {
            if (string.IsNullOrEmpty(id) || double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0d) return 0d;
            if (!entries.TryGetValue(id, out Entry e)) { e = new Entry(); entries[id] = e; }
            double whole = Math.Floor(amount);
            double frac = e.fraction + (amount - whole);
            if (frac >= 1d) { whole += 1d; frac -= 1d; }
            if (whole > MaxWhole - e.whole) { whole = MaxWhole - e.whole; frac = 0d; }
            e.whole += (long)whole; e.fraction = frac;
            e.acquired += amount; e.bySource[(int)source] += amount;
            if (raiseEvents) { Gained?.Invoke(id, amount, source); Changed?.Invoke(); }
            return amount;
        }

        public bool CanAfford(string id, long amount) { return amount <= 0L || Get(id) >= amount; }

        public bool CanAfford(IList<Cost> costs, long multiplier = 1L)
        {
            if (costs == null) return true;
            if (multiplier < 1L) return false;
            for (int i = 0; i < costs.Count; i++)
            {
                if (costs[i].amount <= 0L) continue;
                if (costs[i].amount > MaxWhole / multiplier) return false;
                if (Get(costs[i].id) < costs[i].amount * multiplier) return false;
            }
            return true;
        }

        /// <summary>Atomic: nothing is taken unless every cost can be paid.</summary>
        public bool TrySpend(IList<Cost> costs, long multiplier = 1L, bool raiseEvents = true)
        {
            if (!CanAfford(costs, multiplier)) return false;
            if (costs != null)
                for (int i = 0; i < costs.Count; i++)
                {
                    if (costs[i].amount <= 0L) continue;
                    Entry e = entries[costs[i].id]; long n = costs[i].amount * multiplier;
                    e.whole -= n; e.consumed += n;
                }
            if (raiseEvents) Changed?.Invoke();
            return true;
        }

        public bool TrySpend(string id, long amount) { return TrySpend(new[] { new Cost(id, amount) }, 1L); }

        /// <summary>Largest multiple of the costs that can be paid (for "max" buttons). Zero when a cost is missing.</summary>
        public long MaxAffordable(IList<Cost> costs, long hardCap = 1000000L)
        {
            long best = hardCap;
            if (costs != null)
                for (int i = 0; i < costs.Count; i++)
                    if (costs[i].amount > 0L) best = Math.Min(best, Get(costs[i].id) / costs[i].amount);
            return Math.Max(0L, best);
        }

        public void RaiseChanged() { Changed?.Invoke(); }
        public void Clear() { entries.Clear(); unknown.Clear(); Changed?.Invoke(); }

        public List<SavedMaterial> Export()
        {
            var list = new List<SavedMaterial>();
            foreach (var kv in entries)
                list.Add(new SavedMaterial { id = kv.Key, whole = kv.Value.whole, fraction = kv.Value.fraction, acquired = kv.Value.acquired, consumed = kv.Value.consumed,
                    fromDrops = kv.Value.bySource[0], fromSalvage = kv.Value.bySource[1], fromMining = kv.Value.bySource[2], fromManufacturing = kv.Value.bySource[3], fromCrafting = kv.Value.bySource[4] });
            foreach (var kv in unknown) list.Add(kv.Value);
            return list;
        }

        public void Import(List<SavedMaterial> list)
        {
            entries.Clear(); unknown.Clear();
            if (list == null) { Changed?.Invoke(); return; }
            for (int i = 0; i < list.Count; i++)
            {
                SavedMaterial s = list[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                if (!MaterialCatalog.TryGet(s.id, out _)) { unknown[s.id] = s; continue; }   // unknown ids are kept and written back untouched
                var e = new Entry { whole = Math.Max(0L, Math.Min(MaxWhole, s.whole)), fraction = (double.IsNaN(s.fraction) || s.fraction < 0d || s.fraction >= 1d) ? 0d : s.fraction,
                    acquired = Sane(s.acquired), consumed = Sane(s.consumed) };
                e.bySource[0] = Sane(s.fromDrops); e.bySource[1] = Sane(s.fromSalvage); e.bySource[2] = Sane(s.fromMining); e.bySource[3] = Sane(s.fromManufacturing); e.bySource[4] = Sane(s.fromCrafting);
                entries[s.id] = e;
            }
            Changed?.Invoke();
        }

        private static double Sane(double v) { return double.IsNaN(v) || double.IsInfinity(v) || v < 0d ? 0d : v; }
    }
}
