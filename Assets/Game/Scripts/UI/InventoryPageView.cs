using System;
using System.Collections.Generic;
using InfinityForge.Inventory;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The Inventory &amp; Equipment page (UI Toolkit). Presentation only: it shows the player's weapons and
    /// forwards clicks to the existing rules (WeaponEquipper, WeaponSeller, ItemLocks, InventorySorter,
    /// SaleConfirmation). It shows BASE weapon stats; character training is shown separately and never
    /// changes a weapon. Layout is in InventoryPage.uxml; new sections (armor, accessories, secondary
    /// weapon, upgrades, salvaging, robot assignment) can be added to that layout later.
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    [RequireComponent(typeof(TooltipController))]
    public class InventoryPageView : MonoBehaviour
    {
        private struct StatRow
        {
            public VisualElement Root;
            public Label Equipped;
            public Label Selected;
            public Label Change;
        }

        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "inventory";

        private PageHost host;
        private TooltipController tooltips;

        // Gameplay (found when the page first opens)
        private PlayerInventory playerInventory;
        private PlayerEquipment equipment;
        private PlayerWeaponTrading trading;
        private WeaponController weaponController;

        // Page state (display only)
        private readonly SaleConfirmation confirmation = new SaleConfirmation();
        private string selectedId;
        private InventorySortKey sortKey = InventorySortKey.Recent;
        private bool sortDescending = true;
        private bool isOpen;
        private bool dirty;
        private bool bound;

        // Elements
        private Label capacityLabel, equippedName, equippedQuality, equippedInfo, equippedDps, equippedTraining;
        private Button equippedLockButton;
        private VisualElement sortBar;
        private ListView list;
        private VisualElement filterRow, searchHost, listEmpty;
        private Label filterSummary;
        private readonly List<WeaponInstance> shown = new List<WeaponInstance>();
        private readonly InventoryViewFilter filter = new InventoryViewFilter();
        private DropdownField rarityDropdown, typeDropdown, lockDropdown;
        private readonly List<Rarity> rarityChoices = new List<Rarity>();
        private readonly List<WeaponCategory> typeChoices = new List<WeaponCategory>();
        private Label detailsEmpty;
        private VisualElement details;
        // V4/V5 weapon artwork: cached thumbnails (rows, equipped card) + one rotatable large preview
        private VisualElement equippedThumb, detailPreview;
        private WeaponPreviewService previews;
        private string previewWeaponId;
        private float previewYaw = DefaultPreviewYaw;
        private bool previewDragging;
        private const float DefaultPreviewYaw = -28f;
        private Label detailName, detailSubtitle, qualityValue, sellValue, sellHint;
        private Label dpsBannerValue, dpsBannerSub, dpsBannerTraining;
        private VisualElement pageRoot;
        private const float NarrowWidth = 1000f;
        private StatBarView qualityBar;
        private StatRow damageRow, fireRateRow, dpsRow, effectiveRow, expectedRow, bulletSpeedRow, rangeRow;
        private ScrollView detailsScroll;
        private const float PreviewMinHeight = 110f, PreviewMaxHeight = 380f;
        private Button equipButton, lockButton, sellButton;
        private readonly Dictionary<InventorySortKey, Label> sortChips = new Dictionary<InventorySortKey, Label>();

        private readonly (InventorySortKey key, string label, string tip)[] SortOptions =
        {
            (InventorySortKey.Recent, "Newest", "Order weapons entered your inventory"),
            (InventorySortKey.Rarity, "Rarity", "Sort by rarity"),
            (InventorySortKey.ItemLevel, "Level", "Sort by item level"),
            (InventorySortKey.BaseDps, "DPS", "Sort by base DPS (damage x fire rate)"),
            (InventorySortKey.RollQuality, "Roll", "Sort by overall roll quality"),
            (InventorySortKey.SellValue, "Value", "Sort by sell value"),
        };

        private void Awake()
        {
            host = GetComponent<PageHost>();
            tooltips = GetComponent<TooltipController>();
        }

        private void OnEnable()
        {
            host.PageOpened += OnPageOpened;
            host.PageClosed += OnPageClosed;
        }

        private void OnDisable()
        {
            host.PageOpened -= OnPageOpened;
            host.PageClosed -= OnPageClosed;
            Unsubscribe();
        }

        private void OnPageOpened(PageDefinition page, VisualElement content)
        {
            if (page.id != pageId) return;
            if (!bound && !Bind(content)) return;

            confirmation.Reset();
            Subscribe();
            isOpen = true;
            dirty = true;
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != pageId) return;

            isOpen = false;
            confirmation.Reset(); // a pending sale never survives closing the page
            Unsubscribe();
        }

        private void Update()
        {
            if (isOpen && dirty)
            {
                dirty = false;
                Refresh();
            }
        }

        // ---------- Setup ----------

        private bool Bind(VisualElement root)
        {
            playerInventory = FindAnyObjectByType<PlayerInventory>();
            if (playerInventory == null)
            {
                Debug.LogWarning("InventoryPageView: no PlayerInventory found.", this);
                return false;
            }
            equipment = playerInventory.GetComponent<PlayerEquipment>();
            trading = playerInventory.GetComponent<PlayerWeaponTrading>();
            weaponController = playerInventory.GetComponent<WeaponController>();
            if (equipment == null || trading == null)
            {
                Debug.LogWarning("InventoryPageView: the Player needs Player Equipment and Player Weapon Trading.", this);
                return false;
            }

            capacityLabel = root.Q<Label>("capacity-label");
            equippedName = root.Q<Label>("equipped-name");
            equippedQuality = root.Q<Label>("equipped-quality");
            equippedInfo = root.Q<Label>("equipped-info");
            equippedDps = root.Q<Label>("equipped-dps");
            equippedTraining = root.Q<Label>("equipped-training");
            equippedLockButton = root.Q<Button>("equipped-lock-button");
            equippedThumb = root.Q("equipped-thumb");
            detailPreview = root.Q("detail-preview");
            if (detailPreview != null) SetupPreviewDrag();
            sortBar = root.Q("sort-bar");
            list = root.Q<ListView>("weapon-list");
            filterRow = root.Q("filter-row");
            searchHost = root.Q("search-host");
            listEmpty = root.Q("list-empty");
            filterSummary = root.Q<Label>("filter-summary");
            SetupList();
            detailsEmpty = root.Q<Label>("details-empty");
            details = root.Q("details");
            detailName = root.Q<Label>("detail-name");
            detailSubtitle = root.Q<Label>("detail-subtitle");
            qualityValue = root.Q<Label>("quality-value");
            qualityBar = new StatBarView(root.Q("quality-bar"));
            sellValue = root.Q<Label>("sell-value");
            sellHint = root.Q<Label>("sell-hint");
            dpsBannerValue = root.Q<Label>("dps-banner-value");
            dpsBannerSub = root.Q<Label>("dps-banner-sub");
            dpsBannerTraining = root.Q<Label>("dps-banner-training");
            pageRoot = root.Q("inventory-page");
            pageRoot.RegisterCallback<GeometryChangedEvent>(evt =>
                pageRoot.EnableInClassList("inventory-page--narrow", evt.newRect.width > 0f && evt.newRect.width < NarrowWidth));
            damageRow = FindRow(root, "row-damage");
            fireRateRow = FindRow(root, "row-fire-rate");
            dpsRow = FindRow(root, "row-dps");
            effectiveRow = FindRow(root, "row-effective-dps");
            expectedRow = FindRow(root, "row-expected-dps");
            detailsScroll = root.Q<ScrollView>("details-scroll");
            if (detailsScroll != null)
            {
                // the preview takes whatever height the rest of the panel leaves (between a minimum and a maximum); the scroll view is only a fallback
                detailsScroll.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => FitPreview());
                detailsScroll.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => FitPreview());
            }
            bulletSpeedRow = FindRow(root, "row-bullet-speed");
            rangeRow = FindRow(root, "row-range");
            equipButton = root.Q<Button>("equip-button");
            lockButton = root.Q<Button>("lock-button");
            sellButton = root.Q<Button>("sell-button");

            foreach (Button button in new[] { equippedLockButton, equipButton, lockButton, sellButton }) button.focusable = false;

            equippedLockButton.clicked += OnEquippedLockClicked;
            equipButton.clicked += OnEquipClicked;
            lockButton.clicked += OnLockClicked;
            sellButton.clicked += OnSellClicked;

            BuildSortChips();
            BuildFilters();
            RegisterStatTooltips(root);

            bound = true;
            return true;
        }

        private static StatRow FindRow(VisualElement root, string name)
        {
            VisualElement row = root.Q(name);
            List<Label> labels = row.Query<Label>().ToList(); // label, equipped, selected, change
            return new StatRow { Root = row, Equipped = labels[1], Selected = labels[2], Change = labels[3] };
        }

        private void BuildSortChips()
        {
            foreach (var option in SortOptions)
            {
                var chip = new Label(option.label) { focusable = false };
                chip.AddToClassList("chip");
                InventorySortKey key = option.key;
                chip.RegisterCallback<ClickEvent>(_ => OnSortChipClicked(key));
                string tip = option.tip + ". Click again to reverse the order.";
                tooltips.Register(chip, () => tip);
                sortBar.Add(chip);
                sortChips[option.key] = chip;
            }
        }

        private void RegisterStatTooltips(VisualElement root)
        {
            tooltips.Register(root.Q("quality-label"),
                () => "How good this weapon's rolls are within its rarity: the average of its damage and fire rate rolls.");
            tooltips.Register(root.Q("dps-banner"),
                () => dpsBannerSub.text + (string.IsNullOrEmpty(dpsBannerTraining.text) ? string.Empty : "\n" + dpsBannerTraining.text) +
                      "\nBase weapon stats. Your character training is applied on top and never changes the weapon.");
            tooltips.Register(effectiveRow.Root,
                () => "Effective DPS = base DPS with your character bonuses (attributes, talents, training) for this weapon's type, without critical hits.");
            tooltips.Register(expectedRow.Root,
                () => "Expected DPS = effective DPS averaged over many hits including your critical chance and critical damage.");
            tooltips.Register(dpsRow.Root,
                () => "Base DPS = damage x fire rate of the weapon itself. Your bonuses and critical hits are shown separately below it.");
        }

        private void Subscribe()
        {
            playerInventory.Inventory.Changed += MarkDirty;
            playerInventory.Locks.Changed += MarkDirty;
            equipment.Changed += MarkDirty;
        }

        private void Unsubscribe()
        {
            if (playerInventory == null) return;
            playerInventory.Inventory.Changed -= MarkDirty;
            playerInventory.Locks.Changed -= MarkDirty;
            if (equipment != null) equipment.Changed -= MarkDirty;
        }

        private void MarkDirty() => dirty = true;

        // ---------- Clicks (all gameplay goes through existing rules) ----------

        private WeaponInstance SelectedWeapon => selectedId != null ? playerInventory.Inventory.Find(selectedId) : null;

        private void Select(string weaponId)
        {
            if (selectedId != weaponId) confirmation.Reset(); // a pending sale belongs to one weapon
            selectedId = weaponId;
            dirty = true;
        }

        private void OnSortChipClicked(InventorySortKey key)
        {
            if (sortKey == key) sortDescending = !sortDescending;
            else
            {
                sortKey = key;
                sortDescending = true;
            }
            dirty = true;
        }

        private void OnEquipClicked()
        {
            WeaponInstance weapon = SelectedWeapon;
            if (weapon == null) return;

            string previouslyEquippedId = equipment.HasWeapon ? equipment.Weapon.Id : null;
            if (equipment.TryEquip(weapon.Id))
            {
                UiOverlay.Notify("equip", "Weapon equipped", FullName(weapon), NotificationKind.Good, NotificationPriority.Normal, "weapon");
                // The old weapon goes back into the list: select it, so the comparison carries on instead of vanishing.
                selectedId = previouslyEquippedId != null && playerInventory.Inventory.Find(previouslyEquippedId) != null
                    ? previouslyEquippedId
                    : null;
            }
            confirmation.Reset();
            dirty = true;
        }

        private void OnLockClicked()
        {
            WeaponInstance weapon = SelectedWeapon;
            if (weapon == null) return;

            playerInventory.Locks.SetLocked(weapon.Id, !playerInventory.Locks.IsLocked(weapon.Id));
            confirmation.Reset();
            dirty = true;
        }

        private void OnEquippedLockClicked()
        {
            if (!equipment.HasWeapon) return;

            playerInventory.Locks.SetLocked(equipment.Weapon.Id, !playerInventory.Locks.IsLocked(equipment.Weapon.Id));
            dirty = true;
        }

        private void OnSellClicked()
        {
            WeaponInstance weapon = SelectedWeapon;
            if (weapon == null) return;

            if (confirmation.Press(weapon.Id, trading.RequiresConfirmation(weapon)))
            {
                string soldName = FullName(weapon);
                string neighbourId = NeighbourOf(weapon.Id);
                if (trading.TrySell(weapon.Id, out double paid) == SellResult.Sold)
                {
                    Debug.Log($"Sold {soldName} for {UiFormat.Number(paid)}");
                    UiOverlay.Notify("sold", "Weapon sold", null, NotificationKind.Money, NotificationPriority.Normal, "coin", paid,
                        (count, total) => $"+{UiFormat.Number(total)} money" + (count > 1 ? $" ({count} sales)" : $" for {soldName}"));
                    selectedId = neighbourId; // keep working down the list instead of losing the selection
                }
            }
            dirty = true;
        }

        /// <summary>The weapon next to this one in the CURRENT sort order (the next, else the previous), or null.</summary>
        private string NeighbourOf(string weaponId)
        {
            int index = shown.FindIndex(w => w.Id == weaponId);
            if (index < 0) return null;
            if (index + 1 < shown.Count) return shown[index + 1].Id;
            return index > 0 ? shown[index - 1].Id : null;
        }

        // ---------- Drawing ----------

        private void Refresh()
        {
            WeaponInventory inventory = playerInventory.Inventory;

            if (selectedId != null && inventory.Find(selectedId) == null) selectedId = null;
            if (confirmation.PendingId != null && confirmation.PendingId != selectedId) confirmation.Reset();

            capacityLabel.text = $"{inventory.Count} / {inventory.Capacity} items";
            RefreshEquipped();
            RefreshSortChips();
            RefreshList(inventory);
            RefreshDetails();
        }

        private void RefreshEquipped()
        {
            if (!equipment.HasWeapon)
            {
                equippedName.text = "Nothing equipped";
                equippedName.style.color = StyleKeyword.Null;
                equippedInfo.text = "-";
                equippedQuality.text = "-";
                equippedDps.text = "-";
                equippedTraining.text = "-";
                equippedLockButton.SetEnabled(false);
                SetThumb(equippedThumb, null);
                return;
            }

            WeaponInstance weapon = equipment.Weapon;
            SetThumb(equippedThumb, weapon);
            bool locked = playerInventory.Locks.IsLocked(weapon.Id);

            equippedName.text = $"{RarityName(weapon.Rarity)} {DefinitionName(weapon)}{(locked ? "  (locked)" : "")}";
            equippedName.style.color = RarityColor(weapon.Rarity);
            equippedInfo.text = weapon.ItemLevel.ToString();
            equippedQuality.text = UiFormat.Percent(WeaponRollQuality.Overall(weapon));
            equippedDps.text = UiFormat.Number(equipment.BaseStats.Dps);
            equippedTraining.text = weaponController != null && weaponController.HasEquippedWeapon
                ? UiFormat.Number(weaponController.EffectiveStats.Dps)
                : "-";

            equippedLockButton.text = locked ? "Unlock" : "Lock";
            equippedLockButton.SetEnabled(true);
        }

        private void RefreshSortChips()
        {
            foreach (var option in SortOptions)
            {
                Label chip = sortChips[option.key];
                bool active = option.key == sortKey;
                chip.EnableInClassList("chip--active", active);
                chip.text = active ? option.label + (sortDescending ? " v" : " ^") : option.label;
            }
        }

        // ---- the virtualized list: only the rows on screen exist, so full inventories stay cheap ----

        private sealed class InvRow : VisualElement
        {
            public string WeaponId;
            public readonly Label Name = new Label { pickingMode = PickingMode.Ignore };
            public readonly Label Sub = new Label { pickingMode = PickingMode.Ignore };
            public readonly Label Quality = new Label { pickingMode = PickingMode.Ignore };
            public readonly VisualElement Thumb = new VisualElement { pickingMode = PickingMode.Ignore };
            public readonly UiIcon LockIcon = UiIcons.Create("lock", 16f, new Color(0.66f, 0.71f, 0.79f), new Color(0.957f, 0.773f, 0.259f));

            public InvRow()
            {
                focusable = false;
                AddToClassList("weapon-row");
                AddToClassList("weapon-row--lv");
                Thumb.AddToClassList("weapon-thumb");
                Add(Thumb);
                var info = new VisualElement { pickingMode = PickingMode.Ignore };
                info.AddToClassList("weapon-row__info");
                Name.AddToClassList("weapon-row__name");
                Sub.AddToClassList("weapon-row__subtitle");
                info.Add(Name);
                info.Add(Sub);
                var side = new VisualElement { pickingMode = PickingMode.Ignore };
                side.AddToClassList("weapon-row__side");
                LockIcon.style.display = DisplayStyle.None;
                Quality.AddToClassList("weapon-row__quality");
                side.Add(LockIcon);
                side.Add(Quality);
                Add(info);
                Add(side);
            }
        }

        private void SetupList()
        {
            list.itemsSource = shown;
            list.selectionType = SelectionType.None;
            list.makeItem = () =>
            {
                var row = new InvRow();
                row.RegisterCallback<ClickEvent>(_ => { if (row.WeaponId != null) Select(row.WeaponId); });
                tooltips.Register(row, () => row.WeaponId != null ? RowTooltip(playerInventory.Inventory.Find(row.WeaponId)) : null);
                return row;
            };
            list.bindItem = (element, index) =>
            {
                var row = (InvRow)element;
                if (index < 0 || index >= shown.Count) { row.WeaponId = null; return; }

                WeaponInstance weapon = shown[index];
                Color color = RarityColor(weapon.Rarity);
                row.WeaponId = weapon.Id;
                row.Name.text = DefinitionName(weapon);
                row.Name.style.color = color;
                row.Sub.text = $"{RarityName(weapon.Rarity)} \u00B7 Level {weapon.ItemLevel}";
                row.Quality.text = UiFormat.Percent(WeaponRollQuality.Overall(weapon));
                SetThumb(row.Thumb, weapon);
                row.LockIcon.style.display = playerInventory.Locks.IsLocked(weapon.Id) ? DisplayStyle.Flex : DisplayStyle.None;
                row.style.borderLeftColor = color;
                row.EnableInClassList("weapon-row--selected", weapon.Id == selectedId);
            };
        }

        private void BuildFilters()
        {
            VisualElement searchField = UiKit.MakeSearchField("Search by name or rarity", text => { filter.Search = text; dirty = true; }, out _);
            searchHost.Add(searchField);

            var rarityNames = new List<string> { "All rarities" };
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity))) { rarityChoices.Add(rarity); rarityNames.Add(RarityName(rarity)); }
            rarityDropdown = new DropdownField(rarityNames, 0);
            rarityDropdown.RegisterValueChangedCallback(_ => { filter.RarityFilter = rarityDropdown.index == 0 ? (Rarity?)null : rarityChoices[rarityDropdown.index - 1]; dirty = true; });

            var typeNames = new List<string> { "All types" };
            WeaponCatalog catalog = playerInventory.Catalog;
            if (catalog != null)
                foreach (WeaponDefinition definition in catalog.definitions)
                    if (definition != null && !typeChoices.Contains(definition.category)) { typeChoices.Add(definition.category); typeNames.Add(definition.category.ToString()); }
            typeDropdown = new DropdownField(typeNames, 0);
            typeDropdown.RegisterValueChangedCallback(_ => { filter.CategoryFilter = typeDropdown.index == 0 ? (WeaponCategory?)null : typeChoices[typeDropdown.index - 1]; dirty = true; });

            lockDropdown = new DropdownField(new List<string> { "Locked + unlocked", "Locked only", "Unlocked only" }, 0);
            lockDropdown.RegisterValueChangedCallback(_ => { filter.Lock = (LockFilter)lockDropdown.index; dirty = true; });

            filterRow.Add(rarityDropdown);
            filterRow.Add(typeDropdown);
            filterRow.Add(lockDropdown);
            UiKit.Tip(rarityDropdown, () => "Show only one rarity");
            UiKit.Tip(typeDropdown, () => "Show only one weapon type");
            UiKit.Tip(lockDropdown, () => "Show only locked or only unlocked weapons");
        }

        private void ClearFilters()
        {
            filter.Clear();
            rarityDropdown.index = 0;
            typeDropdown.index = 0;
            lockDropdown.index = 0;
            TextField box = searchHost.Q<TextField>();
            if (box != null) box.SetValueWithoutNotify(string.Empty);
            dirty = true;
        }

        private void RefreshList(WeaponInventory inventory)
        {
            // Sort, then filter (display only). The list is a ListView, so scroll position survives refreshes and only visible rows are built.
            List<WeaponInstance> sorted = InventorySorter.Sort(inventory.Items, sortKey, sortDescending, trading.GetSellValue);
            shown.Clear();
            WeaponCatalog catalog = playerInventory.Catalog;
            foreach (WeaponInstance weapon in sorted)
            {
                WeaponCategory category = default;
                if (catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition)) category = definition.category;
                if (filter.Matches(FullName(weapon), weapon.Rarity, category, playerInventory.Locks.IsLocked(weapon.Id))) shown.Add(weapon);
            }
            list.RefreshItems();

            bool noItems = inventory.Count == 0;
            bool noMatches = !noItems && shown.Count == 0;
            filterSummary.text = filter.IsActive ? $"Showing {shown.Count} of {inventory.Count}" : " ";

            listEmpty.Clear();
            if (noItems)
                listEmpty.Add(UiKit.MakeEmptyState("inventory", "No weapons yet", "Defeat enemies and walk over their loot to collect weapons."));
            else if (noMatches)
            {
                VisualElement empty = UiKit.MakeEmptyState("search", "No weapons match", "Try different search words or clear the filters.");
                empty.Add(UiKit.MakeButton("Clear filters", ClearFilters));
                listEmpty.Add(empty);
            }
            listEmpty.style.display = noItems || noMatches ? DisplayStyle.Flex : DisplayStyle.None;
            list.style.display = noItems || noMatches ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void RefreshDetails()
        {
            WeaponInstance weapon = SelectedWeapon;
            bool has = weapon != null;
            details.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            detailsEmpty.style.display = has ? DisplayStyle.None : DisplayStyle.Flex;
            if (!has) return;

            bool locked = playerInventory.Locks.IsLocked(weapon.Id);
            WeaponStats selected = StatsOf(weapon);
            bool hasEquipped = equipment.HasWeapon;
            WeaponStats equipped = hasEquipped ? equipment.BaseStats : default;

            detailName.text = $"{RarityName(weapon.Rarity)} {DefinitionName(weapon)}";
            detailName.style.color = RarityColor(weapon.Rarity);
            if (previewWeaponId != weapon.Id) { previewWeaponId = weapon.Id; previewYaw = DefaultPreviewYaw; }
            RenderDetailPreview(weapon);
            detailSubtitle.text = $"Item level {weapon.ItemLevel} \u00B7 {(locked ? "Locked" : "Unlocked")}";

            double quality = WeaponRollQuality.Overall(weapon);
            qualityValue.text = UiFormat.Percent(quality);
            qualityBar.Set((float)quality, string.Empty);

            SetRow(damageRow, hasEquipped, equipped.Damage, selected.Damage, "");
            SetRow(fireRateRow, hasEquipped, equipped.ShotsPerSecond, selected.ShotsPerSecond, "/s");
            SetRow(dpsRow, hasEquipped, equipped.Dps, selected.Dps, "");
            SetRow(bulletSpeedRow, hasEquipped, equipped.BulletSpeed, selected.BulletSpeed, "");
            SetRow(rangeRow, hasEquipped, equipped.Range, selected.Range, "");

            RefreshDpsBanner(weapon, selected, hasEquipped, equipped);

            double value = trading.GetSellValue(weapon);
            sellValue.text = UiFormat.Number(value);

            bool confirming = confirmation.IsPending(weapon.Id);
            bool needsConfirmation = trading.RequiresConfirmation(weapon);

            equipButton.SetEnabled(true);
            lockButton.text = locked ? "Unlock" : "Lock";
            lockButton.SetEnabled(true);

            sellButton.EnableInClassList("button--danger", confirming);
            sellButton.SetEnabled(!locked);
            sellButton.text = locked ? "Sell (Locked)" : confirming ? $"Confirm sale ({UiFormat.Number(value)})" : "Sell";

            detailsScroll?.schedule.Execute(FitPreview).ExecuteLater(0);

            sellHint.text = locked ? "Unlock this weapon to sell it."
                : confirming ? "Click again to confirm. Selecting another weapon cancels."
                : needsConfirmation ? "This rarity needs a confirmation click to sell." : " ";
        }

        /// <summary>
        /// The prominent BASE DPS comparison. Base stats are the weapon's own; the line under it shows what your
        /// character training makes of each (effective), so the two are never mixed up.
        /// </summary>
        private void RefreshDpsBanner(WeaponInstance weapon, WeaponStats selected, bool hasEquipped, WeaponStats equipped)
        {
            // The banner is one slim line (title + the base DPS difference). The longer explanation is a tooltip, and effective / expected DPS are
            // real rows of the comparison table below, so nothing is shown twice.
            int selectedCategory = TryDefinition(weapon, out WeaponDefinition selectedDefinition) ? (int)selectedDefinition.category : -1;
            bool haveController = weaponController != null;
            WeaponStats selectedEffective = haveController ? WeaponController.EffectiveFor(selected, selectedCategory) : default;
            var engine = InfinityForge.Progression.ProgressionRuntime.Stats;
            double selectedExpected = haveController
                ? selectedEffective.Dps * InfinityForge.Progression.StatMath.ExpectedCritFactor(engine.Get(InfinityForge.Progression.StatId.CritChance, selectedCategory), engine.Get(InfinityForge.Progression.StatId.CritDamage, selectedCategory))
                : 0d;

            bool equippedEffectiveKnown = haveController && hasEquipped && weaponController.HasEquippedWeapon;
            WeaponStats equippedEffective = default; double equippedExpected = 0d;
            if (equippedEffectiveKnown)
            {
                int equippedCategory = weaponController.EquippedCategory;
                equippedEffective = WeaponController.EffectiveFor(equipped, equippedCategory);
                equippedExpected = equippedEffective.Dps * InfinityForge.Progression.StatMath.ExpectedCritFactor(engine.Get(InfinityForge.Progression.StatId.CritChance, equippedCategory), engine.Get(InfinityForge.Progression.StatId.CritDamage, equippedCategory));
            }

            if (haveController)
            {
                SetRow(effectiveRow, equippedEffectiveKnown, equippedEffective.Dps, selectedEffective.Dps, "");
                SetRow(expectedRow, equippedEffectiveKnown, equippedExpected, selectedExpected, "");
            }
            else
            {
                effectiveRow.Equipped.text = "-"; effectiveRow.Selected.text = "-"; effectiveRow.Change.text = string.Empty;
                expectedRow.Equipped.text = "-"; expectedRow.Selected.text = "-"; expectedRow.Change.text = string.Empty;
            }

            dpsBannerSub.style.display = DisplayStyle.None;
            dpsBannerTraining.style.display = DisplayStyle.None;

            if (!hasEquipped)
            {
                dpsBannerValue.text = $"{UiFormat.Number(selected.Dps)} DPS";
                StatComparison.SetKind(dpsBannerValue, DeltaKind.Same);
                dpsBannerSub.text = "Nothing is equipped, so there is nothing to compare with.";
                dpsBannerTraining.text = string.Empty;
                return;
            }

            StatDelta delta = StatComparison.Compare(equipped.Dps, selected.Dps);
            StatComparison.Apply(dpsBannerValue, delta, " DPS");
            dpsBannerSub.text = $"Equipped {UiFormat.Number(equipped.Dps)}  ->  selected {UiFormat.Number(selected.Dps)}  (base DPS, before training)";
            dpsBannerTraining.text = equippedEffectiveKnown
                ? $"With your bonuses (no crits): equipped {UiFormat.Number(equippedEffective.Dps)}  ->  selected {UiFormat.Number(selectedEffective.Dps)} DPS\n" +
                  $"Expected with crits: equipped {UiFormat.Number(equippedExpected)}  ->  selected {UiFormat.Number(selectedExpected)} DPS"
                : string.Empty;
        }

        private static void SetRow(StatRow row, bool hasEquipped, double equippedValue, double selectedValue, string suffix)
        {
            row.Equipped.text = hasEquipped ? UiFormat.Number(equippedValue) + suffix : "-";
            row.Selected.text = UiFormat.Number(selectedValue) + suffix;

            if (!hasEquipped)
            {
                row.Change.text = string.Empty;
                StatComparison.SetKind(row.Change, DeltaKind.Same);
                return;
            }

            // Sign, number and percentage; green = better, red = worse, grey = same. Zero is handled without dividing.
            StatComparison.Apply(row.Change, StatComparison.Compare(equippedValue, selectedValue), suffix);
        }

        // ---------- Helpers ----------

        private WeaponStats StatsOf(WeaponInstance weapon)
        {
            WeaponCatalog catalog = playerInventory.Catalog;
            return catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition)
                ? WeaponStats.FromInstance(weapon, definition)
                : new WeaponStats(weapon.Damage, weapon.ShotsPerSecond, 0f, 0f);
        }

        private string RowTooltip(WeaponInstance weapon)
        {
            if (weapon == null) return null;
            WeaponStats stats = StatsOf(weapon);
            return $"{FullName(weapon)}  (Level {weapon.ItemLevel})\n" +
                   $"Damage {UiFormat.Number(stats.Damage)}   Fire rate {UiFormat.Number(stats.ShotsPerSecond)}/s   DPS {UiFormat.Number(stats.Dps)}\n" +
                   $"Roll quality {UiFormat.Percent(WeaponRollQuality.Overall(weapon))} " +
                   $"(damage {UiFormat.Percent(weapon.DamageRollQuality)}, fire rate {UiFormat.Percent(weapon.FireRateRollQuality)})\n" +
                   $"Sell value {UiFormat.Number(trading.GetSellValue(weapon))}";
        }

        // ---- V4/V5 weapon artwork ----

        private WeaponPreviewService Previews()
        {
            PlayerWeaponVisuals visuals = FindAnyObjectByType<PlayerWeaponVisuals>();
            return WeaponPreviewService.Get(visuals != null ? visuals.Catalog : null, playerInventory.Catalog);
        }

        private bool TryDefinition(WeaponInstance weapon, out WeaponDefinition definition)
        {
            definition = null;
            return weapon != null && playerInventory.Catalog != null && playerInventory.Catalog.TryGetDefinition(weapon.DefinitionId, out definition);
        }

        private void SetThumb(VisualElement target, WeaponInstance weapon)
        {
            if (target == null) return;
            Texture2D tex = null;
            if (TryDefinition(weapon, out WeaponDefinition definition)) tex = Previews().GetThumbnail(definition, weapon.Rarity);
            if (tex != null) target.style.backgroundImage = new StyleBackground(tex);
            else target.style.backgroundImage = StyleKeyword.Null;
        }

        /// <summary>Sizes the 3D preview so the details panel needs no scrolling: viewport height minus everything else, clamped to a sensible range.</summary>
        private void FitPreview()
        {
            if (detailsScroll == null || detailPreview == null || details == null || details.resolvedStyle.display == DisplayStyle.None) return;
            float viewportH = detailsScroll.contentViewport.layout.height;
            float contentH = detailsScroll.contentContainer.layout.height;
            float previewH = detailPreview.resolvedStyle.display == DisplayStyle.None ? 0f : detailPreview.layout.height;
            if (float.IsNaN(viewportH) || float.IsNaN(contentH) || viewportH < 1f || contentH < 1f || detailPreview.resolvedStyle.display == DisplayStyle.None) return;
            float fixedH = contentH - previewH;
            float target = Mathf.Clamp(viewportH - fixedH - 2f, PreviewMinHeight, PreviewMaxHeight);
            if (Mathf.Abs(target - previewH) > 1.5f) detailPreview.style.height = target;
        }

        private void RenderDetailPreview(WeaponInstance weapon)
        {
            if (detailPreview == null) return;
            RenderTexture rt = null;
            if (TryDefinition(weapon, out WeaponDefinition definition)) rt = Previews().RenderLarge(definition, weapon.Rarity, previewYaw, 8f);
            detailPreview.style.display = rt != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (rt != null) detailPreview.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
        }

        private void SetupPreviewDrag()
        {
            detailPreview.RegisterCallback<PointerDownEvent>(e => { previewDragging = true; detailPreview.CapturePointer(e.pointerId); e.StopPropagation(); });
            detailPreview.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!previewDragging) return;
                previewYaw += e.deltaPosition.x * 0.8f;
                RenderDetailPreview(SelectedWeapon);
            });
            detailPreview.RegisterCallback<PointerUpEvent>(e => { previewDragging = false; if (detailPreview.HasPointerCapture(e.pointerId)) detailPreview.ReleasePointer(e.pointerId); });
            detailPreview.RegisterCallback<PointerCaptureOutEvent>(_ => previewDragging = false);
        }

        private string FullName(WeaponInstance weapon) => $"{RarityName(weapon.Rarity)} {DefinitionName(weapon)}";

        private string DefinitionName(WeaponInstance weapon)
        {
            WeaponCatalog catalog = playerInventory.Catalog;
            return catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition)
                ? definition.displayName
                : weapon.DefinitionId;
        }

        private string RarityName(Rarity rarity)
        {
            RarityTier tier = playerInventory.Catalog != null ? playerInventory.Catalog.FindTier(rarity) : null;
            return tier != null ? tier.displayName : rarity.ToString();
        }

        private Color RarityColor(Rarity rarity)
        {
            RarityTier tier = playerInventory.Catalog != null ? playerInventory.Catalog.FindTier(rarity) : null;
            return tier != null ? UiColors.Readable(tier.color) : Color.white;
        }
    }
}
