using System.Globalization;
using InfinityForge.Inventory;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// TEMPORARY: plain list of the weapons the player owns. Press I to open or close it.
    /// The player can still move while it is open. Replaced by the real interface later.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class DebugInventoryPanel : MonoBehaviour
    {
        private PlayerInventory playerInventory;
        private bool open;
        private Vector2 scroll;
        private GUIStyle label;
        private GUIStyle title;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventory>();
        }

        private static Rect PanelRect => new Rect(20, 170, 640, Screen.height - 190);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.iKey.wasPressedThisFrame) open = !open;

            if (open && IsMouseOverPanel()) UiPointer.ReportOver();
        }

        private void OnDisable()
        {
            open = false;
        }

        private static bool IsMouseOverPanel()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;

            Vector2 position = mouse.position.ReadValue();
            Vector2 guiPosition = new Vector2(position.x, Screen.height - position.y);
            return PanelRect.Contains(guiPosition);
        }

        private static string Stat(double value)
            => value >= 1000d ? NumberFormatter.Format(value) : value.ToString("0.##", CultureInfo.InvariantCulture);

        private void OnGUI()
        {
            if (!open) return;

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 20 };
                title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            }

            WeaponInventory inventory = playerInventory.Inventory;
            WeaponCatalog catalog = playerInventory.Catalog;

            GUILayout.BeginArea(PanelRect, GUI.skin.box);
            GUILayout.Label($"Weapons  {inventory.Count} / {inventory.Capacity}", title);
            scroll = GUILayout.BeginScrollView(scroll);

            Color previous = GUI.contentColor;
            for (int i = inventory.Count - 1; i >= 0; i--) // newest first
            {
                WeaponInstance weapon = inventory.Items[i];

                string weaponName = weapon.DefinitionId;
                if (catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition))
                    weaponName = definition.displayName;

                string rarityName = weapon.Rarity.ToString();
                Color color = Color.white;
                RarityTier tier = catalog != null ? catalog.FindTier(weapon.Rarity) : null;
                if (tier != null)
                {
                    rarityName = tier.displayName;
                    color = tier.color;
                }

                GUI.contentColor = color;
                GUILayout.Label(
                    $"{rarityName} {weaponName}   Lv {weapon.ItemLevel}   Dmg {Stat(weapon.Damage)}   {Stat(weapon.ShotsPerSecond)}/s",
                    label);
            }
            GUI.contentColor = previous;

            GUILayout.EndScrollView();
            GUILayout.Label("Press I to close.", label);
            GUILayout.EndArea();
        }
    }
}
