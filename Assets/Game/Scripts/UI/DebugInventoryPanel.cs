using System.Globalization;
using InfinityForge.Inventory;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// TEMPORARY: weapon list with select, compare and equip. Press I to open or close it.
    /// Only presentation lives here; equipping goes through PlayerEquipment, comparison rules through
    /// WeaponComparison, numbers through WeaponStats. The player can still move while it is open.
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    [RequireComponent(typeof(PlayerEquipment))]
    public class DebugInventoryPanel : MonoBehaviour
    {
        private const float LabelColumn = 150f;
        private const float ValueColumn = 225f;

        private PlayerInventory playerInventory;
        private PlayerEquipment equipment;
        private WeaponController weaponController;
        private bool open;
        private Vector2 scroll;
        private string selectedId;
        private GUIStyle label;
        private GUIStyle title;
        private GUIStyle itemButton;
        private GUIStyle button;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventory>();
            equipment = GetComponent<PlayerEquipment>();
            weaponController = GetComponent<WeaponController>();
        }

        // In "virtual" units; OnGUI scales everything by UiTheme.ScaleFactor.
        private static Rect VirtualRect => new Rect(20f, 170f, 700f, Screen.height / UiTheme.ScaleFactor - 190f);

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
            Vector2 guiPosition = new Vector2(position.x, Screen.height - position.y) / UiTheme.ScaleFactor;
            return VirtualRect.Contains(guiPosition);
        }

        private static string Number(double value)
            => value >= 1000d ? NumberFormatter.Format(value) : value.ToString("0.##", CultureInfo.InvariantCulture);

        private void CreateStyles()
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            itemButton = new GUIStyle(GUI.skin.button) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
            button = new GUIStyle(GUI.skin.button) { fontSize = 22, fontStyle = FontStyle.Bold };
        }

        private void OnGUI()
        {
            if (!open) return;
            if (label == null) CreateStyles();

            float scale = UiTheme.ScaleFactor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            WeaponInventory inventory = playerInventory.Inventory;
            WeaponCatalog catalog = playerInventory.Catalog;
            Rect rect = VirtualRect;

            if (selectedId != null && inventory.Find(selectedId) == null) selectedId = null;

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label($"Weapons  {inventory.Count} / {inventory.Capacity}", title);
            DrawEquippedLine(catalog);

            DrawList(inventory, catalog, rect.height * 0.34f);
            DrawComparison(inventory, catalog);

            GUILayout.Space(6f);
            GUI.enabled = selectedId != null;
            if (GUILayout.Button("Equip selected weapon", button, GUILayout.Height(40f)))
            {
                if (equipment.TryEquip(selectedId)) selectedId = null;
            }
            GUI.enabled = true;

            GUILayout.FlexibleSpace();
            GUILayout.Label("Click a weapon to select it. Press I to close.", label);
            GUILayout.EndArea();

            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawEquippedLine(WeaponCatalog catalog)
        {
            if (!equipment.HasWeapon)
            {
                GUILayout.Label("Equipped: nothing", label);
                return;
            }

            Color previous = GUI.contentColor;
            GUI.contentColor = RarityColor(catalog, equipment.Weapon.Rarity);
            GUILayout.Label($"Equipped: {DisplayName(catalog, equipment.Weapon)}", label);
            GUI.contentColor = previous;

            if (weaponController != null && weaponController.HasEquippedWeapon)
            {
                WeaponStats effective = weaponController.EffectiveStats;
                GUILayout.Label(
                    $"With your training: Dmg {Number(effective.Damage)}   {Number(effective.ShotsPerSecond)}/s   DPS {Number(effective.Dps)}",
                    label);
            }
        }

        private void DrawList(WeaponInventory inventory, WeaponCatalog catalog, float height)
        {
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(height));

            Color previousContent = GUI.contentColor;
            Color previousBackground = GUI.backgroundColor;

            for (int i = inventory.Count - 1; i >= 0; i--) // newest first
            {
                WeaponInstance weapon = inventory.Items[i];
                GUI.contentColor = RarityColor(catalog, weapon.Rarity);
                GUI.backgroundColor = weapon.Id == selectedId ? UiTheme.SelectedBackground : Color.white;
                if (GUILayout.Button(DisplayName(catalog, weapon), itemButton)) selectedId = weapon.Id;
            }

            GUI.contentColor = previousContent;
            GUI.backgroundColor = previousBackground;
            GUILayout.EndScrollView();
        }

        private void DrawComparison(WeaponInventory inventory, WeaponCatalog catalog)
        {
            WeaponInstance candidate = selectedId != null ? inventory.Find(selectedId) : null;
            WeaponInstance current = equipment.HasWeapon ? equipment.Weapon : null;

            WeaponDefinition candidateDefinition = null;
            bool hasCandidate = candidate != null && catalog != null
                && catalog.TryGetDefinition(candidate.DefinitionId, out candidateDefinition);
            bool hasCurrent = current != null && equipment.HasWeapon;

            WeaponStats candidateStats = hasCandidate ? WeaponStats.FromInstance(candidate, candidateDefinition) : default;
            WeaponStats currentStats = hasCurrent ? equipment.BaseStats : default;

            GUILayout.Space(6f);
            Row("Base stats", "Selected", UiTheme.Muted, "Equipped", UiTheme.Muted);
            Row("Name",
                hasCandidate ? candidateDefinition.displayName : "-", UiTheme.Neutral,
                hasCurrent ? equipment.Definition.displayName : "-", UiTheme.Neutral);
            Row("Rarity",
                hasCandidate ? RarityName(catalog, candidate.Rarity) : "-", hasCandidate ? RarityColor(catalog, candidate.Rarity) : UiTheme.Neutral,
                hasCurrent ? RarityName(catalog, current.Rarity) : "-", hasCurrent ? RarityColor(catalog, current.Rarity) : UiTheme.Neutral);

            NumberRow("Item level", hasCandidate, hasCurrent,
                hasCandidate ? candidate.ItemLevel : 0, hasCurrent ? current.ItemLevel : 0, "0");
            NumberRow("Damage", hasCandidate, hasCurrent, candidateStats.Damage, currentStats.Damage, null);
            NumberRow("Fire rate", hasCandidate, hasCurrent, candidateStats.ShotsPerSecond, currentStats.ShotsPerSecond, null, "/s");
            NumberRow("Base DPS", hasCandidate, hasCurrent, candidateStats.Dps, currentStats.Dps, null);
            NumberRow("Bullet speed", hasCandidate, hasCurrent, candidateStats.BulletSpeed, currentStats.BulletSpeed, null);
            NumberRow("Range", hasCandidate, hasCurrent, candidateStats.Range, currentStats.Range, null);
        }

        private void NumberRow(string rowLabel, bool hasCandidate, bool hasCurrent,
            double candidateValue, double currentValue, string format, string suffix = "")
        {
            string candidateText = hasCandidate ? Format(candidateValue, format) + suffix : "-";
            string currentText = hasCurrent ? Format(currentValue, format) + suffix : "-";
            Color candidateColor = hasCandidate && hasCurrent
                ? UiTheme.ColorFor(WeaponComparison.Compare(candidateValue, currentValue))
                : UiTheme.Neutral;
            Row(rowLabel, candidateText, candidateColor, currentText, UiTheme.Neutral);
        }

        private static string Format(double value, string format)
            => format != null ? value.ToString(format, CultureInfo.InvariantCulture) : Number(value);

        private void Row(string rowLabel, string candidateText, Color candidateColor, string currentText, Color currentColor)
        {
            Color previous = GUI.contentColor;
            GUILayout.BeginHorizontal();
            GUI.contentColor = UiTheme.Muted;
            GUILayout.Label(rowLabel, label, GUILayout.Width(LabelColumn));
            GUI.contentColor = candidateColor;
            GUILayout.Label(candidateText, label, GUILayout.Width(ValueColumn));
            GUI.contentColor = currentColor;
            GUILayout.Label(currentText, label, GUILayout.Width(ValueColumn));
            GUILayout.EndHorizontal();
            GUI.contentColor = previous;
        }

        private static Color RarityColor(WeaponCatalog catalog, Rarity rarity)
        {
            RarityTier tier = catalog != null ? catalog.FindTier(rarity) : null;
            return tier != null ? tier.color : Color.white;
        }

        private static string RarityName(WeaponCatalog catalog, Rarity rarity)
        {
            RarityTier tier = catalog != null ? catalog.FindTier(rarity) : null;
            return tier != null ? tier.displayName : rarity.ToString();
        }

        private static string DisplayName(WeaponCatalog catalog, WeaponInstance weapon)
        {
            string weaponName = weapon.DefinitionId;
            if (catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition))
                weaponName = definition.displayName;
            return $"{RarityName(catalog, weapon.Rarity)} {weaponName}   Lv {weapon.ItemLevel}   Dmg {Number(weapon.Damage)}   {Number(weapon.ShotsPerSecond)}/s";
        }
    }
}
