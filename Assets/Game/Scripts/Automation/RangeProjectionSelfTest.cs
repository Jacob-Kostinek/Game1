#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Weapons;

namespace InfinityForge.Automation
{
    /// <summary>
    /// DEVELOPER TOOL: checks the read-only projections behind the Shooting Range page (Task 6.6): projected income
    /// equals what production really pays, replacement percentages (including a zero current income), the picker's
    /// ordering and exclusions, best target highlighting, overview counts and purchase previews, and that
    /// projecting never changes anything. Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class RangeProjectionSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, double actual, double expected)
            {
                if (Math.Abs(actual - expected) <= 1e-9) { passed++; return; }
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

            WeaponInstance W(string id, double damage, double rate = 4d, Rarity rarity = Rarity.Common, int level = 1)
                => new WeaponInstance(id, "pistol", rarity, level, damage, rate, 0.5, 0.5);

            List<TargetDefinition> targets = TargetDefinition.DefaultTargets();
            TargetDefinition paper = targets[0], wooden = targets[1], steel = targets[2];
            const double accuracy = 0.6d;

            // 1. Projection is the same number production pays.
            var wallet = new Wallet();
            wallet.SetBalance(1000000000d);
            int counter = 0;
            var facility = new ShootingRangeFacility(RangeSettings.Default(), () => "id" + (++counter));
            facility.TryUnlock(10, wallet);
            facility.TryBuyLane(wallet);
            facility.TryBuyRobot(wallet);
            var production = new RangeProduction(facility, id => targets.Find(t => t.id == id), wallet,
                () => 0d, () => 1000000L);

            WeaponInstance strong = W("strong", 40d, 5d);
            var inv = new WeaponInventory(10);
            inv.TryAdd(strong);
            var slots = new EquipmentSlots();
            facility.TryAssignWeapon(facility.Robots[0].Id, "strong", inv, slots);

            double projected = RangeProjection.Income(strong, accuracy, paper);
            Check("projection equals production's robot income", projected, production.GetRobotMoneyPerSecond(facility.Robots[0]));
            CheckTrue("projection is positive", projected > 0d);
            Check("projection without weapon", RangeProjection.Income(null, accuracy, paper), 0d);
            Check("projection without target", RangeProjection.Income(strong, accuracy, null), 0d);
            Check("zero damage weapon pays nothing", RangeProjection.Income(W("z", 0d), accuracy, paper), 0d);

            // 2. Income change: difference, percent, zero current income.
            IncomeChange up = RangeProjection.Compare(10d, 15d);
            Check("difference", up.Difference, 5d);
            CheckTrue("has percent", up.HasPercent);
            Check("percent up", up.Percent, 50d);
            IncomeChange down = RangeProjection.Compare(20d, 5d);
            Check("percent down", down.Percent, -75d);
            IncomeChange fromZero = RangeProjection.Compare(0d, 7d);
            CheckTrue("zero current has no percent", !fromZero.HasPercent);
            Check("zero current difference", fromZero.Difference, 7d);
            Check("zero current percent is 0, not infinity", fromZero.Percent, 0d);
            CheckTrue("zero to zero no percent", !RangeProjection.Compare(0d, 0d).HasPercent);

            // 3. Assignable weapons: no equipped weapon, nothing assigned elsewhere.
            WeaponInstance a = W("a", 10d), b = W("b", 30d), c = W("c", 20d), eq = W("eq", 99d);
            var pool = new List<WeaponInstance> { a, b, c, eq };
            List<WeaponInstance> assignable = RangeProjection.AssignableWeapons(pool, "eq", id => id == "c");
            CheckTrue("equipped excluded", !assignable.Contains(eq));
            CheckTrue("assigned elsewhere excluded", !assignable.Contains(c));
            Check("assignable count", assignable.Count, 2);
            Check("null inventory is empty", RangeProjection.AssignableWeapons(null, null, null).Count, 0);

            // 4. Ordering: income desc by default; reuses InventorySorter otherwise; nothing mutated.
            var cands = new List<WeaponInstance> { a, b, c };
            List<WeaponOption> byIncome = RangeProjection.RankWeapons(cands, accuracy, paper, null, true, null);
            CheckTrue("default order is income, highest first", byIncome[0].Weapon == b && byIncome[1].Weapon == c && byIncome[2].Weapon == a);
            CheckTrue("income is non-increasing", byIncome[0].Income >= byIncome[1].Income && byIncome[1].Income >= byIncome[2].Income);
            List<WeaponOption> ascending = RangeProjection.RankWeapons(cands, accuracy, paper, null, false, null);
            CheckTrue("ascending reverses", ascending[0].Weapon == a && ascending[2].Weapon == b);
            WeaponInstance lvl5 = W("l5", 10d, 4d, Rarity.Common, 5), lvl9 = W("l9", 10d, 4d, Rarity.Common, 9);
            List<WeaponOption> byLevel = RangeProjection.RankWeapons(new List<WeaponInstance> { lvl5, lvl9 }, accuracy, paper,
                InventorySortKey.ItemLevel, true, null);
            CheckTrue("item level sort reused", byLevel[0].Weapon == lvl9);
            CheckTrue("options carry income", Math.Abs(byLevel[0].Income - RangeProjection.Income(lvl9, accuracy, paper)) < 1e-12);
            CheckTrue("inputs not reordered", cands[0] == a && cands[1] == b && cands[2] == c);
            WeaponInstance tie1 = W("t1", 10d), tie2 = W("t2", 10d);
            List<WeaponOption> ties = RangeProjection.RankWeapons(new List<WeaponInstance> { tie1, tie2 }, accuracy, paper, null, true, null);
            CheckTrue("equal income: newest first", ties[0].Weapon == tie2);
            Check("empty candidates", RangeProjection.RankWeapons(new List<WeaponInstance>(), accuracy, paper, null, true, null).Count, 0);

            // 5. Targets: best is the unlocked one with the highest income; locked never best.
            Func<TargetDefinition, bool> onlyPaper = t => t.id == "paper";
            List<TargetOption> t1 = RangeProjection.EvaluateTargets(targets, strong, accuracy, onlyPaper);
            Check("three targets listed", t1.Count, 3);
            CheckTrue("only paper unlocked", t1[0].Unlocked && !t1[1].Unlocked && !t1[2].Unlocked);
            CheckTrue("paper is best when it is the only unlocked", t1[0].IsBest && !t1[1].IsBest && !t1[2].IsBest);
            Check("target income equals projection", t1[2].Income, RangeProjection.Income(strong, accuracy, steel));

            Func<TargetDefinition, bool> allOpen = t => true;
            List<TargetOption> t2 = RangeProjection.EvaluateTargets(targets, strong, accuracy, allOpen);
            int bestCount = 0, bestIndex = -1;
            double maxIncome = 0d;
            for (int i = 0; i < t2.Count; i++)
            {
                if (t2[i].IsBest) { bestCount++; bestIndex = i; }
                if (t2[i].Income > maxIncome) maxIncome = t2[i].Income;
            }
            Check("exactly one best", bestCount, 1);
            CheckTrue("best has the highest income", bestIndex >= 0 && Math.Abs(t2[bestIndex].Income - maxIncome) < 1e-12);
            List<TargetOption> t3 = RangeProjection.EvaluateTargets(targets, null, accuracy, allOpen);
            CheckTrue("no weapon: no best, no income", !t3[0].IsBest && !t3[1].IsBest && !t3[2].IsBest && t3[0].Income == 0d);
            Check("null targets", RangeProjection.EvaluateTargets(null, strong, accuracy, allOpen).Count, 0);
            // A weapon too weak to hurt armored steel pays little there; wooden vs steel can differ, but a locked best is never marked.
            List<TargetOption> t4 = RangeProjection.EvaluateTargets(targets, strong, accuracy, t => t.id != "steel" && t.id != "wooden" ? true : t.id == "wooden");
            CheckTrue("locked steel never best", !t4[2].IsBest);

            // 6. Overview counts.
            FacilityOverview o = RangeProjection.Summarize(facility, production);
            Check("lanes", o.Lanes, 2);
            Check("robots", o.Robots, 2);
            Check("producing", o.ProducingRobots, 1);
            Check("robots without weapon", o.RobotsWithoutWeapon, 1);
            Check("empty lanes", o.EmptyLanes, 0);
            Check("income per second", o.IncomePerSecond, production.MoneyPerSecond);
            Check("income per hour", o.IncomePerHour, o.IncomePerSecond * 3600d);
            Check("max lanes", o.MaxLanes, facility.Settings.MaxLanes);
            CheckResult("buy lane preview with money", RangeProjection.PreviewBuyLane(facility, 1e12), RangeResult.Success);
            facility.TryBuyLane(wallet);
            FacilityOverview o2 = RangeProjection.Summarize(facility, production);
            Check("a bought lane is an empty lane", o2.EmptyLanes, 1);
            Check("empty lane is not a robot without weapon", o2.RobotsWithoutWeapon, 1);
            FacilityOverview locked = RangeProjection.Summarize(new ShootingRangeFacility(RangeSettings.Default()), null);
            Check("locked overview is empty", locked.Lanes + locked.Robots + locked.ProducingRobots, 0);

            // 7. Purchase previews match what the real purchase answers (without buying).
            CheckResult("lane: no money", RangeProjection.PreviewBuyLane(facility, 0d), RangeResult.NotEnoughMoney);
            CheckResult("robot: free lane and money", RangeProjection.PreviewBuyRobot(facility, 1e12), RangeResult.Success);
            CheckResult("robot: no money", RangeProjection.PreviewBuyRobot(facility, 0d), RangeResult.NotEnoughMoney);
            facility.TryBuyRobot(wallet);
            CheckResult("robot: no free lane", RangeProjection.PreviewBuyRobot(facility, 1e12), RangeResult.NoFreeLane);
            var lockedF = new ShootingRangeFacility(RangeSettings.Default());
            CheckResult("locked lane preview", RangeProjection.PreviewBuyLane(lockedF, 1e12), RangeResult.FacilityLocked);
            CheckResult("locked robot preview", RangeProjection.PreviewBuyRobot(lockedF, 1e12), RangeResult.FacilityLocked);

            // Previews agree with the real purchases.
            double balanceBeforeBuy = wallet.Balance;
            RangeResult preview = RangeProjection.PreviewBuyLane(facility, wallet.Balance);
            CheckResult("preview equals real result", facility.TryBuyLane(wallet), preview);
            CheckTrue("only the real purchase spent money", wallet.Balance < balanceBeforeBuy);

            // 8. Projecting never changes anything.
            double moneyBefore = wallet.Balance;
            int changed = 0;
            facility.Changed += () => changed++;
            RangeProjection.RankWeapons(cands, accuracy, paper, null, true, null);
            RangeProjection.EvaluateTargets(targets, strong, accuracy, allOpen);
            RangeProjection.Summarize(facility, production);
            Check("no facility change from projecting", changed, 0);
            Check("no money change from projecting", wallet.Balance, moneyBefore);
            production.Dispose();

            report = failed == 0
                ? $"Range projection self-test: all {passed} checks passed."
                : $"Range projection self-test: {passed} passed, {failed} failed.\n{text}";
            return failed == 0;
        }
    }
}
#endif
