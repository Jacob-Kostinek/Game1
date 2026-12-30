#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using InfinityForge.World;
using Newtonsoft.Json;

namespace InfinityForge.Extended
{
    /// <summary>
    /// Phase 10 self-test, run by the regression suite (Ctrl+F8) and from the Phase 10 dev panel. Tests use fresh state objects wherever possible and snapshot/restore the shared
    /// counters. WRITTEN, NOT YET EXECUTED by the author: a PASS is only real once it has been run in the Editor.
    /// </summary>
    public static class ExtendedSelfTest
    {
        public static bool Run(out string report) { report = RunAll(); return !report.Contains("FAILED"); }

        public static string RunAll()
        {
            var sb = new StringBuilder(); bool ok = true;
            var life = new Dictionary<string, double>(ExtendedRuntime.Lifetime); var sess = new Dictionary<string, double>(ExtendedRuntime.Session);
            try
            {
                ok &= T(sb, "gear math is monotonic", MathTest);
                ok &= T(sb, "gear catalog and sets are complete", CatalogTest);
                ok &= T(sb, "gear generation and ownership", OwnershipTest);
                ok &= T(sb, "set bonuses thresholds (2/3/5)", SetTest);
                ok &= T(sb, "additive caps", CapTest);
                ok &= T(sb, "pets: grant, duplicates, slots", PetTest);
                ok &= T(sb, "bestiary thresholds", MasteryTest);
                ok &= T(sb, "collections", CollectionTest);
                ok &= T(sb, "achievements structure", AchievementTest);
                ok &= T(sb, "shop: anti-loop pricing", ShopTest);
                ok &= T(sb, "challenges", ChallengeTest);
                ok &= T(sb, "endgame definitions", EndgameTest);
                ok &= T(sb, "save section round trip", SaveTest);
            }
            finally
            {
                ExtendedRuntime.Lifetime.Clear(); foreach (var kv in life) ExtendedRuntime.Lifetime[kv.Key] = kv.Value;
                ExtendedRuntime.Session.Clear(); foreach (var kv in sess) ExtendedRuntime.Session[kv.Key] = kv.Value;
            }
            return (ok ? "Phase 10 self-test passed\n" : "Phase 10 self-test FAILED\n") + sb;
        }

        private static bool T(StringBuilder sb, string name, Func<string> test)
        {
            string err; try { err = test(); } catch (Exception e) { err = "exception: " + e.Message; }
            sb.Append(err == null ? "  ok   " : "  FAIL ").Append(name).Append(err == null ? "" : ": " + err).Append('\n');
            return err == null;
        }

        private static GearInstance Make(GearDef d, Rarity r, int level, double roll = 0.5d) { return GearGenerator.Generate(d, r, level, roll, new SystemRandomSource()); }

        private static string MathTest()
        {
            GearLine l = new GearLine(StatId.MaxHealth, BonusKind.Flat, 100d);
            double prev = 0d;
            for (int r = 0; r < 7; r++) { double v = GearMath.Value(l, (Rarity)r, 10, 0.5d, 0); if (v <= prev) return "value not increasing with rarity at " + r; prev = v; }
            if (GearMath.Value(l, Rarity.Rare, 50, 0.5d, 0) <= GearMath.Value(l, Rarity.Rare, 5, 0.5d, 0)) return "value not increasing with level";
            if (GearMath.Value(l, Rarity.Rare, 10, 1d, 0) <= GearMath.Value(l, Rarity.Rare, 10, 0d, 0)) return "value not increasing with roll";
            if (GearMath.Value(l, Rarity.Rare, 10, 0.5d, 10) <= GearMath.Value(l, Rarity.Rare, 10, 0.5d, 0)) return "value not increasing with enhancement";
            return null;
        }

        private static string CatalogTest()
        {
            var ids = new HashSet<string>();
            foreach (GearDef d in GearCatalog.All)
            {
                if (!ids.Add(d.id)) return "duplicate gear id " + d.id;
                if (d.primary.Length == 0) return d.id + " has no primary line";
                if (d.setId != null && !GearCatalog.TryGetSet(d.setId, out _)) return d.id + " references unknown set " + d.setId;
            }
            foreach (GearSetDef s in GearCatalog.Sets)
            {
                if (s.pieceIds.Count != 5) return s.id + " must have 5 pieces";
                var types = new HashSet<GearType>();
                foreach (string pid in s.pieceIds) { if (!GearCatalog.TryGet(pid, out GearDef d) || d.setId != s.id) return s.id + " piece " + pid + " invalid"; types.Add(d.type); }
                if (types.Count != 5) return s.id + " pieces must have five distinct types";
                if (s.bonuses.Count != 3 || s.bonuses[0].pieces != 2 || s.bonuses[1].pieces != 3 || s.bonuses[2].pieces != 5) return s.id + " must have 2/3/5 bonuses";
            }
            return null;
        }

