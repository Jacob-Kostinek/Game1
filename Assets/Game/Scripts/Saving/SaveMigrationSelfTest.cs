#if UNITY_EDITOR || DEBUG
using System;
using System.IO;
using System.Linq;
using System.Text;
using InfinityForge.Automation;
using InfinityForge.Economy;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InfinityForge.Saving
{
    /// <summary>
    /// DEVELOPER TOOL: checks save version 3 and the migration from older saves, using a temporary folder
    /// (your real save is never touched). Covers: v1 and v2 saves migrate without losing progression, the
    /// shooting range starts locked for existing players, the facility survives save and load unchanged,
    /// loading never charges money, and a damaged main save never overwrites a valid backup.
    /// Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class SaveMigrationSelfTest
    {
        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;
            string folder = Path.Combine(Path.GetTempPath(), "InfinityForgeSaveTest_" + Guid.NewGuid().ToString("N"));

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

            try
            {
                Directory.CreateDirectory(folder);

                // 1. Version numbers.
                Check("current save version", SaveData.CurrentVersion, 7);

                // 2. A version 2 save migrates to 3 and keeps everything.
                JObject v2 = JObject.Parse(@"{ ""version"": 2, ""lastSavedUnixSeconds"": 1700000000, ""money"": 12345.5,
                    ""totalXp"": 987, ""characterUpgradeLevels"": { ""damage_training"": 4 },
                    ""inventoryWeapons"": [], ""equippedWeapon"": null, ""lockedWeaponIds"": [""abc""], ""preservedWeapons"": [] }");
                CheckTrue("v2 migrates", SaveMigration.TryMigrate(v2));
                Check("v2 becomes v7", v2.Value<int>("version"), 7);
                SaveData fromV2 = v2.ToObject<SaveData>();
                Check("v2 money kept", fromV2.money, 12345.5);
                Check("v2 xp kept", fromV2.totalXp, 987);
                Check("v2 upgrade level kept", fromV2.characterUpgradeLevels["damage_training"], 4);
                CheckTrue("v2 lock kept", fromV2.lockedWeaponIds.Count == 1 && fromV2.lockedWeaponIds[0] == "abc");
                CheckTrue("v2 has no range section", fromV2.shootingRange == null);
                CheckTrue("v2 range loads as locked", !ShootingRangeSaveMapper.FromSaved(fromV2.shootingRange).Unlocked);

                // 3. A version 1 save migrates all the way (1 -> 2 -> 3).
                JObject v1 = JObject.Parse(@"{ ""version"": 1, ""money"": 50, ""totalXp"": 10, ""characterUpgradeLevels"": {} }");
                CheckTrue("v1 migrates", SaveMigration.TryMigrate(v1));
                Check("v1 becomes v7", v1.Value<int>("version"), 7);
                Check("v1 money kept", v1.ToObject<SaveData>().money, 50);

                // 3b. Phase 8: a version 4 save gains the world section with Greenfields unlocked and keeps everything else.
                JObject v4 = JObject.Parse(@"{ ""version"": 4, ""money"": 777.5, ""totalXp"": 4321, ""characterUpgradeLevels"": {} }");
                CheckTrue("v4 migrates", SaveMigration.TryMigrate(v4));
                Check("v4 becomes v7", v4.Value<int>("version"), 7);
                SaveData fromV4 = v4.ToObject<SaveData>();
                Check("v4 money kept", fromV4.money, 777.5);
                Check("v4 xp kept", fromV4.totalXp, 4321);
                CheckTrue("v4 gets a world section", fromV4.world != null && fromV4.world.currentArena == "greenfields" && fromV4.world.arenas.Count == 1 && fromV4.world.arenas[0].unlocked);

                // 4. Invalid versions are refused.
                CheckTrue("version 0 refused", !SaveMigration.TryMigrate(JObject.Parse(@"{ ""version"": 0 }")));
                CheckTrue("missing version refused", !SaveMigration.TryMigrate(JObject.Parse(@"{ ""money"": 1 }")));
                // Phase 10: a version 6 save gains the extended section with legacyInit and keeps everything else.
                JObject v6 = JObject.Parse(@"{ ""version"": 6, ""money"": 4242.5, ""totalXp"": 99, ""characterUpgradeLevels"": {}, ""lockedWeaponIds"": [""w1""] }");
                CheckTrue("v6 migrates", SaveMigration.TryMigrate(v6));
                Check("v6 becomes v7", v6.Value<int>("version"), 7);
                SaveData fromV6 = v6.ToObject<SaveData>();
                Check("v6 money kept", fromV6.money, 4242.5);
                CheckTrue("v6 gains legacyInit extended section", fromV6.extended != null && fromV6.extended.legacyInit);
                CheckTrue("v6 lock kept", fromV6.lockedWeaponIds.Count == 1 && fromV6.lockedWeaponIds[0] == "w1");
                CheckTrue("future version refused", !SaveMigration.TryMigrate(JObject.Parse(@"{ ""version"": 8 }")));

                // 5. Facility -> save file -> facility round trip through the real SaveService.
                var wallet = new Wallet();
                wallet.SetBalance(100000000d);
                var facility = new ShootingRangeFacility(RangeSettings.Default());
                facility.TryUnlock(10, wallet);
                facility.TryBuyLane(wallet);
                facility.TryBuyRobot(wallet);
                facility.TryUnlockTarget(TargetDefinition.DefaultTargets()[1], wallet);
                facility.TrySelectTarget(facility.Robots[1].Id, TargetDefinition.DefaultTargets()[1]);
                double moneyAtSave = wallet.Balance;

                var service = new SaveService(folder, "round.json", 2, 0d);
                service.Save(new SaveData { money = moneyAtSave, shootingRange = ShootingRangeSaveMapper.ToSaved(facility.ExportState()) });
                LoadResult loaded = service.Load();
                CheckTrue("round trip loads", loaded.Status == LoadStatus.Loaded && loaded.Data != null);
                Check("saved version is 7", loaded.Data.version, 7);
                Check("saved money", loaded.Data.money, moneyAtSave);

                var restored = new ShootingRangeFacility(RangeSettings.Default());
                Wallet untouched = new Wallet();
                untouched.SetBalance(5d);
                CheckTrue("restore from file", restored.RestoreState(ShootingRangeSaveMapper.FromSaved(loaded.Data.shootingRange), out _));
                Check("restore never charges", untouched.Balance, 5);
                CheckTrue("restored unlocked", restored.IsUnlocked);
                Check("restored lanes", restored.LaneCount, 2);
                Check("restored robots", restored.RobotCount, 2);
                CheckTrue("restored lane ids", restored.Lanes[0].Id == facility.Lanes[0].Id && restored.Lanes[1].Id == facility.Lanes[1].Id);
                CheckTrue("restored robot ids", restored.Robots[0].Id == facility.Robots[0].Id && restored.Robots[1].Id == facility.Robots[1].Id);
                CheckTrue("restored robot target", restored.Robots[1].TargetId == "wooden" && restored.Robots[0].TargetId == "paper");
                CheckTrue("restored unlocked target", restored.UnlockedTargetIds.Contains("wooden"));
                Check("restored lane purchases", restored.AdditionalLanesPurchased, facility.AdditionalLanesPurchased);
                Check("restored next lane cost", restored.NextLaneCost, facility.NextLaneCost);
                Check("restored next robot cost", restored.NextRobotCost, facility.NextRobotCost);

                // 6. A locked facility is saved as "no section", same as an old save.
                CheckTrue("locked saves as null", ShootingRangeSaveMapper.ToSaved(new ShootingRangeFacility(RangeSettings.Default()).ExportState()) == null);

                // 7. A damaged main save never overwrites a valid backup.
                var guarded = new SaveService(folder, "guard.json", 2, 0d);
                guarded.Save(new SaveData { money = 111 });
                guarded.Save(new SaveData { money = 222 }); // copies the 111 save into bak1
                string backupPath = guarded.MainPath + ".bak1";
                CheckTrue("backup exists", File.Exists(backupPath));
                string backupBefore = File.ReadAllText(backupPath);

                File.WriteAllText(guarded.MainPath, "{ this is not valid json");
                guarded.Save(new SaveData { money = 333 }); // main was damaged, so it must NOT be rotated into the backups
                CheckTrue("backup untouched by damaged main", File.ReadAllText(backupPath) == backupBefore);
                Check("new save written", guarded.Load().Data.money, 333);

                // 8. If the main file is damaged, the backup is used.
                File.WriteAllText(guarded.MainPath, "garbage");
                LoadResult fallback = guarded.Load();
                CheckTrue("falls back to a backup", fallback.Status == LoadStatus.LoadedFromBackup && fallback.Data != null);

                // 9. A save from a newer game is never loaded or overwritten silently.
                File.WriteAllText(Path.Combine(folder, "future.json"), "{ \"version\": 99 }");
                var future = new SaveService(folder, "future.json", 0, 0d);
                CheckTrue("newer version detected", future.Load().Status == LoadStatus.NewerVersion);
            }
            catch (Exception e)
            {
                failed++;
                text.AppendLine($"  FAIL the test crashed: {e}");
            }
            finally
            {
                try { if (Directory.Exists(folder)) Directory.Delete(folder, true); } catch (Exception) { /* a leftover temp folder is harmless */ }
            }

            text.Insert(0, $"Save migration self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
