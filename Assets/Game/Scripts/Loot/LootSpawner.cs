using InfinityForge.Presentation;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;

namespace InfinityForge.Loot
{
    /// <summary>
    /// One per scene. Rolls drops from a LootTableConfig and creates the ground pickups.
    /// Placeholder visual: a small colored cube (art comes later).
    /// </summary>
    public class LootSpawner : MonoBehaviour
    {
        [SerializeField] private WeaponCatalog catalog;

        [Tooltip("How close the player must be to collect a pickup.")]
        [SerializeField, Min(0.1f)] private float pickupRadius = 1.5f;

        [Tooltip("Seconds before an uncollected pickup disappears. 0 = never.")]
        [SerializeField, Min(0f)] private float pickupLifetimeSeconds = 600f;

        [SerializeField, Min(0.1f)] private float pickupSize = 0.45f;

        [Tooltip("Material for pickup cubes (use a URP Lit material). Needed for builds: the automatic default material turns pink there. The rarity color is applied on top.")]
        [SerializeField] private Material pickupMaterial;

        [Header("Weapon artwork (V4/V5)")]
        [Tooltip("When set, pickups show the weapon's real model (rarity-tinted, simplified) instead of the coloured cube. The cube stays as the invisible anchor, so pickup behaviour is unchanged. Empty = old cube look.")]
        [SerializeField] private WeaponVisualCatalog weaponVisuals;

        public Material PickupMaterial { get { return pickupMaterial; } }
        public float PickupRadius { get { return pickupRadius; } }

        private IRandomSource random;
        private WeaponGenerator generator;
        private MaterialPropertyBlock colorBlock;

        private void Awake()
        {
            if (catalog == null || catalog.generationConfig == null)
            {
                Debug.LogError("LootSpawner: assign a Weapon Catalog that has a Generation Config.", this);
                return;
            }
            if (pickupMaterial == null)
                Debug.LogWarning("LootSpawner: no Pickup Material assigned. Pickups will look pink in builds.", this);

            random = new SystemRandomSource();
            generator = new WeaponGenerator(catalog.generationConfig, random);
            InfinityForge.Progression.ProgressionRuntime.RegisterRarityWeights(catalog.generationConfig);   // lets the character page show real rarity chances
        }

        /// <summary>
        /// Rolls the drop chance and, on success, generates a weapon and drops it at the position.
        /// Pass guaranteed = true to skip the chance roll (developer testing).
        /// Returns the dropped weapon or null.
        /// </summary>
        public WeaponInstance TryDrop(LootTableConfig table, Vector3 position, bool guaranteed = false)
        {
            if (generator == null || table == null) return null;
            // Phase 7: drop chance bonuses (talents) change HOW OFTEN gear drops; the rarity bonus (Luck, talents) changes WHICH rarity. They are separate.
            if (!guaranteed && random.NextDouble() >= InfinityForge.Progression.ProgressionRuntime.DropChance(table.equipmentDropChance)) return null;

            WeaponDefinition definition = table.PickDefinition(random);
            if (definition == null) return null;

            WeaponInstance weapon = generator.GenerateRandom(definition, table.itemLevel, InfinityForge.Progression.ProgressionRuntime.RarityBonus);
            CreatePickup(weapon, definition, position);
            return weapon;
        }

        /// <summary>
        /// Phase 8 arena drop: the table decides WHICH weapon types, the arena decides the chance, the item-level range and an extra rarity bonus (bosses).
        /// <paramref name="chanceMultiplier"/> multiplies the table's drop chance (class, arena upgrade, mastery); Phase 7 drop-chance bonuses still apply on top.
        /// </summary>
        public WeaponInstance TryDropArena(LootTableConfig table, Vector3 position, double chanceMultiplier, int itemLevelMin, int itemLevelMax, double extraRarityBonus, bool guaranteed)
        {
            if (generator == null || table == null) return null;
            double chance = System.Math.Min(1d, table.equipmentDropChance * System.Math.Max(0d, chanceMultiplier));
            if (!guaranteed && random.NextDouble() >= InfinityForge.Progression.ProgressionRuntime.DropChance(chance)) return null;
            int lo = System.Math.Max(1, itemLevelMin), hi = System.Math.Max(lo, itemLevelMax);
            int level = lo + (int)(random.NextDouble() * (hi - lo + 1));
            if (level > hi) level = hi;
            // Phase 10: the drop already succeeded; a category weight decides weapon vs armour/accessory (the overall drop chance is unchanged).
            if (InfinityForge.Extended.GearLoot.TryDivert(position, level, InfinityForge.Progression.ProgressionRuntime.RarityBonus + System.Math.Max(0d, extraRarityBonus), this)) return null;
            WeaponDefinition definition = table.PickDefinition(random);
            if (definition == null) return null;
            WeaponInstance weapon = generator.GenerateRandom(definition, level, InfinityForge.Progression.ProgressionRuntime.RarityBonus + System.Math.Max(0d, extraRarityBonus));
            CreatePickup(weapon, definition, position);
            return weapon;
        }

