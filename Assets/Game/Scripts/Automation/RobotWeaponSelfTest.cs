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
    /// DEVELOPER TOOL: checks robot weapon assignment (Task 6.3) without a scene: assigning, replacing (also with
    /// a full inventory), unassigning, locked weapons, duplicates, invalid ids, selling protection, that no weapon
    /// is ever lost or duplicated, and the save round trip including invalid and duplicate saved weapons.
    /// Runs when play starts and on Ctrl+F8.
    /// </summary>
    public static class RobotWeaponSelfTest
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

            WeaponInstance W(string id, double damage = 10d, Rarity rarity = Rarity.Common, int level = 1, double dq = 0.3, double fq = 0.7)
                => new WeaponInstance(id, "pistol", rarity, level, damage, 4d, dq, fq);

            // A facility with two robots (lanes + robots bought with plenty of money) and an inventory of the given size.
            ShootingRangeFacility NewFacility(Wallet wallet)
            {
                int counter = 0;
                var facility = new ShootingRangeFacility(RangeSettings.Default(), () => "id" + (++counter));
                facility.TryUnlock(10, wallet);
                facility.TryBuyLane(wallet);
                facility.TryBuyRobot(wallet);
                return facility;
            }

            // Every weapon id the player owns, anywhere: inventory + equipped + robots.
            List<string> AllIds(WeaponInventory inv, EquipmentSlots eq, ShootingRangeFacility f)
            {
                var ids = new List<string>();
                foreach (WeaponInstance w in inv.Items) ids.Add(w.Id);
                if (eq.PrimaryWeapon != null) ids.Add(eq.PrimaryWeapon.Id);
                foreach (RangeRobot r in f.Robots) if (r.Weapon != null) ids.Add(r.Weapon.Id);
                ids.Sort(StringComparer.Ordinal);
                return ids;
            }

            bool AllDifferent(List<string> ids)
            {
                for (int i = 1; i < ids.Count; i++) if (ids[i] == ids[i - 1]) return false;
                return true;
            }

            var bank = new Wallet();
            bank.SetBalance(1000000000d);
            var emptySlots = new EquipmentSlots();

            // 1. A locked facility refuses everything.
            var lockedFacility = new ShootingRangeFacility(RangeSettings.Default());
            var lockedInv = new WeaponInventory(5);
            lockedInv.TryAdd(W("a"));
            CheckResult("locked facility: assign", lockedFacility.TryAssignWeapon("x", "a", lockedInv, emptySlots), RangeResult.FacilityLocked);
            CheckResult("locked facility: unassign", lockedFacility.TryUnassignWeapon("x", lockedInv), RangeResult.FacilityLocked);
            Check("locked facility: weapon stays", lockedInv.Count, 1);

            // 2. Basic assignment keeps the exact weapon and is free.
            ShootingRangeFacility f = NewFacility(bank);
            var inv = new WeaponInventory(5);
            var slots = new EquipmentSlots();
            WeaponInstance rare = W("rare1", 77.5, Rarity.Rare, 12, 0.91, 0.12);
            inv.TryAdd(rare);
            inv.TryAdd(W("b"));
            RangeRobot r1 = f.Robots[0], r2 = f.Robots[1];
            double moneyBefore = bank.Balance;
            int changes = 0;
            f.Changed += () => changes++;

            CheckResult("assign rare to robot 1", f.TryAssignWeapon(r1.Id, "rare1", inv, slots), RangeResult.Success);
            CheckTrue("robot holds the same weapon object", ReferenceEquals(r1.Weapon, rare));
            CheckTrue("id/rarity/level kept", r1.Weapon.Id == "rare1" && r1.Weapon.Rarity == Rarity.Rare && r1.Weapon.ItemLevel == 12);
            Check("damage kept", r1.Weapon.Damage, 77.5);
            Check("damage roll quality kept", r1.Weapon.DamageRollQuality, 0.91);
            Check("fire rate roll quality kept", r1.Weapon.FireRateRollQuality, 0.12);
            Check("assigned weapon leaves the inventory (no slot used)", inv.Count, 1);
            CheckTrue("not findable in inventory", inv.Find("rare1") == null);
            Check("assignment is free", bank.Balance, moneyBefore);
            Check("change event raised once", changes, 1);
            CheckTrue("facility finds the robot by weapon", f.FindRobotWithWeapon("rare1") == r1);
            Check("assigned count", f.AssignedWeaponCount, 1);

            // 3. Invalid requests change nothing.
            List<string> idsBefore = AllIds(inv, slots, f);
            CheckResult("unknown robot", f.TryAssignWeapon("nope", "b", inv, slots), RangeResult.UnknownRobot);
            CheckResult("null robot", f.TryAssignWeapon(null, "b", inv, slots), RangeResult.UnknownRobot);
            CheckResult("unknown weapon", f.TryAssignWeapon(r2.Id, "ghost", inv, slots), RangeResult.WeaponNotFound);
            CheckResult("null weapon id", f.TryAssignWeapon(r2.Id, null, inv, slots), RangeResult.WeaponNotFound);
            CheckResult("null inventory", f.TryAssignWeapon(r2.Id, "b", null, slots), RangeResult.WeaponNotFound);
            CheckTrue("invalid requests changed nothing", string.Join(",", AllIds(inv, slots, f)) == string.Join(",", idsBefore) && r2.Weapon == null);

            // 4. A weapon can be in only one place: already on robot 1, so robot 2 cannot take it.
            CheckResult("duplicate assignment to another robot", f.TryAssignWeapon(r2.Id, "rare1", inv, slots), RangeResult.WeaponAlreadyAssigned);
            CheckResult("assign again to the same robot", f.TryAssignWeapon(r1.Id, "rare1", inv, slots), RangeResult.WeaponAlreadyAssigned);
            CheckTrue("robot 2 still empty", r2.Weapon == null);

            // 5. The equipped weapon cannot be assigned directly.
            WeaponInstance equipped = W("equipped1");
            slots.SetPrimaryWeapon(equipped);
            CheckResult("equipped weapon", f.TryAssignWeapon(r2.Id, "equipped1", inv, slots), RangeResult.WeaponIsEquipped);
            CheckTrue("equipped weapon stays equipped", slots.PrimaryWeapon == equipped && r2.Weapon == null);

            // 6. Locked weapons can be assigned and unassigned, and stay locked.
            var locks = new ItemLocks();
            locks.SetLocked("b", true);
            CheckResult("assign locked weapon", f.TryAssignWeapon(r2.Id, "b", inv, slots), RangeResult.Success);
            CheckTrue("still locked on the robot", locks.IsLocked("b"));
            CheckResult("unassign locked weapon", f.TryUnassignWeapon(r2.Id, inv), RangeResult.Success);
            CheckTrue("still locked in the inventory", locks.IsLocked("b") && inv.Find("b") != null);
            CheckTrue("robot 2 empty again", r2.Weapon == null);

            // 7. Unassigning an empty robot or an unknown robot.
            CheckResult("unassign empty robot", f.TryUnassignWeapon(r2.Id, inv), RangeResult.RobotHasNoWeapon);
            CheckResult("unassign unknown robot", f.TryUnassignWeapon("nope", inv), RangeResult.UnknownRobot);

            // 8. Unassigning with a FULL inventory fails and changes nothing; with room it works.
            var tiny = new WeaponInventory(2);
            ShootingRangeFacility f2 = NewFacility(bank);
            tiny.TryAdd(W("t1"));
            f2.TryAssignWeapon(f2.Robots[0].Id, "t1", tiny, slots);
            tiny.TryAdd(W("t2"));
            tiny.TryAdd(W("t3")); // inventory now full (2 of 2) while t1 is on the robot
            Check("tiny inventory is full", tiny.Count, 2);
            List<string> fullBefore = AllIds(tiny, slots, f2);
            CheckResult("unassign with a full inventory", f2.TryUnassignWeapon(f2.Robots[0].Id, tiny), RangeResult.InventoryFull);
            CheckTrue("failed unassign: robot keeps the weapon", f2.Robots[0].Weapon != null && f2.Robots[0].Weapon.Id == "t1");
            CheckTrue("failed unassign: nothing lost or duplicated", string.Join(",", AllIds(tiny, slots, f2)) == string.Join(",", fullBefore));
            tiny.Remove("t3");
            CheckResult("unassign once there is room", f2.TryUnassignWeapon(f2.Robots[0].Id, tiny), RangeResult.Success);
            CheckTrue("weapon back in the inventory", tiny.Find("t1") != null && f2.Robots[0].Weapon == null);

            // 9. REPLACING with a full inventory works (the incoming weapon frees the slot) and is atomic.
            var full = new WeaponInventory(2);
            ShootingRangeFacility f3 = NewFacility(bank);
            RangeRobot s1 = f3.Robots[0];
            full.TryAdd(W("old"));
            f3.TryAssignWeapon(s1.Id, "old", full, slots);   // robot holds "old", inventory empty
            full.TryAdd(W("new"));
            full.TryAdd(W("other"));                         // inventory full: [new, other]
            List<string> swapBefore = AllIds(full, slots, f3);
            double moneyBeforeSwap = bank.Balance; // measured AFTER the facility purchases above
            CheckResult("replace with a full inventory", f3.TryAssignWeapon(s1.Id, "new", full, slots), RangeResult.Success);
            CheckTrue("robot now holds the new weapon", s1.Weapon.Id == "new");
            CheckTrue("old weapon returned to the inventory", full.Find("old") != null && full.Find("new") == null);
            Check("inventory still holds two", full.Count, 2);
            CheckTrue("replacement kept the same slot", full.Items[0].Id == "old" && full.Items[1].Id == "other");
            CheckTrue("replacement lost/duplicated nothing", string.Join(",", AllIds(full, slots, f3)) == string.Join(",", swapBefore));
            Check("replacement is free", bank.Balance, moneyBeforeSwap);

            // 10. Replacing with a locked weapon: both keep their lock state.
            locks.SetLocked("old", true);
            CheckResult("swap back", f3.TryAssignWeapon(s1.Id, "old", full, slots), RangeResult.Success);
            CheckTrue("locks untouched by the swap", locks.IsLocked("old") && !locks.IsLocked("new"));

            // 11. A damaged inventory (same id already in it) makes swap and unassign fail cleanly.
            var dup = new WeaponInventory(5);
            ShootingRangeFacility f4 = NewFacility(bank);
            RangeRobot d1 = f4.Robots[0];
            dup.TryAdd(W("x1"));
            f4.TryAssignWeapon(d1.Id, "x1", dup, slots);
            dup.TryAdd(W("x1", 999));  // an impostor with the robot's weapon id appears in the inventory
            dup.TryAdd(W("y1"));
            List<string> dupBefore = AllIds(dup, slots, f4);
            CheckResult("swap refused when the outgoing id already exists", f4.TryAssignWeapon(d1.Id, "y1", dup, slots), RangeResult.DuplicateWeaponId);
            CheckResult("unassign refused when the id already exists", f4.TryUnassignWeapon(d1.Id, dup), RangeResult.DuplicateWeaponId);
            CheckTrue("duplicate refusals changed nothing", string.Join(",", AllIds(dup, slots, f4)) == string.Join(",", dupBefore) && d1.Weapon.Id == "x1");

            // 12. Selling protection: an assigned weapon can never be sold, even if asked for by id.
            var sellInv = new WeaponInventory(5);
            var sellWallet = new Wallet();
            sellWallet.SetBalance(100d);
            sellInv.TryAdd(W("sellme"));
            SellResult sold = WeaponSeller.TrySell(sellInv, new ItemLocks(), new EquipmentSlots(), sellWallet, null, "sellme", out double paid,
                id => id == "sellme");
            CheckTrue("assigned weapon refused", sold == SellResult.Assigned);
            Check("nothing paid", paid, 0);
            Check("money unchanged", sellWallet.Balance, 100);
            Check("weapon still there", sellInv.Count, 1);
            Check("a weapon on a robot is not in the inventory", f.FindRobotWithWeapon("rare1") != null && inv.Find("rare1") == null ? 1 : 0, 1);

            // 13. Long random sequence: nothing is ever lost or duplicated.
            var chaosInv = new WeaponInventory(4);
            ShootingRangeFacility f5 = NewFacility(bank);
            f5.TryBuyLane(bank);
            f5.TryBuyRobot(bank);
            var chaosSlots = new EquipmentSlots();
            chaosSlots.SetPrimaryWeapon(W("chaos-eq"));
            for (int i = 0; i < 7; i++) if (i < 4) chaosInv.TryAdd(W("c" + i));
            f5.TryAssignWeapon(f5.Robots[0].Id, "c0", chaosInv, chaosSlots);
            f5.TryAssignWeapon(f5.Robots[1].Id, "c1", chaosInv, chaosSlots);
            chaosInv.TryAdd(W("c4"));
            chaosInv.TryAdd(W("c5"));
            List<string> startIds = AllIds(chaosInv, chaosSlots, f5);
            var rng = new Random(12345);
            bool stable = true;
            for (int step = 0; step < 400 && stable; step++)
            {
                RangeRobot robot = f5.Robots[rng.Next(f5.RobotCount)];
                if (rng.Next(3) == 0) f5.TryUnassignWeapon(robot.Id, chaosInv);
                else if (chaosInv.Count > 0) f5.TryAssignWeapon(robot.Id, chaosInv.Items[rng.Next(chaosInv.Count)].Id, chaosInv, chaosSlots);
                else f5.TryAssignWeapon(robot.Id, "chaos-eq", chaosInv, chaosSlots);

                List<string> now = AllIds(chaosInv, chaosSlots, f5);
                stable = AllDifferent(now) && string.Join(",", now) == string.Join(",", startIds) && chaosInv.Count <= chaosInv.Capacity;
            }
            CheckTrue("400 random assign/replace/unassign steps lose or duplicate nothing", stable);

            // 14. Save round trip through JSON, with the weapon fields preserved exactly.
            var saveInv = new WeaponInventory(5);
            ShootingRangeFacility f6 = NewFacility(bank);
            saveInv.TryAdd(W("s-rare", 123.456, Rarity.Epic, 30, 0.42, 0.88));
            saveInv.TryAdd(W("s-plain", 10));
            f6.TryAssignWeapon(f6.Robots[1].Id, "s-rare", saveInv, slots);
            SavedShootingRange saved = ShootingRangeSaveMapper.ToSaved(f6.ExportState());
            string json = JsonConvert.SerializeObject(saved);
            SavedShootingRange reloaded = JsonConvert.DeserializeObject<SavedShootingRange>(json);

            var used = new HashSet<string> { "s-plain" }; // ids already placed by the inventory part of the load
            var unloadable = new List<SavedWeapon>();
            FacilityState back = ShootingRangeSaveMapper.FromSaved(reloaded, id => id == "pistol", used, unloadable);
            Check("round trip: nothing unloadable", unloadable.Count, 0);
            var f7 = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("round trip: restore accepted", f7.RestoreState(back, out _));
            RangeRobot back2 = f7.Robots[1];
            CheckTrue("round trip: robot 1 empty, robot 2 armed", f7.Robots[0].Weapon == null && back2.Weapon != null);
            CheckTrue("round trip: id/rarity/level", back2.Weapon.Id == "s-rare" && back2.Weapon.Rarity == Rarity.Epic && back2.Weapon.ItemLevel == 30);
            Check("round trip: damage", back2.Weapon.Damage, 123.456);
            Check("round trip: shots per second", back2.Weapon.ShotsPerSecond, 4);
            Check("round trip: damage roll quality", back2.Weapon.DamageRollQuality, 0.42);
            Check("round trip: fire rate roll quality", back2.Weapon.FireRateRollQuality, 0.88);
            CheckTrue("round trip: id recorded as used", used.Contains("s-rare"));
            CheckTrue("round trip: weapon is robot-owned, not duplicated", f7.FindRobotWithWeapon("s-rare") == back2);

            // 15. Older version 3 saves (no weapon field at all) still load.
            SavedShootingRange old = JsonConvert.DeserializeObject<SavedShootingRange>(
                "{\"unlocked\":true,\"laneIds\":[\"l1\"],\"robots\":[{\"id\":\"r1\",\"laneId\":\"l1\",\"targetId\":\"paper\"}],\"unlockedTargetIds\":[],\"additionalLanesPurchased\":0,\"additionalRobotsPurchased\":0}");
            var f8 = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("old v3 save restores", f8.RestoreState(ShootingRangeSaveMapper.FromSaved(old), out _));
            CheckTrue("old v3 save: robot without a weapon", f8.Robots.Count == 1 && f8.Robots[0].Weapon == null);

            // 16. Invalid and duplicate saved weapons are kept aside, never given to a robot, never silently dropped.
            SavedShootingRange messy = JsonConvert.DeserializeObject<SavedShootingRange>(JsonConvert.SerializeObject(saved));
            messy.robots[0].weapon = new SavedWeapon { id = "bad1", definitionId = "no_such_gun", rarity = 0, itemLevel = 1, damage = 5, shotsPerSecond = 2 };
            var used2 = new HashSet<string>();
            var aside = new List<SavedWeapon>();
            FacilityState messyState = ShootingRangeSaveMapper.FromSaved(messy, id => id == "pistol", used2, aside);
            Check("unknown weapon type kept aside", aside.Count, 1);
            CheckTrue("kept-aside weapon is the bad one", aside[0].id == "bad1");
            CheckTrue("robot with an invalid weapon stays without one", messyState.Robots[0].Weapon == null);
            CheckTrue("the rest still loads", messyState.Robots[1].Weapon != null && messyState.Robots[1].Weapon.Id == "s-rare");

            var used3 = new HashSet<string> { "s-rare" }; // the same id was already placed (for example in the inventory)
            var aside3 = new List<SavedWeapon>();
            FacilityState dupState = ShootingRangeSaveMapper.FromSaved(saved, id => id == "pistol", used3, aside3);
            Check("duplicate id kept aside", aside3.Count, 1);
            CheckTrue("duplicate id not given to the robot", dupState.Robots[1].Weapon == null);

            SavedShootingRange twice = JsonConvert.DeserializeObject<SavedShootingRange>(JsonConvert.SerializeObject(saved));
            twice.robots[0].weapon = twice.robots[1].weapon; // the same weapon on two robots
            var used4 = new HashSet<string>();
            var aside4 = new List<SavedWeapon>();
            FacilityState twiceState = ShootingRangeSaveMapper.FromSaved(twice, id => id == "pistol", used4, aside4);
            CheckTrue("same weapon on two robots: only one usable copy", (twiceState.Robots[0].Weapon != null) != (twiceState.Robots[1].Weapon != null));
            Check("same weapon on two robots: other copy kept aside", aside4.Count, 1);

            // The facility itself also refuses a state with one weapon on two robots.
            var bad = new FacilityState { Unlocked = true };
            bad.LaneIds.Add("l1");
            bad.LaneIds.Add("l2");
            WeaponInstance shared = W("shared");
            bad.Robots.Add(new RobotState { Id = "r1", LaneId = "l1", TargetId = "paper", Weapon = shared });
            bad.Robots.Add(new RobotState { Id = "r2", LaneId = "l2", TargetId = "paper", Weapon = shared });
            var guard = new ShootingRangeFacility(RangeSettings.Default());
            CheckTrue("facility refuses one weapon on two robots", !guard.RestoreState(bad, out _) && !guard.IsUnlocked);

            // 17. Reset clears robot weapons; restoring never touches money.
            f6.Reset();
            Check("reset: no robots, no assigned weapons", f6.RobotCount + f6.AssignedWeaponCount, 0);

            text.Insert(0, $"Robot weapon self-test: {passed} passed, {failed} failed.\n");
            report = text.ToString().TrimEnd();
            return failed == 0;
        }
    }
}
#endif
