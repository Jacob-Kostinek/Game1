#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.RangeView;
using InfinityForge.UI;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Benchmarks
{
    /// <summary>
    /// V6-V8 benchmark helper: builds a THROW-AWAY full-size test facility (every lane owned, every lane with a robot, a weapon and a target) and
    /// draws it with a real RangeViewScene, so the cost of the facility view can be measured next to the arena. It owns its own facility,
    /// wallet and inventory: the player's facility, money, weapons and save are never touched and nothing here is saved.
    /// </summary>
    public sealed class RangeViewBenchmarkRig : IDisposable
    {
        private readonly RangeViewScene scene;
        private readonly ShootingRangeFacility facility;
        private readonly List<TargetDefinition> targets = TargetDefinition.DefaultTargets();
        private readonly List<WeaponInstance> unassigned = new List<WeaponInstance>();
        private readonly Func<WeaponInstance, Color> color = w => Color.white;

        public int Lanes { get; private set; }
        public int Robots { get { return facility.RobotCount; } }
        public bool UsesFacilityKit { get; private set; }

        private RangeViewBenchmarkRig(RangeViewSettings settings, ShootingRangeFacility facility, WeaponVisualCatalog visuals, WeaponCatalog weapons)
        {
            this.facility = facility;
            scene = new RangeViewScene(settings) { WeaponVisuals = visuals, WeaponCatalog = weapons, UnassignedWeapons = unassigned };
            UsesFacilityKit = settings.FacilityKit != null;
        }

        /// <summary>Builds the rig, or returns null with a reason (no Shooting Range page in the scene).</summary>
        public static RangeViewBenchmarkRig Create(int lanes, out string problem)
        {
            problem = null;
            var page = UnityEngine.Object.FindAnyObjectByType<ShootingRangePageView>(FindObjectsInactive.Include);
            if (page == null) { problem = "no ShootingRangePageView found in the scene (start from the Arena scene)"; return null; }
            lanes = Mathf.Clamp(lanes, 1, RangeViewPaging.MaxPageSize);

            var settings = new RangeSettings(1, 0d, lanes, lanes, 0.6d, 0d, 0d, 1d, 1d, lanes, lanes, "paper");
            int ids = 0;
            var facility = new ShootingRangeFacility(settings, () => "bench" + (++ids));
            var wallet = new Wallet();
            wallet.SetBalance(1e12);
            facility.TryUnlock(1, wallet);
            facility.TryUnlockTarget(targetsLookup("wooden"), wallet);
            facility.TryUnlockTarget(targetsLookup("steel"), wallet);

            var inventory = new WeaponInventory(200);
            var slots = new EquipmentSlots();
            PlayerInventory playerInventory = UnityEngine.Object.FindAnyObjectByType<PlayerInventory>();
            PlayerWeaponVisuals pwv = UnityEngine.Object.FindAnyObjectByType<PlayerWeaponVisuals>();
            WeaponVisualCatalog visuals = pwv != null ? pwv.Catalog : null;
            WeaponCatalog weapons = playerInventory != null ? playerInventory.Catalog : null;

            var rig = new RangeViewBenchmarkRig(page.RangeViewSettingsInUse.CloneWithPageSize(lanes), facility, visuals, weapons);
            rig.Lanes = lanes;

            string[] weaponIds = { "weapon_pistol", "weapon_smg", "weapon_assault_rifle" };
            if (visuals != null && visuals.entries.Count > 0)
            {
                weaponIds = new string[visuals.entries.Count];
                for (int i = 0; i < weaponIds.Length; i++) weaponIds[i] = visuals.entries[i].weaponId;
            }
            var targetIds = new[] { "paper", "wooden", "steel" };
            for (int i = 0; i < facility.Robots.Count; i++)
            {
                if (i % 5 == 4) continue;      // every fifth robot has no weapon (idle robots)
                string id = "bw" + i;
                inventory.TryAdd(new WeaponInstance(id, weaponIds[i % weaponIds.Length], (Rarity)(i % 7), 1, 12d + i, 3d + (i % 4) * 2d, 0.5d, 0.5d));
                facility.TryAssignWeapon(facility.Robots[i].Id, id, inventory, slots);
                facility.TrySelectTarget(facility.Robots[i].Id, rig.Target(targetIds[i % 3]));
            }
            for (int i = 0; i < 4; i++) rig.unassigned.Add(new WeaponInstance("bu" + i, weaponIds[i % weaponIds.Length], (Rarity)((i * 2) % 7), 1, 10d, 4d, 0.5d, 0.5d));

            rig.scene.Show();
            rig.scene.Refresh(facility, rig.Target, rig.color, 0);
            return rig;
        }

        private static TargetDefinition targetsLookup(string id)
        {
            foreach (TargetDefinition t in TargetDefinition.DefaultTargets()) if (t.id == id) return t;
            return null;
        }

        private TargetDefinition Target(string id) { return targets.Find(t => t.id == id); }

        public void Tick(float dt) { scene.Tick(dt); }

        public void Dispose() { scene.Dispose(); }
    }
}
#endif
