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
    [RequireComponent(typeof(PlayerWeaponTrading))]
    public class DebugInventoryPanel : MonoBehaviour
    {
        private enum PanelAction { None, Equip, ToggleLock, Sell }

        private const float LabelColumn = 150f;
        private const float ValueColumn = 225f;

        private PlayerInventory playerInventory;
        private PlayerEquipment equipment;
        private PlayerWeaponTrading trading;
        private WeaponController weaponController;
        private bool open;
        private Vector2 scroll;
        private string selectedId;
        private string pendingSaleId; // weapon waiting for a confirmation click

        // Button clicks are queued and applied in Update, so the list never changes in the middle of drawing.
        private PanelAction queuedAction;
        private string queuedSelection;
        private GUIStyle label;
        private GUIStyle title;
        private GUIStyle itemButton;
        private GUIStyle button;

        private void Awake()
        {
            playerInventory = GetComponent<PlayerInventory>();
            equipment = GetComponent<PlayerEquipment>();
            trading = GetComponent<PlayerWeaponTrading>();
            weaponController = GetComponent<WeaponController>();
        }

        // In "virtual" units; OnGUI scales everything by UiTheme.ScaleFactor.
        private static Rect VirtualRect => new Rect(330f, 170f, 700f, Screen.height / UiTheme.ScaleFactor - 190f);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.iKey.wasPressedThisFrame)
            {
                open = !open;
                if (!open) pendingSaleId = null;
            }

            if (open && IsMouseOverPanel()) UiPointer.ReportOver();

            if (queuedSelection != null)
            {
                selectedId = queuedSelection;
                queuedSelection = null;
            }
            if (queuedAction != PanelAction.None) ExecuteQueuedAction();
        }

        private void ExecuteQueuedAction()
        {
            PanelAction action = queuedAction;
            queuedAction = PanelAction.None;

            WeaponInventory inventory = playerInventory.Inventory;
            WeaponInstance selected = selectedId != null ? inventory.Find(selectedId) : null;
            if (selected == null) return;

            switch (action)
            {
                case PanelAction.Equip:
                    if (equipment.TryEquip(selected.Id)) selectedId = null;
                    pendingSaleId = null;
                    break;

                case PanelAction.ToggleLock:
                    playerInventory.Locks.SetLocked(selected.Id, !playerInventory.Locks.IsLocked(selected.Id));
                    pendingSaleId = null;
                    break;

                case PanelAction.Sell:
                    if (trading.RequiresConfirmation(selected) && pendingSaleId != selected.Id)
                    {
                        pendingSaleId = selected.Id; // first click: ask for confirmation
                        break;
                    }

                    string soldName = DisplayName(playerInventory.Catalog, selected);
                    if (trading.TrySell(selected.Id, out double paid) == SellResult.Sold)
                    {
                        Debug.Log($"Sold {soldName} for {NumberFormatter.Format(paid)}");
                        selectedId = null;
                    }
                    pendingSaleId = null;
                    break;
            }
        }

        private void OnDisable()
        {
            open = false;
            pendingSaleId = null;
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
            if (pendingSaleId != null && pendingSaleId != selectedId) pendingSaleId = null; // selection changed

            GUILayout.BeginArea(rect, GUI.skin.box);
            GUILayout.Label($"Weapons  {inventory.Count} / {inventory.Capacity}", title);
            DrawEquippedLine(catalog);

            DrawList(inventory, catalog, rect.height * 0.34f);
            DrawComparison(inventory, catalog);

            DrawActions(inventory, catalog);

            GUILayout.FlexibleSpace();
            GUILayout.Label("Click a weapon to select it. Locked weapons [L] cannot be sold. Press I to close.", label);
            GUILayout.EndArea();

            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawActions(WeaponInventory inventory, WeaponCatalog catalog)
        {
            WeaponInstance selected = selectedId != null ? inventory.Find(selectedId) : null;
            bool hasSelected = selected != null;
            bool locked = hasSelected && playerInventory.Locks.IsLocked(selected.Id);
            bool confirming = hasSelected && pendingSaleId == selected.Id;
            double value = hasSelected ? trading.GetSellValue(selected) : 0d;

            GUILayout.Space(6f);
            string valueText = hasSelected ? NumberFormatter.Format(value) : "-";
            GUILayout.Label($"Sell value: {valueText}{(locked ? "   LOCKED" : "")}", label);

            GUILayout.BeginHorizontal();

            GUI.enabled = hasSelected;
            if (GUILayout.Button("Equip", button, GUILayout.Height(40f))) queuedAction = PanelAction.Equip;
            if (GUILayout.Button(locked ? "Unlock" : "Lock", button, GUILayout.Height(40f))) queuedAction = PanelAction.ToggleLock;

            GUI.enabled = hasSelected && !locked;
            Color previousBackground = GUI.backgroundColor;
            if (confirming) GUI.backgroundColor = UiTheme.Worse;
            if (GUILayout.Button(confirming ? "Confirm sale" : "Sell", button, GUILayout.Height(40f))) queuedAction = PanelAction.Sell;
            GUI.backgroundColor = previousBackground;
            GUI.enabled = true;

            GUILayout.EndHorizontal();

            // Always drawn (blank when not needed) so the layout does not change between draw passes.
            GUILayout.Label(confirming
                ? $"Press Confirm sale to sell for {NumberFormatter.Format(value)}. Selecting another weapon cancels."
                : " ", label);
        }

        private void DrawEquippedLine(WeaponCatalog catalog)
        {
            if (!equipment.HasWeapon)
            {
                GUILayout.Label("Equipped: nothing", label);
                return;
            }

            bool equippedLocked = playerInventory.Locks.IsLocked(equipment.Weapon.Id);
            Color previous = GUI.contentColor;
            GUILayout.BeginHorizontal();
            GUI.contentColor = RarityColor(catalog, equipment.Weapon.Rarity);
            GUILayout.Label($"Equipped: {(equippedLocked ? "[L] " : "")}{DisplayName(catalog, equipment.Weapon)}", label);
            GUI.contentColor = previous;
            if (GUILayout.Button(equippedLocked ? "Unlock" : "Lock", itemButton, GUILayout.Width(110f), GUILayout.Height(30f)))
                playerInventory.Locks.SetLocked(equipment.Weapon.Id, !equippedLocked);
            GUILayout.EndHorizontal();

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
                string marker = playerInventory.Locks.IsLocked(weapon.Id) ? "[L] " : "";
                if (GUILayout.Button(marker + DisplayName(catalog, weapon), itemButton)) queuedSelection = weapon.Id;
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
