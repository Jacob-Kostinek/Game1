#if UNITY_EDITOR || DEBUG
using System;
using System.Text;
using InfinityForge.Economy;
using InfinityForge.Saving;
using Newtonsoft.Json;

namespace InfinityForge.Automation
{
    /// <summary>
    /// DEVELOPER TOOL: checks offline production (Task 6.5) with fake clocks, without a scene: the normal payout, the
    /// cap, negative and short absences, several robots, locked facilities, unarmed robots, fractions, identical online
    /// and offline rates, lifetime statistics, repeated initialization, loading without payouts, and the save
    /// protocol including failed saves and a crash before the commit. Runs at Play start and on Ctrl+F8.
    /// </summary>
    public static class OfflineProductionSelfTest
    {
        private const double Accuracy = 0.6;
        private const long T0 = 1700000000L;

        private static double Expected(double damage, double fireRate, double health, double armor, double reward, double respawn)
        {
            double effective = Math.Max(damage - armor, Math.Min(1d, damage));
            double hits = Math.Ceiling(health / effective - 1e-12);
            return reward / (hits / Accuracy / fireRate + respawn);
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

            double paper = Expected(10, 4, 50, 0, 2, 2);      // 0.4898 money/s
            double wooden = Expected(10, 4, 250, 5, 15, 3);   // 0.6294 money/s
            double hour = 3600d;

            // An armed rig whose last settle was `awaySeconds` ago (as loaded from a save). Returns the rig; Utc = "now".
            RangeProductionSelfTest.Rig Away(double awaySeconds, bool robotA = true, bool robotB = false, RangeSettings settings = null)
            {
                var rig = new RangeProductionSelfTest.Rig(true, 0d, settings);
                rig.Utc = T0;
                if (robotA) rig.Arm(0);
                if (robotB) { rig.Arm(1); rig.Aim(1, 1); }
                rig.StartEngine();
                rig.Production.ImportSnapshot(new ProductionSnapshot(0d, T0 - (long)awaySeconds, 0d));
                return rig;
            }

            // 1. Normal offline production: rate x time (no armed robot: nothing).
            var r1 = Away(hour);
            OfflineAward a1 = r1.Production.SettleOffline();
            CheckTrue("normal: processed", a1.Processed);
            Check("normal: away time", a1.AwaySeconds, hour);
            Check("normal: produced time", a1.ProducedSeconds, hour);
            CheckTrue("normal: no cap reached", !a1.CapReached);
            Check("normal: total earned (wallet + fraction)", r1.Total, paper * hour, 1e-6);
            Check("normal: whole money credited", a1.MoneyEarned, r1.Income.Balance);
            CheckTrue("normal: whole numbers only", r1.Income.Balance == Math.Floor(r1.Income.Balance));
            Check("normal: average rate", a1.AverageMoneyPerSecond, paper, 1e-9);
            Check("normal: timestamp moved to now", r1.Production.LastSettledUnixSeconds, T0);
            CheckTrue("normal: panel is shown", a1.ShowPanel);
            CheckTrue("normal: summary lists the range", a1.ToSummary().Sources.Count == 1 && a1.ToSummary().Sources[0].Name == "Shooting Range");
            Check("normal: summary total", a1.ToSummary().TotalMoneyEarned, a1.MoneyEarned);

            // 2. The 12 hour cap (default), and exactly at the cap.
            Check("default cap is 12 hours", RangeSettings.Default().OfflineCapSeconds, 12d * hour);
            Check("default efficiency is 100%", RangeSettings.Default().OfflineEfficiency, 1d);
            var r2 = Away(20d * hour);
            OfflineAward a2 = r2.Production.SettleOffline();
            Check("cap: away time shows the real absence", a2.AwaySeconds, 20d * hour);
            Check("cap: produced time is the cap", a2.ProducedSeconds, 12d * hour);
            CheckTrue("cap: cap reached", a2.CapReached);
            Check("cap: earned only 12 hours", r2.Total, paper * 12d * hour, 1e-5);
            var r2b = Away(12d * hour);
            OfflineAward a2b = r2b.Production.SettleOffline();
            CheckTrue("exactly at the cap: not 'reached'", !a2b.CapReached);
            Check("exactly at the cap: 12 hours paid", r2b.Total, paper * 12d * hour, 1e-5);

            // 3. The cap is configurable (24 h), and a zero cap or zero efficiency earns nothing.
            var r3 = Away(30d * hour, true, false, new RangeSettings(10, 25000, 1, 1, 0.6, 25000, 50000, 1.5, 1.5, 10, 10, "paper", 24d, 1d));
            r3.Production.SettleOffline();
            Check("24 h cap", r3.Total, paper * 24d * hour, 1e-5);
            var r3b = Away(hour, true, false, new RangeSettings(10, 25000, 1, 1, 0.6, 25000, 50000, 1.5, 1.5, 10, 10, "paper", 0d, 1d));
            CheckTrue("zero cap earns nothing", !r3b.Production.SettleOffline().Processed);
            var r3c = Away(hour, true, false, new RangeSettings(10, 25000, 1, 1, 0.6, 25000, 50000, 1.5, 1.5, 10, 10, "paper", 12d, 0.5));
            r3c.Production.SettleOffline();
            Check("50% efficiency", r3c.Total, paper * hour * 0.5, 1e-6);

            // 4. Negative or zero elapsed time awards nothing, but the timestamp is repaired.
            var r4 = Away(-500d);
            OfflineAward a4 = r4.Production.SettleOffline();
            CheckTrue("negative: not processed", !a4.Processed);
            Check("negative: no money", r4.Total, 0);
            Check("negative: timestamp repaired to now", r4.Production.LastSettledUnixSeconds, T0);
            var r4b = Away(0d);
            CheckTrue("zero elapsed: not processed", !r4b.Production.SettleOffline().Processed);
            var none = OfflineProductionCalculator.Calculate(1d, 0L, T0, 1000d, 1d);
            Check("no baseline timestamp: nothing", none.Earned, 0);
            Check("bad rate: nothing", OfflineProductionCalculator.Calculate(double.NaN, T0 - 100, T0, 1000d, 1d).Earned, 0);

            // 5. Short absences still earn; the panel only appears from 10 seconds.
            var r5 = Away(5d);
            OfflineAward a5 = r5.Production.SettleOffline();
            CheckTrue("5 s: processed", a5.Processed);
            Check("5 s: earned", r5.Total, paper * 5d, 1e-9);
            CheckTrue("5 s: no panel", !a5.ShowPanel);
            var r5b = Away(9d);
            CheckTrue("9 s: no panel", !r5b.Production.SettleOffline().ShowPanel);
            // 10 s of a strong robot pays whole money, so the panel is allowed (money earned > 0).
            var strongRig = Away(10d);
            strongRig.Facility.TryUnassignWeapon(strongRig.Facility.Robots[0].Id, strongRig.Inventory);
            strongRig.Arm(0, 1000d);
            strongRig.Aim(0, 1);
            OfflineAward a5c = strongRig.Production.SettleOffline();
            CheckTrue("10 s with whole money: panel shown", a5c.ShowPanel);
            Check("panel threshold constant", OfflineProductionCalculator.PanelMinimumAwaySeconds, 10);
            var tinyRig = Away(15d, false);
            tinyRig.Arm(0, 2d, 0.5d); // a very weak weapon: well under one money unit in 15 s
            OfflineAward tiny = tinyRig.Production.SettleOffline();
            CheckTrue("15 s but no whole money yet: still earned, but no panel (nothing to show)", tiny.Processed && tiny.MoneyEarned == 0d && !tiny.ShowPanel);
            CheckTrue("the fraction is kept pending", tinyRig.Production.PendingMoney > 0d);

            // 6. Several robots produce together.
            var r6 = Away(hour, true, true);
            r6.Production.SettleOffline();
            Check("two robots", r6.Total, (paper + wooden) * hour, 1e-6);

            // 7. Locked facility, and robots without weapons, earn nothing.
            var r7 = new RangeProductionSelfTest.Rig(false);
            r7.Utc = T0;
            r7.StartEngine();
            r7.Production.ImportSnapshot(new ProductionSnapshot(0d, T0 - (long)hour, 0d));
            CheckTrue("locked facility: nothing", !r7.Production.SettleOffline().Processed);
            Check("locked facility: no money", r7.Total, 0);
            var r7b = Away(hour, false, false);
            CheckTrue("unarmed robots: nothing", !r7b.Production.SettleOffline().Processed);
            Check("unarmed robots: no money", r7b.Total, 0);

            // 8. Fractions are preserved: the unpaid part stays pending, and adds up across absences.
            var r8 = Away(1d);
            r8.Production.SettleOffline();
            CheckTrue("1 s: nothing whole yet", r8.Income.Balance == 0d);
            Check("1 s: the fraction is kept", r8.Production.PendingMoney, paper, 1e-9);
            r8.Utc = T0 + 2;                       // another 2 s away (a second start)
            r8.Production.ImportSnapshot(new ProductionSnapshot(r8.Production.PendingMoney, T0, 0d));
            r8.Production.SettleOffline();
            Check("3 s in total: fractions add up", r8.Total, paper * 3d, 1e-9);
            Check("3 s in total: the whole unit was paid", r8.Income.Balance, 1);

            // 9. Offline income matches online income exactly (same rate, same calculator).
            var online = new RangeProductionSelfTest.Rig();
            online.StartEngine();
            online.Arm(0);
            online.Arm(1);
            online.Aim(1, 1);
            for (int i = 1; i <= 60; i++) { online.Now = i * 60d; online.Production.Tick(); } // one hour in 60 s steps
            var offline = Away(hour, true, true);
            offline.Production.SettleOffline();
            Check("online hour equals offline hour", offline.Total, online.Total, 1e-6);

            // 10. Lifetime statistics: offline money counts in the total once, and in the offline total.
            var r10 = new RangeProductionSelfTest.Rig();
            r10.Utc = T0;
            r10.StartEngine();
            r10.Arm(0);
            for (int i = 1; i <= 100; i++) { r10.Now = i * 1d; r10.Production.Tick(); }   // about 100 s online
            r10.Production.Flush();
            double onlinePaid = r10.Income.Balance;
            r10.Production.DevRewindSettledTime(2d * hour);
            OfflineAward a10 = r10.Production.SettleOffline();
            Check("lifetime total = everything paid (not counted twice)", r10.Production.Statistics.LifetimeEarnings, r10.Income.Balance);
            Check("lifetime offline = the offline payout", r10.Production.Statistics.LifetimeOfflineEarnings, a10.MoneyEarned);
            Check("online part", r10.Income.Balance - a10.MoneyEarned, onlinePaid);
            CheckTrue("offline is a part of the total", r10.Production.Statistics.LifetimeOfflineEarnings <= r10.Production.Statistics.LifetimeEarnings);

            ProductionSnapshot saved10 = r10.Production.ExportSnapshot();
            SavedShootingRange file10 = JsonConvert.DeserializeObject<SavedShootingRange>(
                JsonConvert.SerializeObject(ShootingRangeSaveMapper.ToSaved(r10.Facility.ExportState(), saved10)));
            ProductionSnapshot back10 = ShootingRangeSaveMapper.ProductionFromSaved(file10);
            Check("statistics survive saving: total", back10.LifetimeEarnings, r10.Production.Statistics.LifetimeEarnings, 1e-9);
            Check("statistics survive saving: offline", back10.LifetimeOfflineEarnings, a10.MoneyEarned, 1e-9);
            Check("older saves have no offline statistic", ShootingRangeSaveMapper.ProductionFromSaved(
                JsonConvert.DeserializeObject<SavedShootingRange>("{\"unlocked\":true,\"statistics\":{\"lifetimeEarnings\":50}}")).LifetimeOfflineEarnings, 0);
            Check("offline can never exceed the total", new ProductionSnapshot(0, 0, 10, 99).LifetimeOfflineEarnings, 10);

            // 11. Repeated initialization never pays twice.
            var r11 = Away(hour);
            r11.Production.SettleOffline();
            double afterFirst = r11.Total;
            OfflineAward again = r11.Production.SettleOffline();
            CheckTrue("second settle: nothing", !again.Processed);
            Check("second settle: nothing paid", r11.Total, afterFirst);
            r11.Utc = T0 + 3;                      // a few seconds later, still the same game start
            OfflineAward later = r11.Production.SettleOffline();
            Check("later calls only pay the real elapsed seconds", r11.Total, afterFirst + paper * 3d, 1e-9);
            CheckTrue("later call is a short absence: no panel", !later.ShowPanel);

            // 12. Loading (ImportSnapshot) and "Reload Last Save" never pay offline income by themselves.
            var r12 = Away(5d * hour);
            r12.Production.Tick();
            Check("importing a save pays nothing", r12.Income.Balance, 0);
            Check("importing a save keeps the old timestamp for the startup settle", r12.Production.LastSettledUnixSeconds, T0 - (long)(5d * hour));
            r12.Production.ImportSnapshot(new ProductionSnapshot(0d, T0 - (long)(5d * hour), 0d)); // what a Reload Last Save does
            r12.Now += 50d;
            r12.Production.Tick();
            Check("a reload followed by normal play pays only the online time", r12.Total, paper * 50d, 1e-6);

            // 13. The save protocol: commit success, commit failure, and a crash before the commit.
            // The "file" holds the wallet and the production snapshot TOGETHER, like the real save.
            double fileWallet = 0d;
            ProductionSnapshot fileSnapshot = ProductionSnapshot.Empty();

            var s1 = Away(2d * hour);
            fileWallet = 123d;
            s1.Income.SetBalance(fileWallet);
            fileSnapshot = new ProductionSnapshot(0d, T0 - (long)(2d * hour), 0d);

            // 13a. The commit fails (disk full): the payout stays in memory, is not marked committed, nothing is lost.
            OfflineAwardSession failedSave = OfflineStartup.Run(s1.Production, () => false);
            CheckTrue("failed save: session exists", failedSave != null && failedSave.Award.Processed);
            CheckTrue("failed save: not committed", !failedSave.Committed);
            double paidInMemory = s1.Income.Balance - 123d;
            CheckTrue("failed save: the money is still in the wallet in memory", paidInMemory > 0d);
            failedSave.MarkCommitted(); // the next successful save (GameSaveController.SaveNow) does this
            CheckTrue("a later successful save commits it", failedSave.Committed);

            // 13b. A throwing save is handled like a failed one.
            var s2 = Away(hour);
            OfflineAwardSession threw = OfflineStartup.Run(s2.Production, () => throw new InvalidOperationException("disk error"));
            CheckTrue("throwing save: handled, not committed", threw != null && !threw.Committed);

            // 13c. Crash before the commit: the game restarts from the OLD file. Old wallet + old timestamp belong together,
            // so the same time is paid once (from the old state), never twice.
            var s3 = Away(2d * hour);
            s3.Income.SetBalance(fileWallet);
            OfflineStartup.Run(s3.Production, () => false);            // paid in memory, never saved: "crash"
            double lostInCrash = s3.Income.Balance - fileWallet;
            CheckTrue("crash test: something was paid in memory", lostInCrash > 0d);

            var restart = new RangeProductionSelfTest.Rig();
            restart.Utc = T0 + 60;                                      // restarts a minute later
            restart.Arm(0);
            restart.Income.SetBalance(fileWallet);                      // the OLD file's wallet
            restart.StartEngine();
            restart.Production.ImportSnapshot(fileSnapshot);            // and the OLD file's timestamp
            OfflineAwardSession afterCrash = OfflineStartup.Run(restart.Production, () => true);
            CheckTrue("after the crash the payout is committed", afterCrash != null && afterCrash.Committed);
            Check("after the crash: paid ONCE (old wallet + that time), never twice", restart.Total, fileWallet + paper * (2d * hour + 60d), 1e-5);

            // 13d. A successful commit: reloading that file and starting again pays only the new time.
            var s4 = Away(hour);
            s4.Income.SetBalance(500d);
            OfflineAwardSession ok = OfflineStartup.Run(s4.Production, () => true);
            CheckTrue("successful commit", ok != null && ok.Committed);
            ProductionSnapshot committedSnapshot = s4.Production.ExportSnapshot();
            double committedWallet = s4.Income.Balance;
            var s5 = new RangeProductionSelfTest.Rig();
            s5.Utc = T0 + 30;
            s5.Arm(0);
            s5.Income.SetBalance(committedWallet);
            s5.StartEngine();
            s5.Production.ImportSnapshot(committedSnapshot);
            s5.Production.SettleOffline();
            Check("restart after a committed payout: only the 30 s since the save", s5.Total - committedWallet - committedSnapshot.Remainder, paper * 30d, 1e-5);

            // 14. Dismissing the panel (acknowledging) never pays anything.
            var s6 = Away(hour);
            OfflineAwardSession shown = OfflineStartup.Run(s6.Production, () => true);
            double beforeDismiss = s6.Total;
            shown.Acknowledge();
            CheckTrue("acknowledged", shown.Acknowledged);
            Check("dismissing pays nothing", s6.Total, beforeDismiss);

            // 15. Nothing earned: no session, so no panel.
            var s7 = Away(hour, false, false);
            CheckTrue("nothing earned: no session", OfflineStartup.Run(s7.Production, () => true) == null);

            text.Insert(0, $"Offline production self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
