#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Saving;
using InfinityForge.Weapons;
using Newtonsoft.Json;

namespace InfinityForge.Automation
{
    /// <summary>
    /// DEVELOPER TOOL: checks the permanent facility upgrades (Task 6.7B): costs and scaling, insufficient money,
    /// maximum levels, the accuracy cap and respawn minimum, independent capacity upgrades, hand-computed income with
    /// each upgrade, settling at the old rate before a purchase, online and offline income using the same rate,
    /// the before/after preview, and save round trips (older saves, over-limit levels, unknown ids, damaged values).
    /// Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class FacilityUpgradesSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, double actual, double expected, double tolerance = 1e-9)
            {
                if (Math.Abs(actual - expected) <= tolerance) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }

            void CheckTrue(string name, bool condition)
            {
                if (condition) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}");
            }

            void CheckResult(string name, RangeResult actual, RangeResult expected)
            {
                if (actual == expected) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}: got {actual}, expected {expected}");
            }

            List<TargetDefinition> targets = TargetDefinition.DefaultTargets();
            TargetDefinition Find(string id) => targets.Find(t => t.id == id);
            WeaponInstance W(string id, double damage = 40d, double rate = 5d) => new WeaponInstance(id, "pistol", Rarity.Common, 1, damage, rate, 0.5, 0.5);

            ShootingRangeFacility NewFacility(Wallet wallet, RangeSettings settings = null, bool armed = true)
            {
                int counter = 0;
                var facility = new ShootingRangeFacility(settings ?? RangeSettings.Default(), () => "id" + (++counter));
                facility.TryUnlock(10, wallet);
                if (armed)
                {
                    var inv = new WeaponInventory(5);
                    inv.TryAdd(W("w"));
                    facility.TryAssignWeapon(facility.Robots[0].Id, "w", inv, new EquipmentSlots());
                }
                return facility;
            }

            void BuyMany(ShootingRangeFacility f, UpgradeKind kind, Wallet w, int count)
            {
                for (int i = 0; i < count; i++) f.TryBuyUpgrade(kind, w);
            }

            var rich = new Wallet();
            rich.SetBalance(1e18);

            // 1. Defaults match the approved values.
            ShootingRangeFacility f0 = NewFacility(rich);
            FacilityUpgrades up = f0.Upgrades;
            Check("six upgrades defined", up.Definitions.Count, 6);
            Check("rewards base cost", up.Find(UpgradeKind.TargetRewards).baseCost, 15000);
            Check("rewards max level", up.Find(UpgradeKind.TargetRewards).maxLevel, 50);
            Check("respawn base cost", up.Find(UpgradeKind.FasterRespawn).baseCost, 10000);
            Check("respawn max level", up.Find(UpgradeKind.FasterRespawn).maxLevel, 25);
            Check("accuracy base cost", up.Find(UpgradeKind.RobotAccuracy).baseCost, 5000);
            Check("accuracy max level", up.Find(UpgradeKind.RobotAccuracy).maxLevel, 35);
            Check("fire rate base cost", up.Find(UpgradeKind.RobotFireRate).baseCost, 7500);
            Check("fire rate max level", up.Find(UpgradeKind.RobotFireRate).maxLevel, 50);
            Check("lane capacity base cost", up.Find(UpgradeKind.LaneCapacity).baseCost, 100000);
            Check("robot capacity base cost", up.Find(UpgradeKind.RobotCapacity).baseCost, 75000);
            Check("performance scaling", up.Find(UpgradeKind.TargetRewards).costMultiplier, 1.25);
            Check("capacity scaling", up.Find(UpgradeKind.LaneCapacity).costMultiplier, 1.5);
            Check("starts at level 0", up.GetLevel(UpgradeKind.TargetRewards), 0);
            Check("no upgrades: accuracy is the base", f0.EffectiveAccuracy, 0.6);
            Check("no upgrades: capacity is the base", f0.MaxLanes, 10);

            // 2. Costs scale 1.25x (performance) and 1.5x (capacity), rounded to whole money.
            var cw = new Wallet();
            cw.SetBalance(1e18);
            ShootingRangeFacility fc = NewFacility(cw);
            Check("rewards level 1 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.TargetRewards)), 15000);
            fc.TryBuyUpgrade(UpgradeKind.TargetRewards, cw);
            Check("rewards level 2 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.TargetRewards)), 18750);
            fc.TryBuyUpgrade(UpgradeKind.TargetRewards, cw);
            Check("rewards level 3 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.TargetRewards)), 23438);
            Check("lane capacity level 1 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.LaneCapacity)), 100000);
            fc.TryBuyUpgrade(UpgradeKind.LaneCapacity, cw);
            Check("lane capacity level 2 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.LaneCapacity)), 150000);
            fc.TryBuyUpgrade(UpgradeKind.LaneCapacity, cw);
            Check("lane capacity level 3 cost", fc.Upgrades.NextCost(fc.Upgrades.Find(UpgradeKind.LaneCapacity)), 225000);

            // 3. Purchases: money is spent exactly once, failures change nothing and cost nothing.
            var tight = new Wallet();
            tight.SetBalance(1e9);
            ShootingRangeFacility ft = NewFacility(tight);
            tight.SetBalance(14999d);
            int changes = 0;
            ft.Changed += () => changes++;
            CheckResult("not enough money", ft.TryBuyUpgrade(UpgradeKind.TargetRewards, tight), RangeResult.NotEnoughMoney);
            Check("failed purchase costs nothing", tight.Balance, 14999);
            Check("failed purchase: level unchanged", ft.Upgrades.GetLevel(UpgradeKind.TargetRewards), 0);
            Check("failed purchase: no change event", changes, 0);
            tight.SetBalance(15000d);
            CheckResult("exact money works", ft.TryBuyUpgrade(UpgradeKind.TargetRewards, tight), RangeResult.Success);
            Check("spent exactly the cost", tight.Balance, 0);
            Check("level 1", ft.Upgrades.GetLevel(UpgradeKind.TargetRewards), 1);
            Check("one change event", changes, 1);
            CheckResult("null wallet", ft.TryBuyUpgrade(UpgradeKind.FasterRespawn, null), RangeResult.NotEnoughMoney);
            CheckResult("locked facility", new ShootingRangeFacility(RangeSettings.Default()).TryBuyUpgrade(UpgradeKind.TargetRewards, rich), RangeResult.FacilityLocked);

            // 4. Effects (additive) and hand-computed income. Paper target, damage 40, 5 shots/s, accuracy 60%: 0.75 money/s.
            var w4 = new Wallet();
            w4.SetBalance(1e18);
            ShootingRangeFacility f4 = NewFacility(w4);
            var prod4 = new RangeProduction(f4, Find, w4, () => 0d, () => 1000000L);
            Check("hand-computed base income", prod4.MoneyPerSecond, 0.75, 1e-9);

            BuyMany(f4, UpgradeKind.TargetRewards, w4, 1);
            Check("rewards L1 income (+5%)", prod4.MoneyPerSecond, 0.7875, 1e-9);
            BuyMany(f4, UpgradeKind.TargetRewards, w4, 2);
            Check("rewards L3 multiplier is additive 1.15", f4.Modifiers.RewardMultiplier, 1.15);

            var f4b = NewFacility(w4);
            var prod4b = new RangeProduction(f4b, Find, w4, () => 0d, () => 1000000L);
            BuyMany(f4b, UpgradeKind.FasterRespawn, w4, 10);
            Check("respawn L10 multiplier (-20%)", f4b.Modifiers.RespawnTimeMultiplier, 0.8);
            Check("respawn L10 income", prod4b.MoneyPerSecond, 2d / (2d / 3d + 1.6d), 1e-9);

            var f4c = NewFacility(w4);
            var prod4c = new RangeProduction(f4c, Find, w4, () => 0d, () => 1000000L);
            BuyMany(f4c, UpgradeKind.RobotAccuracy, w4, 10);
            Check("accuracy L10 effective", f4c.EffectiveAccuracy, 0.7, 1e-9);
            Check("accuracy L10 income", prod4c.MoneyPerSecond, 2d / (2d / 0.7 / 5d + 2d), 1e-9);

            var f4d = NewFacility(w4);
            var prod4d = new RangeProduction(f4d, Find, w4, () => 0d, () => 1000000L);
            BuyMany(f4d, UpgradeKind.RobotFireRate, w4, 2);
            Check("fire rate L2 multiplier (+10%)", f4d.Modifiers.FireRateMultiplier, 1.1);
            Check("fire rate L2 income", prod4d.MoneyPerSecond, 2d / (2d / 0.6d / 5.5d + 2d), 1e-9);
            Check("no facility damage bonus", f4d.Modifiers.DamageMultiplier, 1d);

            // 5. Maximum levels and the safety limits.
            var w5 = new Wallet();
            w5.SetBalance(1e30);
            ShootingRangeFacility f5 = NewFacility(w5);
            BuyMany(f5, UpgradeKind.RobotAccuracy, w5, 35);
            Check("accuracy max level reached", f5.Upgrades.GetLevel(UpgradeKind.RobotAccuracy), 35);
            Check("accuracy reaches the 95% cap", f5.EffectiveAccuracy, 0.95, 1e-9);
            double balanceAtMax = w5.Balance;
            CheckResult("buying past the maximum level", f5.TryBuyUpgrade(UpgradeKind.RobotAccuracy, w5), RangeResult.AtMaxLevel);
            Check("max level purchase costs nothing", w5.Balance, balanceAtMax);
            Check("max level stays", f5.Upgrades.GetLevel(UpgradeKind.RobotAccuracy), 35);

            BuyMany(f5, UpgradeKind.FasterRespawn, w5, 25);
            Check("respawn max level reduces 50%", f5.Modifiers.RespawnTimeMultiplier, 0.5, 1e-9);
            BuyMany(f5, UpgradeKind.TargetRewards, w5, 60);
            Check("rewards stop at level 50", f5.Upgrades.GetLevel(UpgradeKind.TargetRewards), 50);
            Check("rewards L50 multiplier", f5.Modifiers.RewardMultiplier, 3.5, 1e-9);

            // A config that would exceed the safety limits is held back by them.
            var wild = new List<UpgradeDefinition>
            {
                new UpgradeDefinition { id = "acc", kind = UpgradeKind.RobotAccuracy, baseCost = 1, costMultiplier = 1, effectPerLevel = 0.1, maxLevel = 100 },
                new UpgradeDefinition { id = "resp", kind = UpgradeKind.FasterRespawn, baseCost = 1, costMultiplier = 1, effectPerLevel = 0.2, maxLevel = 100 },
            };
            var wildSettings = new RangeSettings(10, 25000d, 1, 1, 0.6d, 25000d, 50000d, 1.5d, 1.5d, 10, 10, "paper", 12d, 1d, wild, 0.95d, 0.1d);
            ShootingRangeFacility fw = NewFacility(w5, wildSettings);
            BuyMany(fw, UpgradeKind.RobotAccuracy, w5, 20);
            BuyMany(fw, UpgradeKind.FasterRespawn, w5, 20);
            CheckTrue("accuracy never above the cap", fw.EffectiveAccuracy <= 0.95 + 1e-12);
            Check("accuracy limited exactly to the cap", fw.EffectiveAccuracy, 0.95, 1e-9);
            Check("respawn never below 10% of base", fw.Modifiers.RespawnTimeMultiplier, 0.1, 1e-9);
            CheckTrue("missing upgrade kinds have no effect", fw.Modifiers.RewardMultiplier == 1d && fw.Modifiers.FireRateMultiplier == 1d);

            // Invalid config numbers are repaired.
            var bad = new List<UpgradeDefinition>
            {
                new UpgradeDefinition { id = "a", kind = UpgradeKind.TargetRewards, baseCost = -5, costMultiplier = 0.2, effectPerLevel = double.NaN, maxLevel = -3 },
                new UpgradeDefinition { id = "a", kind = UpgradeKind.FasterRespawn },
                new UpgradeDefinition { id = "b", kind = UpgradeKind.TargetRewards },
                new UpgradeDefinition { id = " ", kind = UpgradeKind.RobotFireRate },
                null,
            };
            var badSettings = new RangeSettings(10, 25000d, 1, 1, 0.6d, 25000d, 50000d, 1.5d, 1.5d, 10, 10, "paper", 12d, 1d, bad, 5d, -1d);
            Check("only one valid definition survives", badSettings.Upgrades.Count, 1);
            Check("negative cost repaired", badSettings.Upgrades[0].baseCost, 0);
            Check("scaling below 1 repaired", badSettings.Upgrades[0].costMultiplier, 1);
            Check("NaN effect repaired", badSettings.Upgrades[0].effectPerLevel, 0);
            Check("negative max level repaired", badSettings.Upgrades[0].maxLevel, 0);
            Check("accuracy cap clamped", badSettings.AccuracyCap, 1);
            Check("respawn minimum clamped", badSettings.MinRespawnFraction, 0);

            // 6. Capacity upgrades are independent and add no lanes or robots.
            var w6 = new Wallet();
            w6.SetBalance(1e18);
            ShootingRangeFacility f6 = NewFacility(w6);
            for (int i = 0; i < 9; i++) f6.TryBuyLane(w6); // 1 + 9 = 10 lanes (the base maximum)
            Check("ten lanes", f6.LaneCount, 10);
            CheckResult("eleventh lane blocked", f6.TryBuyLane(w6), RangeResult.AtMaxCapacity);
            CheckResult("lane capacity upgrade", f6.TryBuyUpgrade(UpgradeKind.LaneCapacity, w6), RangeResult.Success);
            Check("maximum lanes +5", f6.MaxLanes, 15);
            Check("maximum robots unchanged", f6.MaxRobots, 10);
            Check("no lane was added", f6.LaneCount, 10);
            Check("no robot was added", f6.RobotCount, 1);
            CheckResult("eleventh lane now works", f6.TryBuyLane(w6), RangeResult.Success);
            for (int i = 0; i < 9; i++) f6.TryBuyRobot(w6); // 1 + 9 = 10 robots
            CheckResult("eleventh robot blocked", f6.TryBuyRobot(w6), RangeResult.AtMaxCapacity);
            CheckResult("robot capacity upgrade", f6.TryBuyUpgrade(UpgradeKind.RobotCapacity, w6), RangeResult.Success);
            Check("maximum robots +5", f6.MaxRobots, 15);
            Check("lane maximum unchanged by robot upgrade", f6.MaxLanes, 15);
            CheckResult("preview matches: lane", RangeProjection.PreviewBuyLane(f6, 1e18), RangeResult.Success);
            BuyMany(f6, UpgradeKind.LaneCapacity, w6, 20);
            Check("lane capacity stops at level 8", f6.Upgrades.GetLevel(UpgradeKind.LaneCapacity), 8);
            Check("lane maximum at level 8", f6.MaxLanes, 50);

            // 7. Settling: time before a purchase is paid at the OLD rate.
            var w7 = new Wallet();
            w7.SetBalance(1e18);
            double clock = 0d;
            ShootingRangeFacility f7 = NewFacility(w7, null, false);
            var inv7 = new WeaponInventory(5);
            inv7.TryAdd(W("w"));
            var prod7 = new RangeProduction(f7, Find, w7, () => clock, () => 1000000L);
            f7.TryAssignWeapon(f7.Robots[0].Id, "w", inv7, new EquipmentSlots());
            double oldRate = prod7.MoneyPerSecond;
            Check("old rate", oldRate, 0.75);
            clock = 30d;
            f7.TryBuyUpgrade(UpgradeKind.TargetRewards, w7);
            Check("30 s paid at the old rate", prod7.PendingMoney, oldRate * 30d, 1e-6);
            Check("new rate applies afterwards", prod7.MoneyPerSecond, oldRate * 1.05, 1e-9);
            clock = 40d;
            prod7.Flush();
            Check("next 10 s paid at the new rate", prod7.PendingMoney + prod7.Statistics.LifetimeEarnings, oldRate * 30d + oldRate * 1.05 * 10d, 1e-6);

            // 8. Online, offline, weapon comparison and target comparison all use the same rate.
            var w8 = new Wallet();
            w8.SetBalance(1e18);
            ShootingRangeFacility f8 = NewFacility(w8);
            BuyMany(f8, UpgradeKind.TargetRewards, w8, 7);
            BuyMany(f8, UpgradeKind.FasterRespawn, w8, 5);
            BuyMany(f8, UpgradeKind.RobotAccuracy, w8, 12);
            BuyMany(f8, UpgradeKind.RobotFireRate, w8, 9);
            long utc = 2000000L;
            var prod8 = new RangeProduction(f8, Find, w8, () => 0d, () => utc);
            double rate8 = prod8.MoneyPerSecond;
            RangeRobot robot8 = f8.Robots[0];
            Check("robot income equals the production rate", prod8.GetRobotMoneyPerSecond(robot8), rate8);
            Check("total projection equals the production rate", RangeProjection.TotalIncome(f8, Find, f8.Modifiers), rate8);
            Check("weapon projection equals production", RangeProjection.Income(robot8.Weapon, f8, Find("paper")), rate8);
            List<TargetOption> evaluated = RangeProjection.EvaluateTargets(targets, robot8.Weapon, f8.BaseAccuracy, f8.IsTargetUnlocked, f8.Modifiers);
            Check("target projection equals production", evaluated[0].Income, rate8);
            List<WeaponOption> ranked = RangeProjection.RankWeapons(new List<WeaponInstance> { robot8.Weapon }, f8.BaseAccuracy, Find("paper"), null, true, null, f8.Modifiers);
            Check("picker projection equals production", ranked[0].Income, rate8);

            prod8.ImportSnapshot(new ProductionSnapshot(0d, utc - 7200L, 0d));
            OfflineAward award = prod8.SettleOffline();
            CheckTrue("offline award processed", award.Processed);
            Check("offline pays the same rate (2 h)", award.MoneyEarned, Math.Floor(rate8 * 7200d + 1e-9), 1e-9);

            // 9. The before / after preview.
            var w9 = new Wallet();
            w9.SetBalance(1e18);
            ShootingRangeFacility f9 = NewFacility(w9);
            double before9 = RangeProjection.TotalIncome(f9, Find, f9.Modifiers);
            UpgradeIncomePreview rewards = RangeProjection.PreviewUpgrade(f9, Find, UpgradeKind.TargetRewards);
            CheckTrue("rewards preview applicable", rewards.Applicable);
            Check("preview before", rewards.Before, before9);
            Check("preview after (+5%)", rewards.After, before9 * 1.05, 1e-9);
            CheckTrue("preview has a percent", rewards.Change.HasPercent);
            Check("preview percent", rewards.Change.Percent, 5d, 1e-9);
            Check("preview difference", rewards.Change.Difference, before9 * 0.05, 1e-9);
            double balance9 = w9.Balance;
            RangeProjection.PreviewUpgrade(f9, Find, UpgradeKind.RobotFireRate);
            Check("preview changes nothing: level", f9.Upgrades.GetLevel(UpgradeKind.TargetRewards), 0);
            Check("preview changes nothing: money", w9.Balance, balance9);
            CheckTrue("capacity preview not applicable", !RangeProjection.PreviewUpgrade(f9, Find, UpgradeKind.LaneCapacity).Applicable);
            ShootingRangeFacility unarmed = NewFacility(w9, null, false);
            UpgradeIncomePreview none = RangeProjection.PreviewUpgrade(unarmed, Find, UpgradeKind.TargetRewards);
            CheckTrue("no armed robot: no percent (no division by zero)", none.Applicable && !none.Change.HasPercent && none.After == 0d);
            BuyMany(f9, UpgradeKind.TargetRewards, w9, 50);
            CheckTrue("maxed upgrade preview not applicable", !RangeProjection.PreviewUpgrade(f9, Find, UpgradeKind.TargetRewards).Applicable);
            Check("preview with respawn raises income", RangeProjection.PreviewUpgrade(f9, Find, UpgradeKind.FasterRespawn).Change.Difference > 0d ? 1 : 0, 1);

            // 10. Saving: version 3 compatible, older saves start at zero, nothing owned is destroyed.
            var w10 = new Wallet();
            w10.SetBalance(1e18);
            ShootingRangeFacility f10 = NewFacility(w10);
            BuyMany(f10, UpgradeKind.TargetRewards, w10, 4);
            BuyMany(f10, UpgradeKind.RobotAccuracy, w10, 6);
            BuyMany(f10, UpgradeKind.LaneCapacity, w10, 2);
            SavedShootingRange saved10 = ShootingRangeSaveMapper.ToSaved(f10.ExportState());
            SavedShootingRange fromFile = JsonConvert.DeserializeObject<SavedShootingRange>(JsonConvert.SerializeObject(saved10));
            var restored = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("restore succeeds", restored.RestoreState(ShootingRangeSaveMapper.FromSaved(fromFile), out string problem));
            Check("rewards level kept", restored.Upgrades.GetLevel(UpgradeKind.TargetRewards), 4);
            Check("accuracy level kept", restored.Upgrades.GetLevel(UpgradeKind.RobotAccuracy), 6);
            Check("lane capacity level kept", restored.Upgrades.GetLevel(UpgradeKind.LaneCapacity), 2);
            Check("capacity applies after load", restored.MaxLanes, 20);
            Check("effective accuracy after load", restored.EffectiveAccuracy, 0.66, 1e-9);
            Check("unbought level is 0", restored.Upgrades.GetLevel(UpgradeKind.FasterRespawn), 0);
            Check("next cost continues after load", restored.Upgrades.NextCost(restored.Upgrades.Find(UpgradeKind.TargetRewards)), f10.Upgrades.NextCost(f10.Upgrades.Find(UpgradeKind.TargetRewards)));

            SavedShootingRange old = JsonConvert.DeserializeObject<SavedShootingRange>(
                "{\"unlocked\":true,\"laneIds\":[\"l1\"],\"robots\":[{\"id\":\"r1\",\"laneId\":\"l1\",\"targetId\":\"paper\"}],\"unlockedTargetIds\":[],\"additionalLanesPurchased\":0,\"additionalRobotsPurchased\":0}");
            var fOld = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("older save restores", fOld.RestoreState(ShootingRangeSaveMapper.FromSaved(old), out problem));
            Check("older save: all upgrades 0", fOld.Upgrades.GetLevel(UpgradeKind.TargetRewards) + fOld.Upgrades.GetLevel(UpgradeKind.LaneCapacity), 0);

            // Over-limit levels (config lowered later), unknown ids, damaged values.
            var tampered = new SavedShootingRange { unlocked = true };
            tampered.laneIds.Add("l1");
            tampered.upgrades = new List<SavedUpgradeLevel>
            {
                new SavedUpgradeLevel { id = "robot_accuracy", level = 50 },   // above the max level 35
                new SavedUpgradeLevel { id = "legacy_thing", level = 3 },      // not in the config
                new SavedUpgradeLevel { id = "target_rewards", level = -4 },   // damaged
                new SavedUpgradeLevel { id = "faster_respawn", level = 3 },
                new SavedUpgradeLevel { id = "faster_respawn", level = 9 },    // duplicate: the higher one wins
                new SavedUpgradeLevel { id = "lane_capacity", level = int.MaxValue }, // absurd: clamped
                null,
                new SavedUpgradeLevel { id = " ", level = 5 },
            };
            var fT = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("tampered save restores", fT.RestoreState(ShootingRangeSaveMapper.FromSaved(tampered), out problem));
            Check("over-limit level is kept, not reduced", fT.Upgrades.GetLevel(UpgradeKind.RobotAccuracy), 50);
            Check("over-limit accuracy still capped", fT.EffectiveAccuracy, 0.95, 1e-9);
            CheckTrue("over-limit upgrade counts as maxed", fT.Upgrades.IsMaxed(fT.Upgrades.Find(UpgradeKind.RobotAccuracy)));
            Check("negative level repaired to 0", fT.Upgrades.GetLevel(UpgradeKind.TargetRewards), 0);
            Check("duplicate keeps the higher level", fT.Upgrades.GetLevel(UpgradeKind.FasterRespawn), 9);
            Check("absurd level clamped", fT.Upgrades.GetLevel(UpgradeKind.LaneCapacity), FacilityUpgrades.MaxSupportedLevel);
            SavedShootingRange again = ShootingRangeSaveMapper.ToSaved(fT.ExportState());
            bool legacyKept = false;
            foreach (SavedUpgradeLevel entry in again.upgrades) if (entry.id == "legacy_thing" && entry.level == 3) legacyKept = true;
            CheckTrue("unknown upgrade id is written back", legacyKept);
            var wT = new Wallet();
            wT.SetBalance(1e18);
            ShootingRangeFacility fBuy = NewFacility(wT);
            fBuy.RestoreState(ShootingRangeSaveMapper.FromSaved(tampered), out problem);
            CheckResult("cannot buy beyond the maximum after restoring over-limit", fBuy.TryBuyUpgrade(UpgradeKind.RobotAccuracy, wT), RangeResult.AtMaxLevel);

            // Reset (a reload) clears the levels.
            f10.Reset();
            Check("reset clears levels", f10.Upgrades.GetLevel(UpgradeKind.TargetRewards), 0);
            Check("reset restores base capacity", f10.MaxLanes, 10);

            report = failed == 0
                ? $"Facility upgrades self-test: all {passed} checks passed."
                : $"Facility upgrades self-test: {passed} passed, {failed} failed.\n{text}";

            prod4.Dispose(); prod4b.Dispose(); prod4c.Dispose(); prod4d.Dispose(); prod7.Dispose(); prod8.Dispose();
            return failed == 0;
        }
    }
}
#endif
