#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Economy;

namespace InfinityForge.Automation
{
    /// <summary>
    /// DEVELOPER TOOL: checks the shooting range facility rules (Task 6.2) without a scene: purchases, level
    /// requirement, insufficient money, capacity, free lanes, duplicates, cost scaling, target selection, and
    /// that failed requests never change money or facility state. Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class ShootingRangeSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, double actual, double expected, double tolerance = 1e-6)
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

            // A summary of everything a request must not change when it fails.
            string Snapshot(ShootingRangeFacility f, Wallet w)
            {
                var sb = new StringBuilder();
                sb.Append(w.Balance).Append('|').Append(f.IsUnlocked).Append('|').Append(f.LaneCount).Append('|')
                  .Append(f.RobotCount).Append('|').Append(f.AdditionalLanesPurchased).Append('|').Append(f.AdditionalRobotsPurchased).Append('|');
                foreach (RangeLane lane in f.Lanes) sb.Append(lane.Id).Append(',');
                sb.Append('|');
                foreach (RangeRobot robot in f.Robots) sb.Append(robot.Id).Append(':').Append(robot.LaneId).Append(':').Append(robot.TargetId).Append(',');
                sb.Append('|');
                var targets = new List<string>(f.UnlockedTargetIds);
                targets.Sort(StringComparer.Ordinal);
                sb.Append(string.Join(",", targets));
                return sb.ToString();
            }

            ShootingRangeFacility NewFacility()
            {
                int counter = 0;
                return new ShootingRangeFacility(RangeSettings.Default(), () => "id" + (++counter));
            }

            Wallet WalletWith(double amount)
            {
                var w = new Wallet();
                w.SetBalance(amount);
                return w;
            }

            List<TargetDefinition> targetList = TargetDefinition.DefaultTargets();
            TargetDefinition paper = targetList[0], wooden = targetList[1], steel = targetList[2];

            // 1. Starting state.
            ShootingRangeFacility facility = NewFacility();
            Wallet wallet = WalletWith(1000000d);
            CheckTrue("start: locked", !facility.IsUnlocked);
            Check("start: lanes", facility.LaneCount, 0);
            Check("start: robots", facility.RobotCount, 0);
            Check("settings: required level", facility.Settings.RequiredCharacterLevel, 10);
            Check("settings: unlock cost", facility.Settings.UnlockCost, 25000);
            Check("settings: robot accuracy", facility.Settings.RobotAccuracy, 0.6);
            Check("settings: max lanes", facility.Settings.MaxLanes, 10);
            Check("settings: max robots", facility.Settings.MaxRobots, 10);

            // 2. Everything except unlocking is refused while the facility is locked, and costs nothing.
            string before = Snapshot(facility, wallet);
            CheckResult("locked: buy lane", facility.TryBuyLane(wallet), RangeResult.FacilityLocked);
            CheckResult("locked: buy robot", facility.TryBuyRobot(wallet), RangeResult.FacilityLocked);
            CheckResult("locked: unlock target", facility.TryUnlockTarget(wooden, wallet), RangeResult.FacilityLocked);
            CheckResult("locked: select target", facility.TrySelectTarget("x", paper), RangeResult.FacilityLocked);
            CheckTrue("locked: nothing changed", Snapshot(facility, wallet) == before);

            // 3. Character level too low (even with plenty of money).
            CheckResult("level 9", facility.TryUnlock(9, wallet), RangeResult.CharacterLevelTooLow);
            CheckResult("level 1", facility.TryUnlock(1, wallet), RangeResult.CharacterLevelTooLow);
            CheckTrue("level too low: nothing changed", Snapshot(facility, wallet) == before);

            // 4. Not enough money (level is fine).
            Wallet poor = WalletWith(24999d);
            string poorBefore = Snapshot(facility, poor);
            CheckResult("money 24,999", facility.TryUnlock(10, poor), RangeResult.NotEnoughMoney);
            CheckTrue("not enough money: nothing changed", Snapshot(facility, poor) == poorBefore);
            Check("not enough money: balance", poor.Balance, 24999);

