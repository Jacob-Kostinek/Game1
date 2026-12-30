using InfinityForge.Inventory;
using InfinityForge.Presentation;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Loot
{
    /// <summary>
    /// A weapon lying on the ground. Walk close to collect it. If the inventory is full it stays
    /// until it expires. Created by LootSpawner.
    /// </summary>
    public class LootPickup : MonoBehaviour
    {
        private WeaponInstance weapon;
        private string label;
        private float radius;
        private float expireAt;
        private PlayerInventory playerInventory;
        private float nextFullNotice;

        private InfinityForge.Maps.MapMarker mapMarker;

        public WeaponInstance Weapon { get { return weapon; } }
        private void OnEnable() { LootRegistry.Add(this); }
        private void OnDisable() { LootRegistry.Remove(this); }

        /// <summary>Remembers the minimap marker so it is removed together with this pickup (display only).</summary>
        public void SetMapMarker(InfinityForge.Maps.MapMarker marker) { mapMarker = marker; }

        private void OnDestroy()
        {
            InfinityForge.Maps.MapMarkerRegistry.Unregister(mapMarker);
            mapMarker = null;
        }

        public void Initialize(WeaponInstance weapon, string label, float radius, float lifetimeSeconds)
        {
            this.weapon = weapon;
            this.label = label;
            this.radius = radius;
            expireAt = lifetimeSeconds > 0f ? Time.time + lifetimeSeconds : 0f;
        }

        private void Update()
        {
            if (weapon == null) return;

            if (expireAt > 0f && Time.time >= expireAt)
            {
                Destroy(gameObject);
                return;
            }

            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

            if (playerInventory == null)
            {
                playerInventory = FindAnyObjectByType<PlayerInventory>();
                if (playerInventory == null) return;
            }

            Vector3 offset = playerInventory.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius) return;

            TryPickup();
        }

        /// <summary>Phase 9 (automatic collection): picks this item up now if the inventory has room. Same path as walking over it.</summary>
        public bool ForceCollect()
        {
            if (weapon == null) return false;
            if (playerInventory == null) { playerInventory = FindAnyObjectByType<PlayerInventory>(); if (playerInventory == null) return false; }
            return TryPickup();
        }

        private bool TryPickup()
        {
            if (playerInventory.Inventory.TryAdd(weapon))
            {
                Debug.Log($"Picked up {label}");
                LootVisual visual = GetComponent<LootVisual>();      // presentation only (V2.6)
                if (visual != null)
                    PresentationEvents.RaiseLootCollected(new LootEvent { position = transform.position, rarity = visual.Rarity, color = visual.Color, label = label });
                weapon = null;
                Destroy(gameObject);
                return true;
            }
            else if (Time.time >= nextFullNotice)
            {
                // The inventory is full: the item stays on the ground. Tell the player (presentation only), at most every few seconds.
                nextFullNotice = Time.time + 4f;
                LootVisual full = GetComponent<LootVisual>();
                PresentationEvents.RaiseInventoryFull(new LootEvent { position = transform.position, rarity = full != null ? full.Rarity : default, color = full != null ? full.Color : Color.white, label = label });
            }
            return false;
        }
    }
}
