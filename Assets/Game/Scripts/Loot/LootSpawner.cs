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
        }

        /// <summary>
        /// Rolls the drop chance and, on success, generates a weapon and drops it at the position.
        /// Pass guaranteed = true to skip the chance roll (developer testing).
        /// Returns the dropped weapon or null.
        /// </summary>
        public WeaponInstance TryDrop(LootTableConfig table, Vector3 position, bool guaranteed = false)
        {
            if (generator == null || table == null) return null;
            if (!guaranteed && random.NextDouble() >= table.equipmentDropChance) return null;

            WeaponDefinition definition = table.PickDefinition(random);
            if (definition == null) return null;

            WeaponInstance weapon = generator.GenerateRandom(definition, table.itemLevel);
            CreatePickup(weapon, definition, position);
            return weapon;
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

            pickup.AddComponent<LootPickup>().Initialize(weapon, label, pickupRadius, pickupLifetimeSeconds);

            // Presentation (V2.6): rarity effects on the ground and a drop burst. Colour = the existing rarity tier colour.
            Color rarityColor = tier != null ? tier.color : Color.white;
            LootVisual.Attach(pickup, weapon.Rarity, rarityColor);
            PresentationEvents.RaiseLootDropped(new LootEvent { position = pickup.transform.position, rarity = weapon.Rarity, color = rarityColor });
        }
    }
}
