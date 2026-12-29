using System;
using InfinityForge.Combat;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Presentation
{
    public enum HitSurface { Enemy = 0, Obstacle = 1, Ground = 2 }

    public struct ShotEvent
    {
        public Vector3 muzzle;
        public Vector3 direction;
        public WeaponCategory category;
        public string weaponId;
        /// <summary>The projectile object (a trail follows it). May be null.</summary>
        public Transform projectile;
        /// <summary>V4/V5: where the weapon MODEL's barrel is (visual muzzle). Valid only when hasVisualMuzzle. Presentation only: the
        /// authoritative projectile origin stays in <see cref="muzzle"/> and is never changed by this.</summary>
        public Vector3 visualMuzzle;
        public bool hasVisualMuzzle;
        /// <summary>Per-weapon-model multiplier for the muzzle flash size (1 = unchanged).</summary>
        public float flashScale;
    }

    public struct ImpactEvent
    {
        public Vector3 point;
        public Vector3 normal;
        public HitSurface surface;
        public WeaponCategory category;
        public string weaponId;
        public bool critical;
    }

    public struct DamageEvent
    {
        public Damageable target;
        /// <summary>Damage actually applied (already limited by the target's remaining health).</summary>
        public double amount;
        public bool critical;
        public bool killed;
        public Vector3 position;
    }

    public struct LootEvent
    {
        public Vector3 position;
        public Rarity rarity;
        public Color color;
        /// <summary>Display name of the item (for notifications). May be null.</summary>
        public string label;
    }

    /// <summary>
    /// One-way notifications from gameplay to presentation (V2.6). Gameplay only RAISES these; it never reads anything back, so
    /// effects cannot change a gameplay result. Every raise is wrapped in try/catch: an error inside a presentation listener is
    /// logged once and swallowed, never thrown into combat. With no listeners (or the whole service missing) gameplay behaves identically.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class PresentationEvents
    {
        public static event Action<ShotEvent> Shot;
        public static event Action<ImpactEvent> Impact;
        public static event Action<DamageEvent> Damage;
        public static event Action<LootEvent> LootDropped;
        public static event Action<LootEvent> LootCollected;
        /// <summary>The player walked over loot but the inventory was full (V3 notifications).</summary>
        public static event Action<LootEvent> InventoryFull;

        private static bool loggedError;

        public static void RaiseShot(ShotEvent e) { try { Shot?.Invoke(e); } catch (Exception ex) { Report(ex); } }
        public static void RaiseImpact(ImpactEvent e) { try { Impact?.Invoke(e); } catch (Exception ex) { Report(ex); } }
        public static void RaiseDamage(DamageEvent e) { try { Damage?.Invoke(e); } catch (Exception ex) { Report(ex); } }
        public static void RaiseLootDropped(LootEvent e) { try { LootDropped?.Invoke(e); } catch (Exception ex) { Report(ex); } }
        public static void RaiseLootCollected(LootEvent e) { try { LootCollected?.Invoke(e); } catch (Exception ex) { Report(ex); } }
        public static void RaiseInventoryFull(LootEvent e) { try { InventoryFull?.Invoke(e); } catch (Exception ex) { Report(ex); } }

        private static void Report(Exception ex)
        {
            if (loggedError) return;
            loggedError = true;
            Debug.LogWarning("[Presentation] A presentation listener threw an exception (gameplay is not affected; further errors are not logged): " + ex);
        }
    }
}