            // 5. Successful unlock: exactly 25,000 at level 10.
            Wallet exact = WalletWith(25000d);
            CheckResult("unlock at level 10 with exactly 25,000", facility.TryUnlock(10, exact), RangeResult.Success);
            Check("unlock: money spent", exact.Balance, 0);
            CheckTrue("unlock: unlocked", facility.IsUnlocked);
            Check("unlock: lanes", facility.LaneCount, 1);
            Check("unlock: robots", facility.RobotCount, 1);
            Check("unlock: free lanes", facility.FreeLaneCount, 0);
            CheckTrue("unlock: robot starts on paper", facility.Robots[0].TargetId == "paper");
            CheckTrue("unlock: robot is in the lane", facility.Robots[0].LaneId == facility.Lanes[0].Id);
            CheckTrue("unlock: ids are set and different", !string.IsNullOrEmpty(facility.Lanes[0].Id)
                                                           && !string.IsNullOrEmpty(facility.Robots[0].Id)
                                                           && facility.Lanes[0].Id != facility.Robots[0].Id);

            // 6. No duplicate facility unlock (and no second charge).
            Wallet rich = WalletWith(1000000d);
            string unlockedBefore = Snapshot(facility, rich);
            CheckResult("duplicate unlock", facility.TryUnlock(50, rich), RangeResult.AlreadyUnlocked);
            CheckTrue("duplicate unlock: nothing changed", Snapshot(facility, rich) == unlockedBefore);

            // 7. Each robot needs its own lane: with one lane and one robot, another robot has no lane.
            CheckResult("no free lane", facility.TryBuyRobot(rich), RangeResult.NoFreeLane);
            CheckTrue("no free lane: nothing changed", Snapshot(facility, rich) == unlockedBefore);

            // 8. Lane cost scaling: first additional lane costs the base cost, then x1.5 each (rounded).
            double[] laneCosts = { 50000, 75000, 112500, 168750, 253125, 379688, 569531, 854297, 1281445 };
            Wallet bank = WalletWith(100000000d);
            ShootingRangeFacility range = NewFacility();
            range.TryUnlock(10, bank);
            for (int i = 0; i < laneCosts.Length; i++)
            {
                Check($"lane cost #{i + 1}", range.NextLaneCost, laneCosts[i]);
                double balanceBefore = bank.Balance;
                CheckResult($"buy lane #{i + 1}", range.TryBuyLane(bank), RangeResult.Success);
                Check($"lane #{i + 1} charged", balanceBefore - bank.Balance, laneCosts[i]);
            }
            Check("lanes after buying 9", range.LaneCount, 10);
            Check("empty lanes allowed", range.FreeLaneCount, 9);
            Check("additional lanes counted", range.AdditionalLanesPurchased, 9);

            // 9. Capacity: 10 lanes is the current maximum.
            string maxBefore = Snapshot(range, bank);
            CheckResult("lane at max capacity", range.TryBuyLane(bank), RangeResult.AtMaxCapacity);
            CheckTrue("lane at max: nothing changed", Snapshot(range, bank) == maxBefore);

            // 10. Robot cost scales independently of lanes: still the base cost after 9 lane purchases.
            double[] robotCosts = { 25000, 37500, 56250, 84375, 126563, 189844, 284766, 427148, 640723 };
            for (int i = 0; i < robotCosts.Length; i++)
            {
                Check($"robot cost #{i + 1}", range.NextRobotCost, robotCosts[i]);
                double balanceBefore = bank.Balance;
                CheckResult($"buy robot #{i + 1}", range.TryBuyRobot(bank), RangeResult.Success);
                Check($"robot #{i + 1} charged", balanceBefore - bank.Balance, robotCosts[i]);
            }
            Check("robots after buying 9", range.RobotCount, 10);
            var robotLanes = new HashSet<string>();
            foreach (RangeRobot robot in range.Robots) robotLanes.Add(robot.LaneId);
            Check("robots stand in different lanes", robotLanes.Count, 10);
            string robotMaxBefore = Snapshot(range, bank);
            CheckResult("robot at max capacity", range.TryBuyRobot(bank), RangeResult.AtMaxCapacity);
            CheckTrue("robot at max: nothing changed", Snapshot(range, bank) == robotMaxBefore);

            // 11. Not enough money for a lane or a robot changes nothing.
            ShootingRangeFacility poorRange = NewFacility();
            Wallet poorBank = WalletWith(25000d);
            poorRange.TryUnlock(10, poorBank);
            CheckResult("lane without money", poorRange.TryBuyLane(poorBank), RangeResult.NotEnoughMoney);
            poorBank.SetBalance(49999d);
            string almostBefore = Snapshot(poorRange, poorBank);
            CheckResult("lane with 49,999", poorRange.TryBuyLane(poorBank), RangeResult.NotEnoughMoney);
            CheckTrue("lane 49,999: nothing changed", Snapshot(poorRange, poorBank) == almostBefore);
            poorBank.SetBalance(1000000d);
            poorRange.TryBuyLane(poorBank);
            poorBank.SetBalance(24999d);
            string robotPoorBefore = Snapshot(poorRange, poorBank);
            CheckResult("robot with 24,999", poorRange.TryBuyRobot(poorBank), RangeResult.NotEnoughMoney);
            CheckTrue("robot 24,999: nothing changed", Snapshot(poorRange, poorBank) == robotPoorBefore);
            Check("poor range: robots unchanged", poorRange.RobotCount, 1);
            Check("poor range: lanes after one purchase", poorRange.LaneCount, 2);

