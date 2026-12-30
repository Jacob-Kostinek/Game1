using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using InfinityForge.World;

namespace InfinityForge.Extended
{
    // ================================================================================================================ consumables

    public sealed class ConsumableDef
    {
        public string id, name, description; public StatId stat; public BonusKind kind; public double value; public double seconds; public double price; public int minArena;
        public string icon = "upgrade";
    }

    public sealed class ActiveConsumable { public string id; public double remaining; }

    /// <summary>Temporary stat-engine buffs. Time basis: GAMEPLAY seconds (the clock only runs while the game is unpaused and the player exists), so opening menus or quitting never costs time. Re-using an active consumable refreshes its timer (no stacking of the same kind).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ConsumableState : IBonusProvider
    {
        public static readonly List<ConsumableDef> Defs = new List<ConsumableDef>
        {
            new ConsumableDef { id = "tonic_damage", name = "Damage Tonic", description = "+15% weapon damage.", stat = StatId.WeaponDamage, kind = BonusKind.Additive, value = 0.15, seconds = 600, price = 4000, icon = "burst" },
            new ConsumableDef { id = "tonic_haste", name = "Haste Elixir", description = "+10% attack speed.", stat = StatId.AttackSpeed, kind = BonusKind.Additive, value = 0.10, seconds = 600, price = 4000, icon = "speed" },
            new ConsumableDef { id = "tonic_wealth", name = "Prospector's Draught", description = "+25% money from combat.", stat = StatId.CombatMoney, kind = BonusKind.Additive, value = 0.25, seconds = 900, price = 6000, icon = "coin" },
            new ConsumableDef { id = "tonic_xp", name = "Scholar's Brew", description = "+25% character XP.", stat = StatId.CharacterXp, kind = BonusKind.Additive, value = 0.25, seconds = 900, price = 6000, icon = "level" },
            new ConsumableDef { id = "tonic_skill", name = "Skill Tonic", description = "+25% skill XP.", stat = StatId.SkillXp, kind = BonusKind.Additive, value = 0.25, seconds = 900, price = 8000, icon = "skills", minArena = 1 },
            new ConsumableDef { id = "tonic_harvest", name = "Harvest Tonic", description = "+25% material collection.", stat = StatId.MaterialCollection, kind = BonusKind.Additive, value = 0.25, seconds = 900, price = 8000, icon = "mining", minArena = 1 },
            new ConsumableDef { id = "tonic_iron", name = "Ironskin Salve", description = "+40 defense rating.", stat = StatId.Defense, kind = BonusKind.Flat, value = 40, seconds = 600, price = 5000, icon = "shield" },
            new ConsumableDef { id = "tonic_luck", name = "Lucky Charm", description = "+0.05 rarity weighting.", stat = StatId.RarityWeighting, kind = BonusKind.Flat, value = 0.05, seconds = 600, price = 12000, icon = "clover", minArena = 2 },
        };
        public static ConsumableDef Get(string id) { foreach (ConsumableDef d in Defs) if (d.id == id) return d; return null; }

        public readonly Dictionary<string, long> Owned = new Dictionary<string, long>();
        public readonly List<ActiveConsumable> Active = new List<ActiveConsumable>();
        public event Action Changed;

        public long Count(string id) { return Owned.TryGetValue(id, out long n) ? n : 0L; }
        public void Add(string id, long n) { if (Get(id) == null || n <= 0) return; Owned[id] = Count(id) + n; Changed?.Invoke(); }
        public double RemainingOf(string id) { foreach (ActiveConsumable a in Active) if (a.id == id) return a.remaining; return 0d; }

        public bool Use(string id, out string reason)
        {
            reason = null; ConsumableDef d = Get(id);
            if (d == null) { reason = "Unknown item."; return false; }
            if (ChallengeRuntime.BlocksConsumables) { reason = "Consumables are disabled during this challenge."; return false; }
            if (Count(id) <= 0) { reason = "You have none."; return false; }
            Owned[id] = Count(id) - 1;
            ActiveConsumable cur = Active.Find(a => a.id == id);
            if (cur != null) cur.remaining = d.seconds; else Active.Add(new ActiveConsumable { id = id, remaining = d.seconds });
            ExtendedRuntime.Add("consumables_used", 1);
            ProgressionRuntime.NotifyBonusesChanged(); Changed?.Invoke(); return true;
        }

        public void Tick(double dt)
        {
            if (Active.Count == 0 || dt <= 0d || ChallengeRuntime.BlocksConsumables) return;
            bool expired = false;
            for (int i = Active.Count - 1; i >= 0; i--) { Active[i].remaining -= dt; if (Active[i].remaining <= 0d) { Active.RemoveAt(i); expired = true; } }
            if (expired) { ProgressionRuntime.NotifyBonusesChanged(); Changed?.Invoke(); }
        }

        public void Collect(List<StatBonus> into)
        {
            if (ChallengeRuntime.BlocksConsumables) return;
            var sums = new Dictionary<int, double>();
            foreach (ActiveConsumable a in Active)
            {
                ConsumableDef d = Get(a.id); if (d == null) continue;
                if (d.kind == BonusKind.Flat) into.Add(new StatBonus(d.stat, d.kind, d.value, BonusSource.Consumable, d.name));
                else { sums.TryGetValue((int)d.stat, out double c); sums[(int)d.stat] = c + d.value; }
            }
            foreach (var kv in sums) into.Add(new StatBonus((StatId)kv.Key, BonusKind.Additive, Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.Consumable, (StatId)kv.Key)), BonusSource.Consumable, "Consumables"));
        }
        public void ClearAll() { Owned.Clear(); Active.Clear(); }
    }

    // ================================================================================================================ shop

    public sealed class ShopOffer
    {
        public string id, category, name, description, detail, requirementText;
        public double price; public string materialId; public long materialAmount; public int limit;   // limit 0 = repeatable
        public Func<bool> available; public Func<double> dynamicPrice;
        public double Price { get { return dynamicPrice != null ? dynamicPrice() : price; } }
    }

    public sealed class ShopState
    {
        public const int ExpansionSlots = 5, MaxExpansions = 30;
        private readonly Dictionary<string, int> purchases = new Dictionary<string, int>();
        private List<ShopOffer> offers;
        public int Expansions;
        public int BaseCapacity = 50;
        public event Action Changed;
        public int Bought(string id) { return purchases.TryGetValue(id, out int n) ? n : 0; }
        public IEnumerable<KeyValuePair<string, int>> Purchases { get { return purchases; } }
        public void RestorePurchase(string id, int n) { purchases[id] = n; }
        public int TotalPurchases { get { int t = 0; foreach (var kv in purchases) t += kv.Value; return t; } }

        public static double ExpansionCost(int owned) { return 2000d * Math.Pow(1.55d, owned); }

        public IReadOnlyList<ShopOffer> Offers { get { Ensure(); return offers; } }

        private void Add(string cat, string id, string name, string desc, double price, int limit = 0, string detail = null, Func<bool> avail = null, string req = null, string mat = null, long matAmount = 0)
        { offers.Add(new ShopOffer { id = id, category = cat, name = name, description = desc, price = price, limit = limit, detail = detail, available = avail, requirementText = req, materialId = mat, materialAmount = matAmount }); }

        private void Ensure()
        {
            if (offers != null) return;
            offers = new List<ShopOffer>();
            if (ExtendedRuntime.WeaponCatalog != null)
            {
                int i = 0;
                foreach (WeaponDefinition d in ExtendedRuntime.WeaponCatalog.definitions)
                { Add("Weapons", "weapon:" + d.id, d.displayName + " (Common)", "A basic " + d.displayName + ". Item level 1.", 800d * (1 + i), 0, "Fixed: type, rarity (Common), item level 1. Randomized: damage and fire-rate rolls."); i++; }
            }
            foreach (GearType t in new[] { GearType.Helmet, GearType.Chestplate, GearType.Gloves, GearType.Leggings, GearType.Boots })
                Add("Armour", "armor:" + t.ToString().ToLowerInvariant(), "Standard " + GearCatalog.TypeName(t) + " (Common)", "Plain armour, item level 10.", GearMath.SellValue(Rarity.Common, 10) * GearConfig.ShopBuyMultiplier * 4d, 0,
                    "Fixed: piece type, rarity (Common), item level 10. Randomized: roll quality and the extra stat lines.");
            Add("Accessories", "accessory:ring_swiftness", "Ring of Swiftness (Common)", "A simple ring. Item level 10.", GearMath.SellValue(Rarity.Common, 10) * GearConfig.ShopBuyMultiplier * 4d, 0, "Fixed: ring type, rarity (Common), item level 10. Randomized: roll quality.");
            Add("Accessories", "accessory:amulet_vigor", "Amulet of Vigor (Common)", "A simple amulet. Item level 10.", GearMath.SellValue(Rarity.Common, 10) * GearConfig.ShopBuyMultiplier * 4d, 0, "Fixed: amulet type, rarity (Common), item level 10. Randomized: roll quality.");
            foreach (string m in new[] { "iron_ore", "copper_ore", "coal", "wood", "stone" })
                Add("Materials", "material:" + m, "100 " + InfinityForge.Industry.MaterialCatalog.NameOf(m), "A bundle of basic raw material.", 300d, 0, "Basic raw materials only. Advanced materials must be mined, crafted or dropped.");
            Add("Materials", "material:monster_essence", "10 Monster Essence", "Needed for pet crafting and facility recipes.", 2500d, 0, null, () => WorldRuntime.IsUnlocked("overgrown_fields"), "Unlock Overgrown Fields.");
            foreach (ConsumableDef c in ConsumableState.Defs)
            {
                ConsumableDef cc = c;
                Add("Consumables", "consumable:" + c.id, c.name, c.description + " Lasts " + (c.seconds / 60d) + " minutes of gameplay.", c.price, 0, "Time counts only while you play. Using one that is active refreshes its timer.", () => WorldCatalog.Arena(cc.minArena) == null || WorldRuntime.IsUnlocked(WorldCatalog.Arena(cc.minArena).id), "Unlock " + WorldCatalog.Arena(c.minArena).name + ".");
            }
            offers.Add(new ShopOffer { id = "expansion", category = "Expansions", name = "Inventory expansion", description = "+" + ExpansionSlots + " item slots (weapons, armour and accessories share the space).", limit = 0, dynamicPrice = () => ExpansionCost(Expansions), detail = "Each expansion costs more than the last. Materials never use inventory space." });
            Add("Pets", "pet:shop_pup", "Shop Pup", "A friendly little pet.", 25000d, 1, "Fixed: Uncommon pet, no randomness.");
            Add("Pets", "essence:10", "10 Pet Essence", "Used to enhance and evolve pets.", 20000d, 0, "Duplicate pets also convert to Pet Essence.", () => ExtendedRuntime.Pets.Pets.Count > 0, "Own at least one pet.");
            Add("Cosmetics", "title:title_shopper", "Title: Big Spender", "A cosmetic title. No stat bonus.", 100000d, 1);
        }

        public bool CanSee(ShopOffer o) { return o.available == null || o.available(); }

        public bool TryBuy(string offerId, out string reason)
        {
            reason = null; Ensure();
            ShopOffer o = offers.Find(x => x.id == offerId);
            if (o == null) { reason = "Unknown offer."; return false; }
            if (!CanSee(o)) { reason = o.requirementText ?? "Not available yet."; return false; }
            if (o.limit > 0 && Bought(o.id) >= o.limit) { reason = "Already purchased."; return false; }
            if (o.id == "expansion" && Expansions >= MaxExpansions) { reason = "Fully expanded."; return false; }
            if (!ApplyPreCheck(o, out reason)) return false;
            if (o.materialId != null && !InfinityForge.Industry.IndustryRuntime.Materials.CanAfford(o.materialId, o.materialAmount)) { reason = "Missing materials."; return false; }
            if (!ExtendedRuntime.TrySpendMoney(o.Price)) { reason = "Not enough money."; return false; }
            if (o.materialId != null) InfinityForge.Industry.IndustryRuntime.Materials.TrySpend(o.materialId, o.materialAmount);
            if (!Apply(o, out reason)) { ExtendedRuntime.RefundMoney(o.Price); if (o.materialId != null) InfinityForge.Industry.IndustryRuntime.Materials.Add(o.materialId, o.materialAmount, InfinityForge.Industry.MaterialSource.Refund); return false; }
            purchases[o.id] = Bought(o.id) + 1;
            ExtendedRuntime.Add("shop_purchases", 1);
            Changed?.Invoke(); return true;
        }

        private bool ApplyPreCheck(ShopOffer o, out string reason)
        {
            reason = null;
            if ((o.id.StartsWith("weapon:") || o.id.StartsWith("armor:") || o.id.StartsWith("accessory:")) && ExtendedRuntime.Gear.IsFull) { reason = "Your inventory is full."; return false; }
            return true;
        }

        private bool Apply(ShopOffer o, out string reason)
        {
            reason = null; string key = o.id; int colon = key.IndexOf(':'); string kind = colon > 0 ? key.Substring(0, colon) : key; string arg = colon > 0 ? key.Substring(colon + 1) : null;
            var rng = new SystemRandomSource();
            switch (kind)
            {
                case "weapon":
                    {
                        WeaponCatalog cat = ExtendedRuntime.WeaponCatalog; WeaponDefinition def = null;
                        foreach (WeaponDefinition d in cat.definitions) if (d.id == arg) def = d;
                        if (def == null || ExtendedRuntime.Inventory == null) { reason = "Weapon unavailable."; return false; }
                        var gen = new WeaponGenerator(cat.generationConfig, rng);
                        WeaponInstance w = gen.GenerateWithQualities(def, Rarity.Common, 1, rng.NextDouble(), rng.NextDouble());
                        if (!ExtendedRuntime.Inventory.Inventory.TryAdd(w)) { reason = "Your inventory is full."; return false; }
                        return true;
                    }
                case "armor":
                    {
                        GearCatalog.TryGet("standard_" + arg, out GearDef def);
                        if (def == null) { reason = "Unavailable."; return false; }
                        return ExtendedRuntime.Gear.TryAdd(GearGenerator.GenerateRandom(def, Rarity.Common, 10, rng));
                    }
                case "accessory":
                    {
                        GearCatalog.TryGet(arg, out GearDef def);
                        if (def == null) { reason = "Unavailable."; return false; }
                        return ExtendedRuntime.Gear.TryAdd(GearGenerator.GenerateRandom(def, Rarity.Common, 10, rng));
                    }
                case "material":
                    InfinityForge.Industry.IndustryRuntime.Materials.Add(arg, arg == "monster_essence" ? 10 : 100, InfinityForge.Industry.MaterialSource.Reward); return true;
                case "consumable": ExtendedRuntime.Consumables.Add(arg, 1); return true;
                case "expansion": Expansions++; ApplyCapacity(); ExtendedRuntime.Add("expansions_bought", 1); return true;
                case "pet": { ExtendedRuntime.Pets.Grant(arg, out _, out _); return true; }
                case "essence": ExtendedRuntime.Pets.Essence += 10; ExtendedRuntime.Pets.RaiseChanged(); return true;
                case "title": ExtendedRuntime.Titles.Unlock(arg); return true;
            }
            reason = "Unknown offer."; return false;
        }

        public void ApplyCapacity()
        {
            WeaponInventory inv = ExtendedRuntime.Inventory != null ? ExtendedRuntime.Inventory.Inventory : null;
            if (inv != null) inv.SetCapacity(BaseCapacity + Math.Min(Expansions, MaxExpansions) * ExpansionSlots);
        }
        public void ClearAll() { purchases.Clear(); Expansions = 0; }
    }

    // ================================================================================================================ challenges

    public enum ChallengeKind { Survive = 0, Kills, BossFight, Damage, Endurance, Restricted }

    public sealed class ChallengeTier { public string name; public double scale; public double rewardMoney; }

    public sealed class ChallengeDef
    {
        public string id, name, category, description, arenaId; public ChallengeKind kind;
        public double count, seconds; public int minLevel;
        public bool noPets, noConsumables, noAutomation, primaryOnly;
        public string RulesText
        {
            get
            {
                var l = new List<string>(); if (noPets) l.Add("no pets"); if (noConsumables) l.Add("no consumables"); if (noAutomation) l.Add("no combat automation"); if (primaryOnly) l.Add("primary weapon only");
                return l.Count == 0 ? "Normal rules." : "Restrictions: " + string.Join(", ", l) + ".";
            }
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ChallengeCatalog
    {
        public static readonly ChallengeTier[] Tiers =
        {
            new ChallengeTier { name = "Rookie", scale = 1.0, rewardMoney = 1500 }, new ChallengeTier { name = "Veteran", scale = 1.6, rewardMoney = 12000 },
            new ChallengeTier { name = "Elite", scale = 2.5, rewardMoney = 100000 }, new ChallengeTier { name = "Master", scale = 4.0, rewardMoney = 900000 },
        };
        private static List<ChallengeDef> list;
        public static IReadOnlyList<ChallengeDef> All { get { if (list == null) Build(); return list; } }
        public static ChallengeDef Get(string id) { foreach (ChallengeDef c in All) if (c.id == id) return c; return null; }

        private static void A(string id, string name, string cat, ChallengeKind k, string arena, double count, double secs, int lvl, string desc, bool pets = false, bool cons = false, bool auto = false, bool primary = false)
        { list.Add(new ChallengeDef { id = id, name = name, category = cat, kind = k, arenaId = arena, count = count, seconds = secs, minLevel = lvl, description = desc, noPets = pets, noConsumables = cons, noAutomation = auto, primaryOnly = primary }); }

        private static void Build()
        {
            list = new List<ChallengeDef>();
            A("surv_greenfields", "Greenfields Survival", "Survival", ChallengeKind.Survive, "greenfields", 0, 120, 1, "Stay alive in Greenfields until the timer runs out.");
            A("surv_ruins", "Ruins Survival", "Survival", ChallengeKind.Survive, "forgotten_ruins", 0, 150, 15, "Stay alive in the Forgotten Ruins.");
            A("surv_grove", "Grove Survival", "Survival", ChallengeKind.Survive, "ancient_grove", 0, 180, 38, "Stay alive in the Ancient Grove.");
            A("tt_swarmer_king", "Swarmer King Time Trial", "Time Trial", ChallengeKind.BossFight, "greenfields", 1, 300, 1, "Defeat the Swarmer King before time runs out.");
            A("tt_ruin_sentinel", "Ruin Sentinel Time Trial", "Time Trial", ChallengeKind.BossFight, "forgotten_ruins", 1, 300, 15, "Defeat the Ruin Sentinel before time runs out.");
            A("tt_ancient_elder", "Ancient Elder Time Trial", "Time Trial", ChallengeKind.BossFight, "ancient_grove", 1, 360, 38, "Defeat the Ancient Elder before time runs out.");
            A("horde_greenfields", "Greenfields Horde", "Horde", ChallengeKind.Kills, "greenfields", 60, 120, 1, "Defeat as many enemies as required before time runs out.");
            A("horde_overgrown", "Overgrown Horde", "Horde", ChallengeKind.Kills, "overgrown_fields", 120, 150, 5, "Defeat the horde in Overgrown Fields.");
            A("horde_wildwood", "Wildwood Horde", "Horde", ChallengeKind.Kills, "wildwood", 200, 180, 25, "Defeat the horde in Wildwood.");
            A("rush_greenfields", "Greenfields Boss Rush", "Boss Rush", ChallengeKind.BossFight, "greenfields", 3, 900, 1, "Defeat the arena boss repeatedly before time runs out.");
            A("rush_ruins", "Ruins Boss Rush", "Boss Rush", ChallengeKind.BossFight, "forgotten_ruins", 3, 900, 15, "Defeat the Ruin Sentinel repeatedly.");
            A("dmg_greenfields", "Greenfields Damage Trial", "Damage Trial", ChallengeKind.Damage, "greenfields", 40, 90, 1, "Deal damage equal to the health of many enemies before time runs out.");
            A("dmg_wildwood", "Wildwood Damage Trial", "Damage Trial", ChallengeKind.Damage, "wildwood", 60, 90, 25, "Deal damage equal to the health of many Wildwood enemies.");
            A("end_greenfields", "Greenfields Endurance", "Endurance", ChallengeKind.Endurance, "greenfields", 40, 600, 1, "Defeat enemies while taking only a limited number of hits' worth of damage.");
            A("end_ruins", "Ruins Endurance", "Endurance", ChallengeKind.Endurance, "forgotten_ruins", 60, 600, 15, "Defeat enemies in the Ruins while limiting the damage you take.");
            A("restr_greenfields", "Bare Hands: Greenfields", "Restricted Combat", ChallengeKind.Restricted, "greenfields", 50, 150, 1, "Defeat enemies with only your primary weapon.", true, true, true, true);
            A("restr_wildwood", "Bare Hands: Wildwood", "Restricted Combat", ChallengeKind.Restricted, "wildwood", 100, 180, 25, "Defeat enemies in Wildwood with only your primary weapon.", true, true, true, true);
        }
    }

    public sealed class ChallengeRecord { public double best; public int attempts, completions; public int clearedMask; }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class ChallengeRuntime
    {
        private static ChallengeDef active; private static int activeTier;
        private static double elapsed, progress, damageTaken, target, timeLimit;
        private static bool finished, lastSuccess; private static string lastMessage;
        private static Dictionary<string, ChallengeRecord> recordsStore;
        public static Dictionary<string, ChallengeRecord> Records { get { return recordsStore ?? (recordsStore = new Dictionary<string, ChallengeRecord>()); } }

        public static bool IsActive { get { return active != null && !finished; } }
        public static ChallengeDef Active { get { return active; } }
        public static int ActiveTier { get { return activeTier; } }
        public static double Progress { get { return progress; } }
        public static double Target { get { return target; } }
        public static double Elapsed { get { return elapsed; } }
        public static double TimeLimit { get { return timeLimit; } }
        public static double DamageBudgetLeft { get { return Math.Max(0d, budget - damageTaken); } }
        private static double budget;
        public static bool HasResult { get { return finished; } }
        public static bool LastSuccess { get { return lastSuccess; } }
        public static string LastMessage { get { return lastMessage; } }
        public static void DismissResult() { if (finished) { finished = false; active = null; } }

        public static bool BlocksPets { get { return IsActive && active.noPets; } }
        public static bool BlocksConsumables { get { return IsActive && active.noConsumables; } }
        public static bool BlocksAutomation { get { return IsActive && active.noAutomation; } }
        public static bool BlocksSecondary { get { return IsActive && active.primaryOnly; } }
        /// <summary>Equipment, pets and consumables may not change mid-challenge (weapon switching stays allowed unless restricted).</summary>
        public static bool LocksLoadout { get { return IsActive; } }

        public static ChallengeRecord Record(string id) { if (!Records.TryGetValue(id, out ChallengeRecord r)) { r = new ChallengeRecord(); Records[id] = r; } return r; }
        public static bool TierCleared(string id, int tier) { return Records.TryGetValue(id, out ChallengeRecord r) && (r.clearedMask & (1 << tier)) != 0; }

        public static double TargetFor(ChallengeDef d, int tier)
        {
            double s = ChallengeCatalog.Tiers[tier].scale;
            ArenaData a; WorldCatalog.TryArena(d.arenaId, out a);
            switch (d.kind)
            {
                case ChallengeKind.Survive: return d.seconds * s;                        // survive this many seconds
                case ChallengeKind.Kills: case ChallengeKind.Restricted: return Math.Ceiling(d.count * s);
                case ChallengeKind.BossFight: return d.count;
                case ChallengeKind.Damage: return a != null ? a.enemyHealth * Math.Ceiling(d.count * s) : 0d;   // fixed arena enemy health x enemies
                default: return Math.Ceiling(d.count * s);
            }
        }
        public static double TimeLimitFor(ChallengeDef d, int tier)
        {
            if (d.kind == ChallengeKind.Survive) return 0d;                                // survival has no limit; the target IS the time
            return d.seconds;
        }
        public static double BudgetFor(ChallengeDef d, int tier)
        {
            if (d.kind != ChallengeKind.Endurance) return 0d;
            ArenaData a; WorldCatalog.TryArena(d.arenaId, out a);
            double[] hits = { 8d, 6d, 4d, 2d };
            return a != null ? a.enemyDamage * hits[tier] : 0d;                            // damage the player may take, in fixed enemy hits
        }

        public static bool Unlocked(ChallengeDef d, out string reason)
        {
            reason = null;
            if (ProgressionRuntime.CharacterLevelValue < d.minLevel) { reason = "Requires character level " + d.minLevel + "."; return false; }
            if (!WorldRuntime.IsUnlocked(d.arenaId)) { ArenaData a; WorldCatalog.TryArena(d.arenaId, out a); reason = "Unlock " + (a != null ? a.name : d.arenaId) + " first."; return false; }
            return true;
        }

        public static bool TryStart(string id, int tier, string currentArenaId, out string reason)
        {
            reason = null; ChallengeDef d = ChallengeCatalog.Get(id);
            if (d == null) { reason = "Unknown challenge."; return false; }
            if (IsActive) { reason = "Another challenge is running."; return false; }
            if (tier < 0 || tier >= ChallengeCatalog.Tiers.Length) { reason = "Unknown tier."; return false; }
            if (!Unlocked(d, out reason)) return false;
            if (currentArenaId != d.arenaId) { ArenaData a; WorldCatalog.TryArena(d.arenaId, out a); reason = "Travel to " + (a != null ? a.name : d.arenaId) + " first."; return false; }
            active = d; activeTier = tier; elapsed = 0d; progress = 0d; damageTaken = 0d; finished = false;
            target = TargetFor(d, tier); timeLimit = TimeLimitFor(d, tier); budget = BudgetFor(d, tier);
            Record(d.id).attempts++;
            ProgressionRuntime.NotifyBonusesChanged();
            ExtendedEvents.RaiseChanged(); return true;
        }

        public static void Abort(string why)
        {
            if (!IsActive) return;
            Finish(false, why);
        }

        private static void Finish(bool success, string message)
        {
            ChallengeDef d = active; int tier = activeTier;
            finished = true; lastSuccess = success; lastMessage = message;
            if (success && d != null)
            {
                ChallengeRecord r = Record(d.id); r.completions++;
                double value = d.kind == ChallengeKind.Survive ? elapsed : (d.kind == ChallengeKind.Damage ? progress : elapsed);
                if (r.best <= 0d || (d.kind != ChallengeKind.Survive && value < r.best)) r.best = value;
                bool first = (r.clearedMask & (1 << tier)) == 0; r.clearedMask |= 1 << tier;
                ExtendedRuntime.Add("challenges_completed", first ? 1 : 0);
                double pay = ChallengeCatalog.Tiers[tier].rewardMoney * (first ? 1d : 0.1d);
                ExtendedRuntime.PayMoney(pay);
                if (first && tier >= 1) { ExtendedRuntime.GrantReward("challenge:veteran"); ExtendedRuntime.Collections.Discover("ch:" + d.id + ":" + tier); }
                if (first) ExtendedRuntime.Collections.Discover("ch:" + d.id + ":" + tier);
                if (first && tier == 3) ExtendedRuntime.Titles.Unlock("title_challenge_master");
                lastMessage = message + " Reward: " + InfinityForge.UI.UiFormat.Number(pay) + (first ? " (first clear)" : " (repeat)");
            }
            ProgressionRuntime.NotifyBonusesChanged();
            ExtendedRuntime.MarkDirty(); ExtendedEvents.RaiseChanged();
        }

        // ---- events (called by the binder; each is a real gameplay event) ----
        public static void OnKill(Classification cls, bool boss)
        {
            if (!IsActive) return;
            if (active.kind == ChallengeKind.BossFight) { if (boss) { progress++; if (progress >= target) Finish(true, "Boss defeated."); } return; }
            if (active.kind == ChallengeKind.Kills || active.kind == ChallengeKind.Restricted || active.kind == ChallengeKind.Endurance) { if (!boss) { progress++; if (progress >= target) Finish(true, "Objective complete."); } }
        }
        public static void OnDamageDealt(double applied) { if (IsActive && active.kind == ChallengeKind.Damage) { progress += applied; if (progress >= target) Finish(true, "Damage target reached."); } }
        public static void OnDamageTaken(double amount)
        {
            if (!IsActive || amount <= 0d) return;
            damageTaken += amount;
            if (active.kind == ChallengeKind.Endurance && damageTaken > budget) Finish(false, "You took too much damage.");
        }
        public static void OnPlayerDied() { if (IsActive) Finish(false, "You were defeated."); }
        public static void OnArenaChanged(string arenaId) { if (IsActive && arenaId != active.arenaId) Finish(false, "You left the arena."); }

        public static void Tick(double dt)
        {
            if (!IsActive || dt <= 0d) return;
            elapsed += dt;
            if (active.kind == ChallengeKind.Survive) { progress = elapsed; if (elapsed >= target) Finish(true, "Survived."); return; }
            if (timeLimit > 0d && elapsed >= timeLimit) Finish(false, "Time ran out.");
        }

        public static void ResetAll() { active = null; finished = false; Records.Clear(); }
    }

    // ================================================================================================================ endgame

    public sealed class EndgameReq { public string metric; public double target; public string text; }
    public sealed class EndgameDef { public string id, name, description, title; public EndgameReq[] reqs; public StatId stat; public double statValue; public string statText; }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EndgameState : IBonusProvider
    {
        public static readonly List<EndgameDef> Defs = new List<EndgameDef>
        {
            D("eg_geared", "Fully Geared", "Fill all ten equipment slots.", "title_fully_geared", StatId.MaxHealth, 0.02, "+2% max health", R("equipped_slots", 10, "Equipment slots filled")),
            D("eg_set", "Set Master", "Wear a complete five-piece set.", null, StatId.WeaponDamage, 0.02, "+2% weapon damage", R("set_pieces_max", 5, "Pieces of one set worn")),
            D("eg_beast", "Beast Tamer", "Raise a pet to level 50 and own 10 pets.", null, StatId.CharacterXp, 0.02, "+2% character XP", R("pet_level_max", 50, "Highest pet level"), R("pets_owned", 10, "Pets owned")),
            D("eg_scholar", "Enemy Scholar", "Reach 50 bestiary mastery milestones.", null, StatId.CombatMoney, 0.02, "+2% combat money", R("mastery_milestones", 50, "Mastery milestones")),
            D("eg_collector", "Grand Collector", "Reach 50% overall collection progress.", null, StatId.EquipmentDropChance, 0.03, "+3% equipment drop chance", R("collection_percent", 50, "Collection progress %")),
            D("eg_industry", "Industrialist", "Complete 10 research projects and 10,000 machine cycles.", null, StatId.AutomationProduction, 0.03, "+3% automation production", R("ind:research_completed", 10, "Research completed"), R("ind:machine_cycles", 10000, "Machine cycles")),
            D("eg_challenger", "Veteran Challenger", "Complete 12 challenge tiers.", null, StatId.AttackSpeed, 0.01, "+1% attack speed", R("challenges_completed", 12, "Challenge tiers cleared")),
            D("eg_champion", "Grasslands Champion", "Defeat the Heart of the Wild and reach level 100.", "title_champion", StatId.SkillXp, 0.03, "+3% skill XP", R("boss:heart_of_the_wild", 1, "Heart of the Wild defeated"), R("character_level", 100, "Character level")),
        };
        private static EndgameReq R(string m, double t, string text) { return new EndgameReq { metric = m, target = t, text = text }; }
        private static EndgameDef D(string id, string name, string desc, string title, StatId stat, double v, string statText, params EndgameReq[] reqs) { return new EndgameDef { id = id, name = name, description = desc, title = title, stat = stat, statValue = v, statText = statText, reqs = reqs }; }

        private readonly HashSet<string> done = new HashSet<string>();
        public bool IsDone(string id) { return done.Contains(id); }
        public int DoneCount { get { return done.Count; } }
        public IEnumerable<string> DoneIds { get { return done; } }
        public void Restore(string id) { done.Add(id); }
        public void ClearAll() { done.Clear(); }

        public static bool Met(EndgameDef d) { foreach (EndgameReq r in d.reqs) if (ExtendedRuntime.Metric(r.metric) + 1e-9 < r.target) return false; return true; }

        public int Evaluate()
        {
            int n = 0;
            foreach (EndgameDef d in Defs)
            {
                if (done.Contains(d.id) || !Met(d)) continue;
                done.Add(d.id); n++; if (d.title != null) ExtendedRuntime.Titles.Unlock(d.title);
                InfinityForge.UI.UiOverlay.Notify("endgame:" + d.id, "Endgame milestone: " + d.name, d.statText, InfinityForge.UI.NotificationKind.Major, InfinityForge.UI.NotificationPriority.High, "star");
            }
            if (n > 0) ProgressionRuntime.NotifyBonusesChanged();
            return n;
        }

        /// <summary>Marks already-satisfied milestones as done without notifications (used when initialising from historical statistics).</summary>
        public void EvaluateSilently() { foreach (EndgameDef d in Defs) if (!done.Contains(d.id) && Met(d)) { done.Add(d.id); if (d.title != null) ExtendedRuntime.Titles.Unlock(d.title); } }

        public void Collect(List<StatBonus> into)
        {
            var sums = new Dictionary<int, double>();
            foreach (EndgameDef d in Defs) if (done.Contains(d.id)) { sums.TryGetValue((int)d.stat, out double c); sums[(int)d.stat] = c + d.statValue; }
            foreach (var kv in sums) into.Add(new StatBonus((StatId)kv.Key, BonusKind.Additive, Math.Min(kv.Value, GearConfig.AdditiveCap(BonusSource.Endgame, (StatId)kv.Key)), BonusSource.Endgame, "Endgame milestones"));
        }
    }
}