        /// <summary>Phase 8: puts a previously stashed item back on the ground (returning to an arena). The weapon object is the same one, so nothing is duplicated.</summary>
        public bool RestorePickup(WeaponInstance weapon, Vector3 position)
        {
            if (weapon == null || catalog == null || !catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition)) return false;
            CreatePickup(weapon, definition, position);
            return true;
        }

        // Sets the color per pickup without creating a new material for each one.
        private void ApplyColor(Renderer target, Color color)
        {
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            target.GetPropertyBlock(colorBlock);
            colorBlock.SetColor("_BaseColor", color); // URP shaders
            colorBlock.SetColor("_Color", color);     // other shaders
            target.SetPropertyBlock(colorBlock);
        }

        // V4/V5: the real weapon model lies on the ground as the pickup's picture. Visual only; the cube root keeps all pickup logic.
        private void AttachWeaponModel(GameObject pickup, Renderer cubeRenderer, WeaponInstance weapon, WeaponDefinition definition, RarityTier tier)
        {
            if (weaponVisuals == null || !weaponVisuals.TryGetEntry(definition.id, definition.category, out WeaponVisualEntry entry)) return;
            GameObject model = Instantiate(entry.prefab, pickup.transform);
            model.name = "WeaponModel";
            model.transform.localScale = Vector3.one * (entry.lootScale / Mathf.Max(0.01f, pickupSize));
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, (float)(random.NextDouble() * 360d), 0f) * Quaternion.Euler(0f, 0f, 14f);
            WeaponVisualRig rig = WeaponVisualRig.Bind(model);
            rig.ApplyRarity(weapon.Rarity, tier != null ? tier.color : Color.white, weaponVisuals.GetProfile(weapon.Rarity));
            rig.SetSimplified(true);
            if (cubeRenderer != null) cubeRenderer.enabled = false;
        }

        private void CreatePickup(WeaponInstance weapon, WeaponDefinition definition, Vector3 position)
        {
            RarityTier tier = catalog.FindTier(weapon.Rarity);
            string rarityName = tier != null ? tier.displayName : weapon.Rarity.ToString();
            string label = $"{rarityName} {definition.displayName} (Lv {weapon.ItemLevel})";

            float offsetX = (float)(random.NextDouble() - 0.5d);
            float offsetZ = (float)(random.NextDouble() - 0.5d);

            GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = "Pickup " + label;
            pickup.transform.position = new Vector3(position.x + offsetX, pickupSize * 0.5f + 0.15f, position.z + offsetZ);
            pickup.transform.localScale = Vector3.one * pickupSize;

            Collider collider = pickup.GetComponent<Collider>();
            if (collider != null) Destroy(collider); // collected by distance, no physics needed

            Renderer pickupRenderer = pickup.GetComponent<Renderer>();
            if (pickupRenderer != null)
            {
                if (pickupMaterial != null) pickupRenderer.sharedMaterial = pickupMaterial;
                if (tier != null) ApplyColor(pickupRenderer, tier.color);
            }

            LootPickup pickupLogic = pickup.AddComponent<LootPickup>();
            pickupLogic.Initialize(weapon, label, pickupRadius, pickupLifetimeSeconds);
            // Minimap (V6-V8 revision): a display-only marker in the rarity colour; the pickup removes it when it disappears.
            pickupLogic.SetMapMarker(InfinityForge.Maps.MapMarkerRegistry.Register(pickup.transform, InfinityForge.Maps.MapMarkerKind.Loot,
                tier != null ? (Color32)tier.color : new Color32(255, 255, 255, 255), (int)weapon.Rarity, null));
            AttachWeaponModel(pickup, pickupRenderer, weapon, definition, tier);

            // Presentation (V2.6): rarity effects on the ground and a drop burst. Colour = the existing rarity tier colour.
            Color rarityColor = tier != null ? tier.color : Color.white;
            LootVisual.Attach(pickup, weapon.Rarity, rarityColor);
            PresentationEvents.RaiseLootDropped(new LootEvent { position = pickup.transform.position, rarity = weapon.Rarity, color = rarityColor });
        }
    }
}