        private static string OwnershipTest()
        {
            GearDef helm = null, ring = null; foreach (GearDef d in GearCatalog.All) { if (helm == null && d.type == GearType.Helmet) helm = d; if (ring == null && d.type == GearType.Ring) ring = d; }
            var store = new GearStore(); GearInstance h = Make(helm, Rarity.Rare, 20); GearInstance r1 = Make(ring, Rarity.Rare, 20), r2 = Make(ring, Rarity.Epic, 20);
            if (!store.TryAdd(h) || !store.TryAdd(r1) || !store.TryAdd(r2)) return "add failed";
            if (!store.TryEquip(h.Id, null, out string why)) return "equip helmet: " + why;
            if (store.Find(h.Id) == null || store.Items.Count != 2) return "equipped helmet must leave the inventory list exactly once";
            store.TryEquip(r1.Id, null, out _); store.TryEquip(r2.Id, null, out _);
            if (store.Equipped(GearSlot.Ring1) != r1 || store.Equipped(GearSlot.Ring2) != r2) return "two rings must occupy two slots";
            if (store.Items.Count != 0) return "inventory should be empty";
            if (store.TryEquip(h.Id, GearSlot.Boots, out _)) return "a helmet must not fit the boots slot";
            if (!store.TryUnequip(GearSlot.Helmet, out why) || store.Items.Count != 1 || store.Equipped(GearSlot.Helmet) != null) return "unequip failed";
            if (store.ProtectionReason(r1) == null) return "equipped gear must be protected from selling";
            return null;
        }

        private static string SetTest()
        {
            GearSetDef set = GearCatalog.Sets[0]; var store = new GearStore(); int prev = 0;
            for (int n = 1; n <= 5; n++)
            {
                GearCatalog.TryGet(set.pieceIds[n - 1], out GearDef d); GearInstance g = Make(d, Rarity.Rare, 20); store.TryAdd(g); store.TryEquip(g.Id, null, out _);
                var list = new List<StatBonus>(); store.Collect(list); int sets = 0; foreach (StatBonus b in list) if (b.source == BonusSource.SetBonus) sets++;
                if (n == 1 && sets != 0) return "one piece must give no set bonus";
                if (n >= 2 && sets == 0) return "two pieces must activate the first bonus";
                if (sets < prev) return "set bonuses must not disappear when adding pieces";
                prev = sets; if (store.SetPieces(set.id) != n) return "piece count wrong";
            }
            return null;
        }

        private static string CapTest()
        {
            foreach (BonusSource s in new[] { BonusSource.Armor, BonusSource.Accessory, BonusSource.SetBonus, BonusSource.Pet, BonusSource.Collection, BonusSource.Achievement, BonusSource.Consumable, BonusSource.Endgame })
                if (GearConfig.AdditiveCap(s, StatId.WeaponDamage) <= 0d || GearConfig.AdditiveCap(s, StatId.WeaponDamage) > 1d) return "bad cap for " + s;
            return null;
        }

        private static string PetTest()
        {
            var ps = new PetState(); PetDef first = PetCatalog.All[0];
            if (!ps.Grant(first.id, out bool dup, out long ess) || dup || ess != 0) return "first grant must create a pet";
            if (ps.Pets.Count != 1) return "pet not stored";
            if (!ps.Grant(first.id, out dup, out ess) || !dup || ess != PetConfig.EssenceForDuplicate(first.rarity)) return "duplicate must convert to essence";
            if (ps.Pets.Count != 1 || ps.Essence != ess) return "duplicate must not create a second instance";
            string why; if (!ps.Activate(ps.Pets[0].id, out why)) return "activate: " + why;
            if (ps.Activate(ps.Pets[0].id, out _)) return "double activation must fail";
            if (ps.TryEnhance(ps.Pets[0].id, out _) == false && ps.Essence >= PetConfig.EnhanceEssence(1)) return "enhance should work with enough essence";
            if (PetConfig.SlotUnlockLevel.Length != 4 || PetConfig.SlotUnlockLevel[0] != 1) return "slot table";
            if (PetCatalog.All.Count < 25 || PetCatalog.All.Count > 60) return "roster size " + PetCatalog.All.Count + " outside 25-60";
            var ids = new HashSet<string>(); foreach (PetDef d in PetCatalog.All) if (!ids.Add(d.id)) return "duplicate pet id " + d.id;
            return null;
        }

