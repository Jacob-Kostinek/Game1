using System;
using System.Collections.Generic;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;

namespace InfinityForge.Extended
{
    /// <summary>
    /// Phase 10 hub: owns the new progression stores (gear, pets, mastery, collections, achievements, consumables, shop, endgame, titles), the lifetime counters
    /// that have no existing source, and the metric lookup used by achievements. Stores are created lazily (no domain reload safe). Every bonus these systems
    /// give goes through the stat engine as an IBonusProvider registered by ProgressionRuntime.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ExtendedRuntime
    {
        private static GearStore gearStore; private static PetState petStore; private static MasteryState masteryStore; private static CollectionState collectionStore;
        private static AchievementState achievementStore; private static ConsumableState consumableStore; private static ShopState shopStore; private static EndgameState endgameStore; private static TitleState titleStore;
        private static Dictionary<string, double> lifetimeStore, sessionStore;
        private static PlayerInventory inventoryRef; private static PlayerEquipment equipmentRef; private static WeaponCatalog catalogRef;
        private static bool dirty; private static float sessionStartRealtime;
        private static bool suppressRewards;
        public static string SessionStartedAt;

        public static GearStore Gear { get { return gearStore ?? (gearStore = new GearStore()); } }
        public static PetState Pets { get { return petStore ?? (petStore = new PetState()); } }
        public static MasteryState Mastery { get { return masteryStore ?? (masteryStore = new MasteryState()); } }
        public static CollectionState Collections { get { return collectionStore ?? (collectionStore = new CollectionState()); } }
        public static AchievementState Achievements { get { return achievementStore ?? (achievementStore = new AchievementState()); } }
        public static ConsumableState Consumables { get { return consumableStore ?? (consumableStore = new ConsumableState()); } }
        public static ShopState Shop { get { return shopStore ?? (shopStore = new ShopState()); } }
        public static EndgameState Endgame { get { return endgameStore ?? (endgameStore = new EndgameState()); } }
        public static TitleState Titles { get { if (titleStore == null) { titleStore = new TitleState(); DefineTitles(titleStore); } return titleStore; } }
        public static Dictionary<string, double> Lifetime { get { return lifetimeStore ?? (lifetimeStore = new Dictionary<string, double>()); } }
        public static Dictionary<string, double> Session { get { return sessionStore ?? (sessionStore = new Dictionary<string, double>()); } }

        public static PlayerInventory Inventory { get { return inventoryRef; } }
        public static PlayerEquipment Equipment { get { return equipmentRef; } }
        public static WeaponCatalog WeaponCatalog { get { return catalogRef; } }
        public static bool Bound { get { return inventoryRef != null && equipmentRef != null; } }
        public static bool Dirty { get { return dirty; } }
        public static void MarkDirty() { dirty = true; }
        public static void ClearDirty() { dirty = false; }
        public static bool RewardsSuppressed { get { return suppressRewards; } set { suppressRewards = value; } }

        /// <summary>Registers the stat providers. Called once by ProgressionRuntime.Ensure().</summary>
        public static void RegisterProviders(StatEngine stats)
        {
            stats.AddProvider(Gear); stats.AddProvider(new PetProvider()); stats.AddProvider(Mastery); stats.AddProvider(Collections);
            stats.AddProvider(Achievements); stats.AddProvider(new ConsumableProvider()); stats.AddProvider(Endgame);
        }
        private sealed class PetProvider : IBonusProvider { public void Collect(List<StatBonus> into) { if (!ChallengeRuntime.BlocksPets) Pets.Collect(into); } }
        private sealed class ConsumableProvider : IBonusProvider { public void Collect(List<StatBonus> into) { Consumables.Collect(into); } }

        public static void Bind(PlayerInventory inv, PlayerEquipment eq, Wallet wallet)
        {
            walletStore = wallet != null ? wallet : walletStore;
            if (inv != null && inv == inventoryRef && eq == equipmentRef) return;      // already bound to these scene objects
            inventoryRef = inv; equipmentRef = eq; catalogRef = inv != null ? inv.Catalog : null;
            if (inv != null) { Gear.Bind(inv.Inventory, inv.Locks); Shop.BaseCapacity = inv.Inventory.Capacity - Shop.Expansions * ShopState.ExpansionSlots; if (Shop.BaseCapacity < 1) Shop.BaseCapacity = inv.Inventory.Capacity; Shop.ApplyCapacity(); }
            sessionStartRealtime = Time.realtimeSinceStartup; SessionStartedAt = DateTime.Now.ToString("HH:mm");
            Session.Clear();
        }
        private static Wallet walletStore;

        public static int SkillLevel(string id)
        {
            return SkillCatalog.TryGet(id, out SkillDefinition d) ? ProgressionRuntime.Skills.Level(d) : 1;
        }

        // ---------------------------------------------------------------------------------------------------------- money helpers
        public static double Balance { get { return walletStore != null ? walletStore.Balance : 0d; } }
        public static bool TrySpendMoney(double amount) { if (walletStore == null || !walletStore.CanAfford(amount)) return false; walletStore.Add(-amount); return true; }
        public static void PayMoney(double amount) { if (walletStore != null && amount > 0d) walletStore.Add(amount); }
        public static void RefundMoney(double amount) { PayMoney(amount); }

        // ---------------------------------------------------------------------------------------------------------- counters
        public static void Add(string key, double amount)
        {
            if (amount <= 0d || double.IsNaN(amount)) return;
            Lifetime.TryGetValue(key, out double l); Lifetime[key] = l + amount;
            Session.TryGetValue(key, out double s); Session[key] = s + amount;
            dirty = true;
        }
        public static void Max(string key, double value) { Lifetime.TryGetValue(key, out double l); if (value > l) { Lifetime[key] = value; dirty = true; } Session.TryGetValue(key, out double s); if (value > s) Session[key] = value; }
        public static double Counter(string key) { return Lifetime.TryGetValue(key, out double v) ? v : 0d; }
        public static double SessionCounter(string key) { return Session.TryGetValue(key, out double v) ? v : 0d; }
        public static double SessionSeconds { get { return Time.realtimeSinceStartup - sessionStartRealtime; } }

        // ---------------------------------------------------------------------------------------------------------- metrics (achievements / endgame)
        public static double Metric(string key)
        {
            if (key.StartsWith("ind:")) return InfinityForge.Industry.IndustryRuntime.Count(key.Substring(4));
            if (key.StartsWith("arena_kills:")) return WorldRuntime.TotalKills(key.Substring(12));
            if (key.StartsWith("boss:")) return WorldRuntime.IsBossDefeated(key.Substring(5)) ? 1d : 0d;
            switch (key)
            {
                case "kills_total": return WorldTotals(-1);
                case "kills_elite": return WorldTotals(1);
                case "kills_rare": return WorldTotals(2);
                case "kills_miniboss": return WorldTotals(3);
                case "bosses_defeated": { int n = 0; foreach (BossData b in BossCatalog.All) if (WorldRuntime.IsBossDefeated(b.id)) n++; return n; }
                case "boss_clears_total": { double n = 0; foreach (BossData b in BossCatalog.All) n += WorldRuntime.BossState(b.id).completions; return n; }
                case "dmg_dealt": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t += WorldRuntime.Progress(a.id).stats.damageDealt; return t; }
                case "damage_taken": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t += WorldRuntime.Progress(a.id).stats.damageTaken; return t; }
                case "highest_hit": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t = Math.Max(t, WorldRuntime.Progress(a.id).stats.highestHit); return t; }
                case "deaths": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t += WorldRuntime.Progress(a.id).stats.deaths; return t; }
                case "money_earned": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t += WorldRuntime.Progress(a.id).stats.money; return t; }
                case "active_hours": { double t = 0; foreach (ArenaData a in WorldCatalog.Arenas) t += WorldRuntime.Progress(a.id).stats.activeSeconds; return t / 3600d; }
                case "arenas_unlocked": { int n = 0; foreach (ArenaData a in WorldCatalog.Arenas) if (WorldRuntime.IsUnlocked(a.id)) n++; return n; }
                case "arena_mastery_total": { int n = 0; foreach (ArenaData a in WorldCatalog.Arenas) n += WorldRuntime.MasteryLevel(a.id); return n; }
                case "character_level": return ProgressionRuntime.CharacterLevelValue;
                case "skill_levels_total": { int n = 0; foreach (SkillDefinition d in SkillCatalog.All) if (d.Active) n += ProgressionRuntime.Skills.Level(d); return n; }
                case "skills_at_10": return SkillsAtLeast(10);
                case "skills_at_50": return SkillsAtLeast(50);
                case "money_held": return Balance;
                case "equipped_slots": return EquippedSlotCount();
                case "set_pieces_max": { int m = 0; foreach (GearSetDef s in GearCatalog.Sets) m = Math.Max(m, Gear.SetPieces(s.id)); return m; }
                case "sets_complete": { int n = 0; foreach (GearSetDef s in GearCatalog.Sets) if (Collections.Has("set:" + s.id)) n++; return n; }
                case "gear_rank_max": { int m = 0; foreach (GearInstance g in Gear.Items) m = Math.Max(m, g.EnhancementRank); for (int i = 2; i < 10; i++) { GearInstance e = Gear.Equipped((GearSlot)i); if (e != null) m = Math.Max(m, e.EnhancementRank); } return Math.Max(m, Counter("gear_rank_best")); }
                case "pets_owned": return Pets.Pets.Count;
                case "pet_level_max": { int m = 0; foreach (PetInstance p in Pets.Pets) m = Math.Max(m, p.level); return m; }
                case "pet_evolutions": { int n = 0; foreach (PetInstance p in Pets.Pets) n += p.evolution; return n; }
                case "collection_percent": return Math.Floor(Collections.Overall() * 100d + 1e-9);
                case "bestiary_discovered": { int n = 0; foreach (BestiaryEntry e in Mastery.Entries) if (Mastery.Discovered(e)) n++; return n; }
                case "mastery_milestones": return Mastery.TotalMilestones;
                case "endgame_milestones": return Endgame.DoneCount;
                case "titles_unlocked": return Titles.UnlockedCount;
                case "achievements_unlocked": return Achievements.UnlockedCount;
                default: return Counter(key);
            }
        }
        private static double WorldTotals(int cls)
        {
            double t = 0;
            foreach (ArenaData a in WorldCatalog.Arenas) { long[] k = WorldRuntime.Progress(a.id).stats.kills; if (cls < 0) { for (int i = 0; i < k.Length; i++) t += k[i]; } else t += k[cls]; }
            return t;
        }
        private static int SkillsAtLeast(int lvl) { int n = 0; foreach (SkillDefinition d in SkillCatalog.All) if (d.Active && ProgressionRuntime.Skills.Level(d) >= lvl) n++; return n; }
        public static int EquippedSlotCount()
        {
            int n = 0;
            if (equipmentRef != null && equipmentRef.Slots != null) { if (equipmentRef.Slots.PrimaryWeapon != null) n++; if (equipmentRef.Slots.SecondaryWeapon != null) n++; }
            for (int i = 2; i < 10; i++) if (Gear.Equipped((GearSlot)i) != null) n++;
            return n;
        }

        // ---------------------------------------------------------------------------------------------------------- events from gameplay
        public static void OnGearFound(GearInstance g)
        {
            Add("gear_found", 1);
            for (int k = 3; k <= (int)g.Rarity; k++) Add("gear_rarity_" + k, 1);
            DiscoverGear(g);
            InfinityForge.UI.UiOverlay.Notify("gear:" + g.Id, g.DisplayName, GearUiText.Rarity(g.Rarity) + " · item level " + g.ItemLevel, InfinityForge.UI.NotificationKind.Good, InfinityForge.UI.NotificationPriority.Low, "equipment");
        }

        public static void DiscoverGear(GearInstance g) { if (Collections.Discover("g:" + g.DefinitionId + ":" + (int)g.Rarity)) { collectionsDirty = true; dirty = true; } }
        public static void DiscoverWeapon(WeaponInstance w) { if (Collections.Discover("w:" + w.DefinitionId + ":" + (int)w.Rarity)) { collectionsDirty = true; dirty = true; } }
        private static bool collectionsDirty;
        public static bool CollectionsDirty { get { return collectionsDirty; } set { collectionsDirty = value; } }

        /// <summary>Multiplier for money from one kill: bestiary mastery plus the Fortune pet ability (a chance to double the payout).</summary>
        public static double KillMoneyScale(SpeciesId s, Classification c)
        {
            double scale = Mastery.MoneyScale(s, c);
            double power = ChallengeRuntime.BlocksPets ? 0d : Pets.AbilityPower(PetAbility.Fortune);
            if (power > 0d && UnityEngine.Random.value < Math.Min(0.30d, PetConfig.FortuneChance * power)) scale *= 2d;
            return scale;
        }
        public static double KillDropScale(SpeciesId s, Classification c) { return Mastery.DropScale(s, c); }

        public static void OnEnemyKilled(ArenaData a, Classification cls, SpeciesId species, bool boss, string bossId, Vector3 position)
        {
            Add(boss ? "boss_kills_session" : "kills_session", 1);
            bool petsOn = !ChallengeRuntime.BlocksPets && Pets.ActiveIds.Count > 0;
            Mastery.Refresh(true);
            if (petsOn)
            {
                ClassDef cd = Classes.Get(cls);
                double xp = boss ? 150d : Math.Max(1d, cd.mastery) * (1 + a.index * 0.5d);
                Pets.AddXpToActive(xp);
                Add("pet_assisted_kills", 1);
                ProgressionRuntime.GrantSkillXp("beast_mastery", boss ? 40d : Math.Max(1d, cd.mastery) * 0.5d, 1d);
                double sc = Pets.AbilityPower(PetAbility.Scavenger);
                if (sc > 0d && UnityEngine.Random.value < Math.Min(0.25d, PetConfig.ScavengerChance * sc))
                    InfinityForge.Industry.IndustryRuntime.Materials.Add(a.index >= 3 ? "iron_plate" : "metal_scrap", 1 + a.index, InfinityForge.Industry.MaterialSource.Reward);
            }
            RollPetDrop(a, cls, species, boss, bossId);
            ChallengeRuntime.OnKill(cls, boss);
            dirty = true;
        }

        private static void RollPetDrop(ArenaData a, Classification cls, SpeciesId species, bool boss, string bossId)
        {
            string name = species.ToString();
            double classMult = cls == Classification.Elite ? 4d : cls == Classification.Rare ? 10d : cls == Classification.Miniboss ? 30d : 1d;
            foreach (PetDef d in PetCatalog.All)
            {
                if (d.source == PetSource.Drop && !boss && d.dropFrom == name && a.index >= d.arenaIndex)
                {
                    double chance = d.dropChance * classMult * Mastery.PetChanceScale(species) * (1d + 0.1d * Math.Max(0, a.index - d.arenaIndex));
                    if (UnityEngine.Random.value < Math.Min(0.5d, chance)) GrantPet(d.id);
                }
                else if (d.source == PetSource.BossDrop && boss && d.dropFrom == bossId)
                {
                    if (UnityEngine.Random.value < d.dropChance) GrantPet(d.id);
                }
            }
        }

        public static void GrantPet(string speciesId)
        {
            if (!Pets.Grant(speciesId, out bool dup, out long ess)) return;
            PetCatalog.TryGet(speciesId, out PetDef def);
            InfinityForge.UI.UiOverlay.Notify("pet:" + speciesId, dup ? def.name + " (duplicate)" : "New pet: " + def.name, dup ? "+" + ess + " Pet Essence" : GearUiText.Rarity(def.rarity) + " pet",
                InfinityForge.UI.NotificationKind.Major, InfinityForge.UI.NotificationPriority.High, "pets");
            Collections.Discover("pet:" + speciesId); collectionsDirty = true; dirty = true;
        }

        public static void GrantReward(string key)
        {
            foreach (PetDef d in PetCatalog.All) if (d.rewardKey == key && !Pets.Owns(d.id)) GrantPet(d.id);
        }

        public static void GrantAchievementReward(AchievementDef a)
        {
            if (suppressRewards) return;
            PayMoney(a.rewardMoney);
            if (a.rewardMaterial != null && a.rewardMaterialAmount > 0) InfinityForge.Industry.IndustryRuntime.Materials.Add(a.rewardMaterial, a.rewardMaterialAmount, InfinityForge.Industry.MaterialSource.Reward);
            if (a.rewardPet != null) GrantPet(a.rewardPet);
            if (a.id == "slay_5") GrantReward("achievement:slay_1m");
        }

        private static void DefineTitles(TitleState t)
        {
            foreach (var kv in new[] {
                "title_slayer|Slayer|Defeat 1,000,000 enemies", "title_elite_hunter|Elite Hunter|Defeat 10,000 elite enemies", "title_rare_hunter|Rare Hunter|Defeat 5,000 rare enemies", "title_miniboss_breaker|Miniboss Breaker|Defeat 500 minibosses",
                "title_boss_hunter|Boss Hunter|Defeat every boss", "title_destroyer|Destroyer|Deal 10 quadrillion damage", "title_max_level|Ascendant|Reach level 120", "title_master|Master of Skills|Raise every skill to level 50",
                "title_explorer|Explorer|Unlock every arena", "title_grasslands|Lord of the Grasslands|Defeat the Heart of the Wild", "title_divine|Touched by the Divine|Find 10 Divine gear pieces", "title_beastmaster|Beastmaster|Own every pet",
                "title_engineer|Engineer|Complete 100,000 machine cycles", "title_tycoon|Tycoon|Earn 1 quintillion money", "title_completionist|Completionist|Reach 100% collection progress", "title_challenger|Challenger|Complete 50 challenge tiers",
                "title_endgame|Endgame Veteran|Complete 8 endgame milestones", "title_dedicated|Dedicated|Spend 1,000 hours in the arenas", "title_fully_geared|Fully Geared|Fill every equipment slot", "title_champion|Grasslands Champion|Defeat the Heart of the Wild at level 100",
                "title_challenge_master|Challenge Master|Clear a challenge on Master tier", "title_shopper|Big Spender|Buy it in the shop" })
            { string[] p = kv.Split('|'); t.Define(p[0], p[1], p[2]); }
            foreach (BestiaryEntry e in new MasteryState().Entries) t.Define("mastery_" + e.id, e.name + " Expert", "Complete every " + e.name + " mastery milestone");
            foreach (CollectionCategory c in new CollectionState().Categories) t.Define("collection_" + c.id, c.name + " Collector", "Complete the " + c.name + " collection");
        }

        // ---------------------------------------------------------------------------------------------------------- reset (dev tools / new game)
        public static void ResetAll()
        {
            Gear.Clear(); Pets.ClearAll(); Mastery.ClearAll(); Collections.ClearAll(); Achievements.ClearAll(); Consumables.ClearAll(); Shop.ClearAll(); Endgame.ClearAll(); Titles.ClearAll(); Lifetime.Clear(); Session.Clear(); ChallengeRuntime.ResetAll();
            ProgressionRuntime.NotifyBonusesChanged();
        }
    }

    public static class GearUiText
    {
        public static string Rarity(InfinityForge.Weapons.Rarity r) { return r.ToString(); }
        public static string Stat(StatId s) { return StatInfo.Name(s); }
    }

    public static class ExtendedUi
    {
        private static readonly Color[] fallback = { new Color(.75f, .75f, .75f), new Color(.45f, .85f, .45f), new Color(.35f, .60f, .95f), new Color(.70f, .40f, .90f), new Color(.98f, .65f, .20f), new Color(.95f, .30f, .35f), new Color(.98f, .95f, .55f) };
        public static Color RarityColor(InfinityForge.Weapons.Rarity r)
        {
            WeaponCatalog c = ExtendedRuntime.WeaponCatalog;
            RarityTier t = c != null ? c.FindTier(r) : null;
            return t != null ? t.color : fallback[Mathf.Clamp((int)r, 0, 6)];
        }
    }
}