            // 12. Targets: unlocks are permanent, shared, and charged once.
            ShootingRangeFacility f2 = NewFacility();
            Wallet w2 = WalletWith(1000000d);
            f2.TryUnlock(10, w2);
            f2.TryBuyLane(w2);
            f2.TryBuyRobot(w2);
            RangeRobot robotA = f2.Robots[0], robotB = f2.Robots[1];
            CheckTrue("paper is free", f2.IsTargetUnlocked(paper));
            CheckTrue("wooden starts locked", !f2.IsTargetUnlocked(wooden));
            CheckResult("select a locked target", f2.TrySelectTarget(robotA.Id, wooden), RangeResult.TargetNotUnlocked);
            CheckTrue("locked target not selected", robotA.TargetId == "paper");

            Wallet short10k = WalletWith(9999d);
            string targetBefore = Snapshot(f2, short10k);
            CheckResult("wooden without money", f2.TryUnlockTarget(wooden, short10k), RangeResult.NotEnoughMoney);
            CheckTrue("wooden without money: nothing changed", Snapshot(f2, short10k) == targetBefore);

            double w2Before = w2.Balance;
            CheckResult("unlock wooden", f2.TryUnlockTarget(wooden, w2), RangeResult.Success);
            Check("wooden charged 10,000", w2Before - w2.Balance, 10000);
            CheckTrue("wooden unlocked", f2.IsTargetUnlocked(wooden));
            string dupBefore = Snapshot(f2, w2);
            CheckResult("duplicate wooden", f2.TryUnlockTarget(wooden, w2), RangeResult.TargetAlreadyUnlocked);
            CheckResult("free paper cannot be bought", f2.TryUnlockTarget(paper, w2), RangeResult.TargetAlreadyUnlocked);
            CheckTrue("duplicate target: nothing changed", Snapshot(f2, w2) == dupBefore);
            CheckResult("unknown target", f2.TryUnlockTarget(null, w2), RangeResult.UnknownTarget);
            CheckResult("steel still locked for selection", f2.TrySelectTarget(robotA.Id, steel), RangeResult.TargetNotUnlocked);

            // 13. Robots choose targets independently; selecting costs nothing; new robots default to paper.
            double selectBefore = w2.Balance;
            CheckResult("robot A selects wooden", f2.TrySelectTarget(robotA.Id, wooden), RangeResult.Success);
            Check("selecting is free", w2.Balance, selectBefore);
            CheckTrue("robot A on wooden", robotA.TargetId == "wooden");
            CheckTrue("robot B still on paper", robotB.TargetId == "paper");
            CheckResult("unknown robot", f2.TrySelectTarget("nope", paper), RangeResult.UnknownRobot);
            CheckResult("select null target", f2.TrySelectTarget(robotA.Id, null), RangeResult.UnknownTarget);
            f2.TryBuyLane(w2);
            f2.TryBuyRobot(w2);
            CheckTrue("new robot defaults to paper", f2.Robots[2].TargetId == "paper");

            // 14. Save state round trip: same ids, same costs, nothing charged.
            FacilityState exported = f2.ExportState();
            var copy = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("restore succeeds", copy.RestoreState(exported, out string problem));
            CheckTrue("restore: no problem text", problem == null);
            Wallet untouched = WalletWith(777d);
            CheckTrue("restore: same snapshot", Snapshot(copy, untouched).Substring(Snapshot(copy, untouched).IndexOf('|'))
                                                == Snapshot(f2, untouched).Substring(Snapshot(f2, untouched).IndexOf('|')));
            Check("restore: next lane cost", copy.NextLaneCost, f2.NextLaneCost);
            Check("restore: next robot cost", copy.NextRobotCost, f2.NextRobotCost);
            Check("restore: wallet untouched", untouched.Balance, 777);
            CheckTrue("restore: robot A keeps wooden", copy.FindRobot(robotA.Id) != null && copy.FindRobot(robotA.Id).TargetId == "wooden");
            CheckTrue("restore: wooden still unlocked", copy.IsTargetUnlocked(wooden));
            CheckTrue("restore: steel still locked", !copy.IsTargetUnlocked(steel));