        private static string MasteryTest()
        {
            foreach (BestiaryEntry e in ExtendedRuntime.Mastery.Entries)
            {
                if (e.thresholds == null || e.thresholds.Length == 0) return e.id + " has no thresholds";
                for (int i = 1; i < e.thresholds.Length; i++) if (e.thresholds[i] <= e.thresholds[i - 1]) return e.id + " thresholds not increasing";
                if (string.IsNullOrEmpty(MasteryState.RewardText(0))) return "empty reward text";
            }
            return null;
        }

        private static string CollectionTest()
        {
            var cs = ExtendedRuntime.Collections;
            foreach (CollectionCategory c in cs.Categories)
            {
                cs.Progress(c.id, out int have, out int total); if (total <= 0) return c.id + " has no entries";
                if (have > total) return c.id + " has more discoveries than entries";
                if (c.rewardValues == null || c.rewardValues.Length < CollectionState.Milestones.Length) return c.id + " missing milestone rewards";
                var keys = new HashSet<string>(); foreach (var kv in cs.EntriesOf(c.id)) if (!keys.Add(kv.Key)) return c.id + " duplicate entry " + kv.Key;
            }
            return null;
        }

        private static string AchievementTest()
        {
            var ac = ExtendedRuntime.Achievements; var ids = new HashSet<string>();
            if (ac.All.Count < 200 || ac.All.Count > 700) return "count " + ac.All.Count + " outside 200-700";   // per-arena chains grow with the world (71 arenas)
            foreach (AchievementDef a in ac.All) { if (!ids.Add(a.id)) return "duplicate id " + a.id; try { ExtendedRuntime.Metric(a.metric); } catch (Exception e) { return a.id + " metric " + a.metric + ": " + e.Message; } }
            foreach (var kv in ac.Chains) for (int i = 1; i < kv.Value.Count; i++) if (kv.Value[i].target <= kv.Value[i - 1].target) return kv.Key + " targets not increasing";
            return null;
        }

        private static string ShopTest()
        {
            double mult = GearConfig.ShopBuyMultiplier; if (mult < 6d) return "buy multiplier below 6x sale";
            var ids = new HashSet<string>();
            foreach (ShopOffer o in ExtendedRuntime.Shop.Offers) { if (!ids.Add(o.id)) return "duplicate offer " + o.id; if (o.Price <= 0d) return o.id + " has no price"; }
            for (int i = 1; i < 10; i++) if (ShopState.ExpansionCost(i) <= ShopState.ExpansionCost(i - 1)) return "expansion cost not increasing";
            foreach (ShopOffer o in ExtendedRuntime.Shop.Offers)
                if (o.id.StartsWith("armor:") && o.Price < GearMath.SellValue(Rarity.Common, 10) * GearConfig.ShopBuyMultiplier - 1e-6) return o.id + " sells for more than 1/6 of its price";
            return null;
        }

        private static string ChallengeTest()
        {
            foreach (ChallengeDef d in ChallengeCatalog.All)
            {
                if (!WorldCatalog.TryArena(d.arenaId, out _)) return d.id + " arena missing";
                for (int t = 1; t < ChallengeCatalog.Tiers.Length; t++) if (ChallengeRuntime.TargetFor(d, t) < ChallengeRuntime.TargetFor(d, t - 1)) return d.id + " targets must not decrease with tier";
            }
            if (ChallengeRuntime.TryStart("does_not_exist", 0, "greenfields", out string why) || why == null) return "unknown challenge must fail";
            if (!ChallengeRuntime.IsActive && ChallengeRuntime.TryStart("surv_ruins", 0, "greenfields", out why)) { ChallengeRuntime.Abort("self-test"); return "starting in the wrong arena must fail"; }
            return null;
        }

        private static string EndgameTest()
        {
            foreach (EndgameDef d in EndgameState.Defs) { if (d.reqs == null || d.reqs.Length == 0) return d.id + " has no requirements"; foreach (EndgameReq r in d.reqs) try { ExtendedRuntime.Metric(r.metric); } catch (Exception e) { return d.id + ": " + e.Message; } }
            return null;
        }

        private static string SaveTest()
        {
            SavedExtended s = ExtendedSave.Export(); string json = JsonConvert.SerializeObject(s); SavedExtended back = JsonConvert.DeserializeObject<SavedExtended>(json);
            if (back == null || back.gear.Count != s.gear.Count || back.pets.Count != s.pets.Count) return "round trip changed counts";
            if (JsonConvert.SerializeObject(back) != json) return "round trip is not stable";
            return null;
        }
    }
}
#endif
