using System.Collections.Generic;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Loot
{
    /// <summary>Phase 8: remembers the ground pickups that exist right now, so leaving an arena can keep them (never silently destroys loot).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class LootRegistry
    {
        private static readonly List<LootPickup> active = new List<LootPickup>(64);
        public static int Count { get { return active.Count; } }
        public static void Add(LootPickup p) { if (p != null && !active.Contains(p)) active.Add(p); }
        public static void Remove(LootPickup p) { active.Remove(p); }
        public static List<LootPickup> All { get { return active; } }
    }

    /// <summary>One uncollected item kept for an arena: the weapon itself and where it lay.</summary>
    public struct StashedLoot { public WeaponInstance weapon; public Vector3 position; }
}
