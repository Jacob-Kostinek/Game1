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
    /// DEVELOPER TOOL: checks the passive income engine (Task 6.4) with a fake clock, without a scene: rate x elapsed
    /// time, fractional remainders, several robots, robots without weapons, changes in the middle of an interval,
    /// huge or broken frame times, identical income at any update frequency, saving and loading without double
    /// payouts, and lifetime earnings. Runs at the start of Play and on Ctrl+F8.
    /// Pausing combat, opening pages and the character being dead cannot affect the engine: it only reads the clock,
    /// the facility and the wallet (see the manual test list for the in-game check).
    /// </summary>
    public static class RangeProductionSelfTest
    {
        private const double Accuracy = 0.6; // Basic Training Bot accuracy (RangeSettings default)

        /// <summary>Independent hand formula for one robot (no calculator): money per second.</summary>
        private static double Expected(double damage, double fireRate, double health, double armor, double reward, double respawn)
        {
            double effective = Math.Max(damage - armor, Math.Min(1d, damage));
            double hits = Math.Ceiling(health / effective - 1e-12);
            return reward / (hits / Accuracy / fireRate + respawn);
        }

        internal sealed class Rig
        {
            public double Now;
            public long Utc = 1700000000L;
            public readonly Wallet Income = new Wallet();
            public readonly Wallet Purchases = new Wallet();
            public readonly ShootingRangeFacility Facility;
            public readonly WeaponInventory Inventory = new WeaponInventory(50);
            public readonly EquipmentSlots Slots = new EquipmentSlots();
            public RangeProduction Production;
            public readonly List<TargetDefinition> Targets = TargetDefinition.DefaultTargets();
            private int weaponCounter;

            public Rig(bool unlocked = true, double startClock = 0d, RangeSettings settings = null)
            {
                Now = startClock;
                Purchases.SetBalance(1000000000d);
                int ids = 0;
                Facility = new ShootingRangeFacility(settings ?? RangeSettings.Default(), () => "id" + (++ids));
                if (unlocked)
                {
                    Facility.TryUnlock(10, Purchases);
                    Facility.TryBuyLane(Purchases);
                    Facility.TryBuyRobot(Purchases);          // two robots
                    Facility.TryUnlockTarget(Targets[1], Purchases); // wooden
                }
            }

            public void StartEngine()
            {
                Production = new RangeProduction(Facility, FindTarget, Income, () => Now, () => Utc);
            }

            public TargetDefinition FindTarget(string id) => Targets.Find(t => t.id == id);

            public RangeResult Arm(int robotIndex, double damage = 10d, double fireRate = 4d)
            {
                string id = "w" + (++weaponCounter);
                Inventory.TryAdd(new WeaponInstance(id, "pistol", Rarity.Common, 1, damage, fireRate, 0.5, 0.5));
                return Facility.TryAssignWeapon(Facility.Robots[robotIndex].Id, id, Inventory, Slots);
            }

            public RangeResult Aim(int robotIndex, int targetIndex)
                => Facility.TrySelectTarget(Facility.Robots[robotIndex].Id, Targets[targetIndex]);

            public double Total => Income.Balance + Production.PendingMoney;
        }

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

            // Hand-computed rates for a 10 damage, 4 shots/s weapon at 60% accuracy.
            double paper = Expected(10, 4, 50, 0, 2, 2);        // 0.489796
            double wooden = Expected(10, 4, 250, 5, 15, 3);     // 0.629371
            Check("hand rate: paper", paper, 0.4897959, 1e-6);
            Check("hand rate: wooden", wooden, 0.6293706, 1e-6);

            // 1. Rate x elapsed time; the calculator and the hand formula agree.
            var r1 = new Rig();
            r1.StartEngine();
            Check("no weapon: no rate", r1.Production.MoneyPerSecond, 0);
            r1.Arm(0);
            Check("armed robot rate = calculator = hand formula", r1.Production.MoneyPerSecond, paper, 1e-9);
            r1.Now = 50d; // (a single gap above 60 s is capped, see test 6)
            r1.Production.Flush();
            Check("50 s of income", r1.Total, paper * 50d, 1e-6);
            CheckTrue("only whole money reaches the wallet", r1.Income.Balance == Math.Floor(r1.Income.Balance));
            CheckTrue("remainder stays below 1 after a flush", r1.Production.PendingMoney >= 0d && r1.Production.PendingMoney < 1d);
            Check("lifetime earnings equal what was paid", r1.Production.Statistics.LifetimeEarnings, r1.Income.Balance);

            // 2. Fractions accumulate over many small ticks and are never lost or paid early.
            var r2 = new Rig();
            r2.StartEngine();
            r2.Arm(0);
            bool alwaysWhole = true;
            for (int i = 1; i <= 100; i++)
            {
                r2.Now = i * 0.1;
                r2.Production.Tick();
                if (r2.Income.Balance != Math.Floor(r2.Income.Balance)) alwaysWhole = false;
            }
            CheckTrue("wallet only ever holds whole money while ticking", alwaysWhole);
            Check("fractions accumulate: total after 10 s", r2.Total, paper * 10d, 1e-6);
            Check("fractions accumulate: 4 whole units paid", r2.Income.Balance, 4);

            // 3. Several robots produce at the same time and add up.
            var r3 = new Rig();
            r3.StartEngine();
            r3.Arm(0);
            r3.Arm(1);
            r3.Aim(1, 1); // robot 2 on wooden
            Check("two robots: combined rate", r3.Production.MoneyPerSecond, paper + wooden, 1e-9);
            Check("per-robot rate 1", r3.Production.GetRobotMoneyPerSecond(r3.Facility.Robots[0]), paper, 1e-9);
            Check("per-robot rate 2", r3.Production.GetRobotMoneyPerSecond(r3.Facility.Robots[1]), wooden, 1e-9);
            r3.Now = 60d;
            r3.Production.Flush();
            Check("two robots: income over 60 s", r3.Total, (paper + wooden) * 60d, 1e-6);

            // 4. Robots without weapons produce nothing (even with a long wait).
            var r4 = new Rig();
            r4.StartEngine();
            r4.Now = 3600d;
            r4.Production.Tick();
            r4.Production.Flush();
            Check("no weapons: no money", r4.Total, 0);
            r4.Arm(0); // only one of the two robots is armed
            Check("one armed, one unarmed: only the armed robot counts", r4.Production.MoneyPerSecond, paper, 1e-9);
            Check("unarmed robot rate", r4.Production.GetRobotMoneyPerSecond(r4.Facility.Robots[1]), 0);

            // 5. A change in the middle of an interval: time before it is paid at the OLD rate.
            var r5 = new Rig();
            r5.StartEngine();
            r5.Arm(0);                 // t=0: robot 1 on paper
            r5.Now = 10d; r5.Aim(0, 1);  // t=10: robot 1 switches to wooden (10 s at the paper rate)
            r5.Now = 15d; r5.Arm(1);     // t=15: robot 2 armed, on paper (5 s at the wooden rate)
            r5.Now = 20d;                // t=20: robot 1 unarmed (5 s at wooden + paper)
            r5.Facility.TryUnassignWeapon(r5.Facility.Robots[0].Id, r5.Inventory);
            r5.Now = 30d;
            r5.Production.Flush();       // 10 s at paper (robot 2 only)
            Check("changes mid-interval are paid at the rate that was active", r5.Total,
                10d * paper + 5d * wooden + 5d * (wooden + paper) + 10d * paper, 1e-6);

            // 6. Large, negative and broken frame times.
            var r6 = new Rig();
            r6.StartEngine();
            r6.Arm(0);
            r6.Now = 1e9;
            r6.Production.Tick();
            Check("huge gap is capped at 60 s", r6.Total, paper * 60d, 1e-6);
            r6.Now = 1e9 + 2d;
            r6.Production.Tick();
            Check("normal time continues after the cap", r6.Total, paper * 62d, 1e-6);
            double beforeBroken = r6.Total;
            r6.Now = double.NaN;
            r6.Production.Tick();
            Check("NaN time pays nothing", r6.Total, beforeBroken);
            r6.Now = double.PositiveInfinity;
            r6.Production.Tick();
            Check("infinite time pays nothing", r6.Total, beforeBroken);
            r6.Now = 1e9 - 5d; // the clock went backwards
            r6.Production.Tick();
            Check("backwards time pays nothing", r6.Total, beforeBroken);
            r6.Now = 1e9 - 3d; // and forward again from the new base
            r6.Production.Tick();
            Check("time after a backwards jump counts from the new base", r6.Total, beforeBroken + paper * 2d, 1e-6);

            // 7. Identical income at any update frequency.
            double[] steps = { 1d / 60d, 0.1, 1d, 7d };
            var totals = new List<double>();
            foreach (double step in steps)
            {
                var rig = new Rig();
                rig.StartEngine();
                rig.Arm(0);
                rig.Arm(1);
                rig.Aim(1, 1);
                int count = (int)Math.Round(84d / step);
                for (int i = 1; i <= count; i++)
                {
                    rig.Now = i * step;
                    rig.Production.Tick();
                }
                totals.Add(rig.Total);
            }
            for (int i = 0; i < totals.Count; i++)
                Check($"update every {steps[i]:0.####} s gives the same total", totals[i], (paper + wooden) * 84d, 1e-6);

            // 8. Payouts come in batches about once per second.
            var r8 = new Rig();
            r8.StartEngine();
            r8.Arm(0, 1000d); // one-hit kills
            r8.Aim(0, 1);     // wooden: reward 15 / (1/0.6/4 + 3) = about 4.39 money per second
            double strong = Expected(1000, 4, 250, 5, 15, 3);
            r8.Now = 0.5; r8.Production.Tick();
            Check("no payout before a second has passed", r8.Income.Balance, 0);
            Check("but it is already earned (pending)", r8.Production.PendingMoney, strong * 0.5, 1e-9);
            r8.Now = 1.0; r8.Production.Tick();
            Check("payout after a second (whole units)", r8.Income.Balance, Math.Floor(strong));

            // 9. Flush pays everything whole at once and records the UTC time.
            var r9 = new Rig();
            r9.StartEngine();
            r9.Arm(0, 1000d);
            r9.Aim(0, 1);
            r9.Now = 0.3;
            r9.Utc = 1700000555L;
            r9.Production.Flush();
            Check("flush pays whole units immediately", r9.Income.Balance, Math.Floor(strong * 0.3));
            CheckTrue("flush leaves only a fraction", r9.Production.PendingMoney < 1d);
            Check("flush records the UTC time", r9.Production.LastSettledUnixSeconds, 1700000555L);

            // 10. Saving and loading: no duplicate payout, remainder and lifetime earnings survive.
            var a = new Rig();
            a.StartEngine();
            a.Arm(0);
            a.Arm(1);
            a.Aim(1, 1);
            for (int i = 1; i <= 500; i++) { a.Now = i * 0.1; a.Production.Tick(); } // 50 s
            a.Utc = 1700001000L;
            ProductionSnapshot snapshot = a.Production.ExportSnapshot();
            double balanceAtSave = a.Income.Balance;
            double lifetimeAtSave = a.Production.Statistics.LifetimeEarnings;
            ProductionSnapshot again = a.Production.ExportSnapshot();
            Check("saving twice in a row pays nothing extra", a.Income.Balance, balanceAtSave);
            Check("remainder identical", again.Remainder, snapshot.Remainder);
            CheckTrue("remainder is a fraction", snapshot.Remainder >= 0d && snapshot.Remainder < 1d);

            SavedShootingRange saved = ShootingRangeSaveMapper.ToSaved(a.Facility.ExportState(), snapshot);
            SavedShootingRange fromFile = JsonConvert.DeserializeObject<SavedShootingRange>(JsonConvert.SerializeObject(saved));
            ProductionSnapshot loaded = ShootingRangeSaveMapper.ProductionFromSaved(fromFile);
            Check("file keeps the remainder", loaded.Remainder, snapshot.Remainder, 1e-12);
            Check("file keeps the lifetime earnings", loaded.LifetimeEarnings, lifetimeAtSave, 1e-9);
            Check("file keeps the UTC time", loaded.LastSettledUnixSeconds, 1700001000L);

            // The game restarts: a different clock (starts at 5000), the wallet comes from the save, nothing is paid for the gap.
            var b = new Rig(false, 5000d);
            b.Income.SetBalance(balanceAtSave);
            b.Facility.RestoreState(ShootingRangeSaveMapper.FromSaved(fromFile), out _);
            b.StartEngine();
            b.Production.ImportSnapshot(loaded);
            b.Production.Tick();
            Check("loading pays nothing", b.Income.Balance, balanceAtSave);
            Check("loading keeps the remainder", b.Production.PendingMoney, snapshot.Remainder, 1e-12);
            Check("loaded rate equals the saved rate", b.Production.MoneyPerSecond, a.Production.MoneyPerSecond, 1e-9);
            Check("lifetime earnings loaded", b.Production.Statistics.LifetimeEarnings, lifetimeAtSave, 1e-9);
            Check("UTC time loaded (for offline production later)", b.Production.LastSettledUnixSeconds, 1700001000L);

            a.Now += 10d; a.Production.Flush();
            b.Now += 10d; b.Production.Flush();
            Check("both continue with identical income", b.Income.Balance, a.Income.Balance);
            Check("both continue with identical remainder", b.Production.PendingMoney, a.Production.PendingMoney, 1e-9);
            Check("both continue with identical lifetime earnings", b.Production.Statistics.LifetimeEarnings, a.Production.Statistics.LifetimeEarnings, 1e-9);

            // Reloading over a running game replaces pending income; nothing from before the reload is paid again.
            b.Production.ImportSnapshot(ProductionSnapshot.Empty());
            Check("reset clears the remainder", b.Production.PendingMoney, 0);
            Check("reset clears lifetime earnings", b.Production.Statistics.LifetimeEarnings, 0);

            // 11. Older version 3 saves (no production or statistics fields) start at zero.
            SavedShootingRange oldSave = JsonConvert.DeserializeObject<SavedShootingRange>(
                "{\"unlocked\":true,\"laneIds\":[\"l1\"],\"robots\":[{\"id\":\"r1\",\"laneId\":\"l1\",\"targetId\":\"paper\"}],\"unlockedTargetIds\":[],\"additionalLanesPurchased\":0,\"additionalRobotsPurchased\":0}");
            ProductionSnapshot fromOld = ShootingRangeSaveMapper.ProductionFromSaved(oldSave);
            Check("old save: remainder 0", fromOld.Remainder, 0);
            Check("old save: lifetime 0", fromOld.LifetimeEarnings, 0);
            Check("old save: UTC 0", fromOld.LastSettledUnixSeconds, 0);
            Check("no save section: zeros", ShootingRangeSaveMapper.ProductionFromSaved(null).Remainder, 0);

            // 12. Damaged numbers can never create money.
            ProductionSnapshot damaged = new ProductionSnapshot(double.NaN, -50L, double.NegativeInfinity);
            Check("damaged remainder", damaged.Remainder, 0);
            Check("damaged UTC", damaged.LastSettledUnixSeconds, 0);
            Check("damaged lifetime", damaged.LifetimeEarnings, 0);
            ProductionSnapshot huge = new ProductionSnapshot(-3d, 5L, -1d);
            Check("negative remainder", huge.Remainder, 0);

            // 13. Locked facility, and a robot on a target that is not unlocked, produce nothing.
            var r13 = new Rig(false);
            r13.StartEngine();
            Check("locked facility: no income", r13.Production.MoneyPerSecond, 0);

            var r14 = new Rig();
            r14.Arm(0);
            FacilityState sneaky = r14.Facility.ExportState();
            sneaky.Robots[0].TargetId = "steel"; // never unlocked
            r14.Facility.RestoreState(sneaky, out _);
            r14.StartEngine();
            Check("robot on a locked target produces nothing", r14.Production.MoneyPerSecond, 0);

            // 14. Dispose stops listening (no exception, no further settling).
            var r15 = new Rig();
            r15.StartEngine();
            r15.Production.Dispose();
            r15.Arm(0);
            Check("disposed engine ignores facility changes", r15.Production.MoneyPerSecond, 0);

            text.Insert(0, $"Range production self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