            // 15. Ids made by the real id factory are unique and survive a restore unchanged.
            var real = new ShootingRangeFacility(RangeSettings.Default());
            Wallet realWallet = WalletWith(100000000d);
            real.TryUnlock(10, realWallet);
            for (int i = 0; i < 4; i++) { real.TryBuyLane(realWallet); real.TryBuyRobot(realWallet); }
            var allIds = new HashSet<string>();
            foreach (RangeLane lane in real.Lanes) allIds.Add(lane.Id);
            foreach (RangeRobot robot in real.Robots) allIds.Add(robot.Id);
            Check("real ids are all different", allIds.Count, real.LaneCount + real.RobotCount);
            var realCopy = new ShootingRangeFacility(RangeSettings.Default());
            realCopy.RestoreState(real.ExportState(), out _);
            CheckTrue("real ids survive restore", realCopy.Lanes[3].Id == real.Lanes[3].Id && realCopy.Robots[3].Id == real.Robots[3].Id);

            // 16. Invalid saved states are refused and change nothing.
            ShootingRangeFacility guard = NewFacility();
            Wallet guardWallet = WalletWith(1000000d);
            guard.TryUnlock(10, guardWallet);
            string guardBefore = Snapshot(guard, guardWallet);

            FacilityState bad = guard.ExportState();
            bad.LaneIds.Add(bad.LaneIds[0]);
            CheckTrue("restore refuses duplicate lane ids", !guard.RestoreState(bad, out _));

            bad = guard.ExportState();
            bad.Robots[0].LaneId = "missing";
            CheckTrue("restore refuses a robot in a missing lane", !guard.RestoreState(bad, out _));

            bad = guard.ExportState();
            bad.LaneIds.Add("extra");
            bad.Robots.Add(new RobotState { Id = "r2", LaneId = bad.LaneIds[0], TargetId = "paper" });
            CheckTrue("restore refuses two robots in one lane", !guard.RestoreState(bad, out _));

            bad = guard.ExportState();
            bad.Robots.Add(new RobotState { Id = bad.Robots[0].Id, LaneId = "extra", TargetId = "paper" });
            bad.LaneIds.Add("extra");
            CheckTrue("restore refuses duplicate robot ids", !guard.RestoreState(bad, out _));

            bad = new FacilityState { Unlocked = false };
            bad.LaneIds.Add("x");
            CheckTrue("restore refuses a locked facility with lanes", !guard.RestoreState(bad, out _));
            CheckTrue("restore refuses null", !guard.RestoreState(null, out _));
            CheckTrue("refused restores changed nothing", Snapshot(guard, guardWallet) == guardBefore);

            // 17. Saved sizes above the current capacity are accepted (capacity can change between versions).
            FacilityState big = new FacilityState { Unlocked = true };
            for (int i = 0; i < 12; i++) big.LaneIds.Add("lane" + i);
            big.Robots.Add(new RobotState { Id = "robot0", LaneId = "lane0", TargetId = "paper" });
            CheckTrue("restore accepts more lanes than the current maximum", guard.RestoreState(big, out _));
            Check("restored lanes", guard.LaneCount, 12);
            CheckResult("still at capacity", guard.TryBuyLane(guardWallet), RangeResult.AtMaxCapacity);

            // 18. Reset returns to a locked, empty facility.
            guard.Reset();
            CheckTrue("reset: locked", !guard.IsUnlocked && guard.LaneCount == 0 && guard.RobotCount == 0);

            // 19. Settings are clamped to sane values.
            var odd = new RangeSettings(0, -5, 0, 5, 3d, -1, -1, 0.5, 0.5, 2, 1, "");
            Check("clamp: level", odd.RequiredCharacterLevel, 1);
            Check("clamp: unlock cost", odd.UnlockCost, 0);
            Check("clamp: starting lanes", odd.StartingLanes, 1);
            Check("clamp: starting robots (needs a lane, max 1)", odd.StartingRobots, 1);
            Check("clamp: accuracy", odd.RobotAccuracy, 1);
            Check("clamp: multiplier", odd.RobotCostMultiplier, 1);
            CheckTrue("clamp: default target", odd.DefaultTargetId == "paper");

            text.Insert(0, $"Shooting range self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
