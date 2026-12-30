using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.RangeView;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The Shooting Range management page (UI Toolkit). Presentation only: every purchase and change goes through
    /// PlayerShootingRange (the facility rules) and every projected income comes from RangeProjection.
    ///
    /// Layout (Task 6.7A): a pinned overview on top, tabs (Robots / Upgrades / Expansion), and on the Robots tab a
    /// split panel: the robot list on the left, and on the right the selected robot with its weapon picker, target
    /// selector or details. Both panels scroll on their own. On narrow windows the right panel becomes a drawer
    /// over the list. Escape closes an open picker first, then the drawer, then the page.
    ///
    /// Performance: the overview and the purchase buttons are updated in place 4 times a second; the lists are
    /// rebuilt only when the facility, inventory, locks or equipment really change, so passive income ticking up
    /// never rebuilds anything. Selected robot, open picker, sort choice and scroll positions are kept.
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    [RequireComponent(typeof(TooltipController))]
    public class ShootingRangePageView : MonoBehaviour
    {
        private enum Mode { None, Weapon, Target }
        private enum Tab { Robots, Upgrades, Expansion, RangeView }

        private sealed class Tile
        {
            public Label Value;
            public Label Sub;
        }

        private struct SortChoice
        {
            public string Label;
            public InventorySortKey? Key; // null = projected income
        }

        private const float NarrowWidth = 1000f;

        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "shooting_range";

        [Tooltip("Settings of the cosmetic Range View tab (lanes per group, effect limits, camera). Purely visual.")]
        [SerializeField] private RangeViewSettings rangeViewSettings = new RangeViewSettings();

        /// <summary>The Range View settings (read by the benchmark tools to build a full-size test facility with the same facility kit).</summary>
        public RangeViewSettings RangeViewSettingsInUse { get { return rangeViewSettings; } }

        private PageHost host;
        private NavigationController navigation;
        private TooltipController tooltips;

        private PlayerShootingRange range;
        private PlayerInventory playerInventory;
        private PlayerEquipment playerEquipment;
        private PlayerWallet playerWallet;
        private PlayerWeaponTrading trading;
        private WeaponInventory subscribedInventory;
        private Func<bool> escapeHandler;

        private bool isOpen;
        private bool bound;
        private bool dirty;
        private bool narrow;
        private bool resetRightScroll;
        private float nextLive;

        private Tab tab = Tab.Robots;
        private string selectedRobotId;
        private Mode mode;
        private int sortIndex; // 0 = projected income
        private string message;
        private bool messageIsError;

        private Label statusLabel, lockedText, laneInfo, laneNote, robotInfo, robotNote, rightTitle;
        private VisualElement root, lockedCard, facilityRoot, overviewRow, tabBar, tabRobots, rangeLeft, rangeRight;
        private VisualElement rightSummary, rightActions, rightControls;
        private ScrollView leftScroll, rightScroll, tabUpgrades, tabExpansion;
        private Button unlockButton, buyLaneButton, buyRobotButton, rightClose;
        private readonly Dictionary<Tab, Button> tabChips = new Dictionary<Tab, Button>();
        private Tile moneyTile, incomeTile, lifetimeTile, lanesTile, robotsTile, producingTile;
        private VisualElement upgradesList, tabView;
        private RangeViewTab viewTab;
        private readonly List<UpgradeCardUi> upgradeCards = new List<UpgradeCardUi>();

        private sealed class UpgradeCardUi
        {
            public UpgradeDefinition Definition;
            public Label Level, Current, Next, Income, Cost, Reason;
            public Button Buy;
            public UpgradeIncomePreview Preview;
        }

        private readonly List<KeyValuePair<Button, double>> liveUnlockButtons = new List<KeyValuePair<Button, double>>();
        private readonly SortChoice[] sortChoices =
        {
            new SortChoice { Label = "Projected income", Key = null },
            new SortChoice { Label = "Rarity", Key = InventorySortKey.Rarity },
            new SortChoice { Label = "Item level", Key = InventorySortKey.ItemLevel },
            new SortChoice { Label = "Roll quality", Key = InventorySortKey.RollQuality },
            new SortChoice { Label = "Base DPS", Key = InventorySortKey.BaseDps },
            new SortChoice { Label = "Inventory order", Key = InventorySortKey.Recent },
        };

        private void Awake()
        {
            host = GetComponent<PageHost>();
            escapeHandler = OnEscape;
            navigation = GetComponent<NavigationController>();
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
            if (viewTab != null) viewTab.SetShown(false); // stop drawing the cosmetic range
        }

        private void OnDestroy()
        {
            if (viewTab != null) viewTab.Dispose();
            viewTab = null;
        }

        private void OnPageOpened(PageDefinition page, VisualElement content)
        {
            if (page.id != pageId) return;
            if (!bound && !Bind(content)) return;

            message = null;
            Subscribe();
            isOpen = true;
            dirty = true;
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != pageId) return;
            isOpen = false;
            Unsubscribe();
            if (viewTab != null) viewTab.SetShown(false);
        }

        private void Subscribe()
        {
            Unsubscribe();
            range.Changed += MarkDirty;
            if (playerInventory != null)
            {
                subscribedInventory = playerInventory.Inventory;
                subscribedInventory.Changed += MarkDirty;
                playerInventory.Locks.Changed += MarkDirty;
            }
            if (playerEquipment != null) playerEquipment.Changed += MarkDirty;
            if (navigation != null) navigation.RegisterEscapeHandler(escapeHandler);
        }

        private void Unsubscribe()
        {
            if (range != null) range.Changed -= MarkDirty;
            if (subscribedInventory != null) subscribedInventory.Changed -= MarkDirty;
            subscribedInventory = null;
            if (playerInventory != null) playerInventory.Locks.Changed -= MarkDirty;
            if (playerEquipment != null) playerEquipment.Changed -= MarkDirty;
            if (navigation != null) navigation.UnregisterEscapeHandler(escapeHandler);
        }

        private void MarkDirty() => dirty = true;

        /// <summary>Escape: close an open picker first, then the drawer (narrow windows). Otherwise the page closes.</summary>
        private bool OnEscape()
        {
            if (!isOpen) return false;

            if (tab == Tab.Robots && mode != Mode.None)
            {
                mode = Mode.None;
                resetRightScroll = true;
                dirty = true;
                return true;
            }

            if (tab == Tab.Robots && narrow && selectedRobotId != null)
            {
                selectedRobotId = null;
                dirty = true;
                return true;
            }

            return false;
        }

        private void Update()
        {
            if (!isOpen) return;

            if (dirty)
            {
                dirty = false;
                nextLive = Time.unscaledTime + 0.25f;
                RebuildAll();
            }
            else if (Time.unscaledTime >= nextLive)
            {
                nextLive = Time.unscaledTime + 0.25f;
                UpdateLive();
            }

            if (viewTab != null) viewTab.Tick(Time.unscaledDeltaTime); // cosmetic only; does nothing unless the tab is shown
        }

        // ---------- Binding ----------

        private bool Bind(VisualElement content)
        {
            range = FindAnyObjectByType<PlayerShootingRange>();
            if (range == null)
            {
                Debug.LogWarning("ShootingRangePageView: no PlayerShootingRange found in the scene.", this);
                return false;
            }

            playerInventory = range.GetComponent<PlayerInventory>();
            playerEquipment = range.GetComponent<PlayerEquipment>();
            playerWallet = range.GetComponent<PlayerWallet>();
            trading = range.GetComponent<PlayerWeaponTrading>();
            if (playerWallet == null)
            {
                Debug.LogWarning("ShootingRangePageView: the Player needs a PlayerWallet.", this);
                return false;
            }

            root = content.Q("range-root");
            statusLabel = content.Q<Label>("range-status");
            lockedCard = content.Q("locked-card");
            lockedText = content.Q<Label>("locked-text");
            unlockButton = content.Q<Button>("unlock-button");
            facilityRoot = content.Q("facility-root");
            overviewRow = content.Q("overview-row");
            tabBar = content.Q("tab-bar");
            tabRobots = content.Q("tab-robots");
            rangeLeft = content.Q("range-left");
            rangeRight = content.Q("range-right");
            leftScroll = content.Q<ScrollView>("robots-scroll");
            rightTitle = content.Q<Label>("right-title");
            rightClose = content.Q<Button>("right-close");
            rightSummary = content.Q("right-summary");
            rightActions = content.Q("right-actions");
            rightControls = content.Q("right-controls");
            rightScroll = content.Q<ScrollView>("right-scroll");
            tabUpgrades = content.Q<ScrollView>("tab-upgrades");
            tabExpansion = content.Q<ScrollView>("tab-expansion");
            upgradesList = content.Q("upgrades-list");
            tabView = content.Q("tab-view");
            buyLaneButton = content.Q<Button>("buy-lane-button");
            buyRobotButton = content.Q<Button>("buy-robot-button");
            laneInfo = content.Q<Label>("lane-info");
            laneNote = content.Q<Label>("lane-note");
            robotInfo = content.Q<Label>("robot-info");
            robotNote = content.Q<Label>("robot-note");

            moneyTile = MakeTile("Money");
            moneyTile.Value.AddToClassList("range-tile__value--money"); // money is always gold
            incomeTile = MakeTile("Passive income");
            lifetimeTile = MakeTile("Lifetime earnings");
            lanesTile = MakeTile("Lanes");
            robotsTile = MakeTile("Robots");
            producingTile = MakeTile("Producing");

            foreach (Tab t in new[] { Tab.Robots, Tab.Upgrades, Tab.Expansion, Tab.RangeView })
            {
                Tab captured = t;
                Button chip = MakeButton(t == Tab.RangeView ? "Range View" : t.ToString(), () => { tab = captured; dirty = true; });
                chip.RemoveFromClassList("button");
                chip.AddToClassList("tab");
                tabChips[t] = chip;
                tabBar.Add(chip);
            }

            foreach (Button button in new[] { unlockButton, buyLaneButton, buyRobotButton, rightClose }) button.focusable = false;

            unlockButton.clicked += () => Report(range.TryUnlockFacility(), "Shooting range bought.");
            buyLaneButton.clicked += () => Report(range.TryBuyLane(), "Lane bought.");
            buyRobotButton.clicked += () => Report(range.TryBuyRobot(), "Robot bought.");
            rightClose.clicked += CloseRight;

            // Disabled purchase buttons say why (the same reason shown under them).
            tooltips.Register(buyLaneButton, () => laneNote.text);
            tooltips.Register(buyRobotButton, () => robotNote.text);
            tooltips.Register(unlockButton, () => lockedText.text);

            root.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                bool nowNarrow = evt.newRect.width > 0f && evt.newRect.width < NarrowWidth;
                if (nowNarrow == narrow) return;
                narrow = nowNarrow;
                if (narrow)
                {
                    selectedRobotId = null; // the drawer only opens when the player picks a robot
                    mode = Mode.None;
                }
                dirty = true;
            });

            BuildUpgradeCards();
            viewTab = new RangeViewTab(tabView, rangeViewSettings, range, weapon => RarityColor(weapon.Rarity), FullName);
            PlayerWeaponVisuals weaponVisuals = FindAnyObjectByType<PlayerWeaponVisuals>();      // V4/V5: robots show their assigned weapon model
            viewTab.SetWeaponVisuals(weaponVisuals != null ? weaponVisuals.Catalog : null, playerInventory != null ? playerInventory.Catalog : null);
            viewTab.SetUnassignedProvider(() =>      // V6-V8: the weapon rack shows what the player owns but has not put on a robot
            {
                string equipped = playerEquipment != null && playerEquipment.Slots != null && playerEquipment.Slots.PrimaryWeapon != null ? playerEquipment.Slots.PrimaryWeapon.Id : null;
                ShootingRangeFacility f = range != null ? range.Facility : null;
                return RangeProjection.AssignableWeapons(playerInventory != null ? playerInventory.Inventory.Items : null, equipped,
                    id => f != null && f.FindRobotWithWeapon(id) != null);
            });

            bound = true;
            return true;
        }

        private Tile MakeTile(string caption)
        {
            var element = new VisualElement();
            element.AddToClassList("range-tile");
            var captionLabel = new Label(caption);
            captionLabel.AddToClassList("range-tile__caption");
            var value = new Label(" ");
            value.AddToClassList("range-tile__value");
            var sub = new Label(" ");
            sub.AddToClassList("range-tile__sub");
            element.Add(captionLabel);
            element.Add(value);
            element.Add(sub);
            overviewRow.Add(element);
            return new Tile { Value = value, Sub = sub };
        }

        // ---------- Actions (all rules live in PlayerShootingRange / the facility) ----------

        private void Report(RangeResult result, string success)
        {
            message = result == RangeResult.Success ? success : result.Describe();
            messageIsError = result != RangeResult.Success;
            dirty = true;

            // V3: also show it as a notification (presentation only).
            if (result == RangeResult.Success)
                UiOverlay.Notify("range:" + success, success.TrimEnd('.'), null, NotificationKind.Good, NotificationPriority.Normal, "range");
            else if (result == RangeResult.NotEnoughMoney)
                UiOverlay.InsufficientFunds();
            else
                UiOverlay.Notify("range-error", "Cannot do that", result.Describe(), NotificationKind.Bad, NotificationPriority.Normal, "warning");
        }

        private void SelectRobot(string robotId)
        {
            if (selectedRobotId == robotId) return;
            selectedRobotId = robotId;
            resetRightScroll = true;
            message = null;
            dirty = true;
        }

        private void SetMode(string robotId, Mode newMode)
        {
            bool same = selectedRobotId == robotId && mode == newMode;
            selectedRobotId = robotId;
            mode = same ? Mode.None : newMode; // clicking the active button again closes the picker
            resetRightScroll = true;
            message = null;
            dirty = true;
        }

        private void CloseRight()
        {
            if (mode != Mode.None) mode = Mode.None;
            else selectedRobotId = null; // only reachable on narrow windows (the drawer)
            resetRightScroll = true;
            dirty = true;
        }

        // ---------- Drawing ----------

        private void RebuildAll()
        {
            ShootingRangeFacility facility = range.Facility;

            // Keep the selection valid; on wide windows always have a robot selected so the right panel is useful.
            if (selectedRobotId != null && facility.FindRobot(selectedRobotId) == null)
            {
                selectedRobotId = null;
                mode = Mode.None;
            }
            if (!narrow && selectedRobotId == null && facility.IsUnlocked && facility.Robots.Count > 0)
                selectedRobotId = facility.Robots[0].Id;

            ApplyLayout();
            if (facility.IsUnlocked && tab == Tab.Robots)
            {
                RebuildList();
                RebuildRight();
            }
            if (facility.IsUnlocked && tab == Tab.Upgrades) RefreshUpgradeCards(true);
            if (facility.IsUnlocked && tab == Tab.RangeView && viewTab != null) viewTab.Refresh();
            UpdateLive();
        }

        private void ApplyLayout()
        {
            tabRobots.style.display = tab == Tab.Robots ? DisplayStyle.Flex : DisplayStyle.None;
            tabUpgrades.style.display = tab == Tab.Upgrades ? DisplayStyle.Flex : DisplayStyle.None;
            tabExpansion.style.display = tab == Tab.Expansion ? DisplayStyle.Flex : DisplayStyle.None;
            tabView.style.display = tab == Tab.RangeView ? DisplayStyle.Flex : DisplayStyle.None;
            if (viewTab != null)
            {
                viewTab.SetNarrow(narrow);
                // The cosmetic range only draws while this tab is visible on an open page of an unlocked facility.
                viewTab.SetShown(isOpen && tab == Tab.RangeView && range.Facility.IsUnlocked);
            }
            foreach (KeyValuePair<Tab, Button> entry in tabChips) entry.Value.EnableInClassList("tab--active", entry.Key == tab);

            tabRobots.EnableInClassList("range-split--narrow", narrow);
            rangeRight.EnableInClassList("range-right--drawer", narrow);
            rangeRight.style.display = !narrow || selectedRobotId != null ? DisplayStyle.Flex : DisplayStyle.None;
            rightClose.style.display = narrow || mode != Mode.None ? DisplayStyle.Flex : DisplayStyle.None;
            rightClose.text = mode != Mode.None ? "Close picker" : "Close";
        }

        /// <summary>Cheap in-place updates: numbers, purchase buttons and affordability. Never rebuilds lists.</summary>
        private void UpdateLive()
        {
            ShootingRangeFacility facility = range.Facility;
            double balance = playerWallet.Wallet.Balance;

            SetText(statusLabel, string.IsNullOrEmpty(message) ? " " : message);
            statusLabel.EnableInClassList("status--ok", !string.IsNullOrEmpty(message) && !messageIsError);
            statusLabel.EnableInClassList("status--error", !string.IsNullOrEmpty(message) && messageIsError);

            bool unlocked = facility.IsUnlocked;
            lockedCard.style.display = unlocked ? DisplayStyle.None : DisplayStyle.Flex;
            facilityRoot.style.display = unlocked ? DisplayStyle.Flex : DisplayStyle.None;

            if (!unlocked)
            {
                double cost = facility.Settings.UnlockCost;
                SetText(lockedText, "Robots shoot targets for you and earn money all the time, even while you are away.\n" +
                                    $"Requires character level {range.RequiredCharacterLevel} (you are level {range.CharacterLevel}) " +
                                    $"and costs {UiFormat.Number(cost)}. You have {UiFormat.Number(balance)}.");
                SetText(unlockButton, $"Buy Shooting Range ({UiFormat.Number(cost)})");
                unlockButton.SetEnabled(range.MeetsLevelRequirement && balance >= cost);
                return;
            }

            FacilityOverview o = RangeProjection.Summarize(facility, range.Production);
            RangeStatistics stats = range.Production.Statistics;

            SetText(moneyTile.Value, UiFormat.Number(balance));
            SetText(incomeTile.Value, $"{UiFormat.Number(o.IncomePerSecond)}/s");
            SetText(incomeTile.Sub, $"{UiFormat.Number(o.IncomePerHour)}/h");
            SetText(lifetimeTile.Value, UiFormat.Number(stats.LifetimeEarnings));
            SetText(lifetimeTile.Sub, $"offline {UiFormat.Number(stats.LifetimeOfflineEarnings)}");
            SetText(lanesTile.Value, $"{o.Lanes} / {o.MaxLanes}");
            SetText(lanesTile.Sub, $"{o.EmptyLanes} empty");
            SetText(robotsTile.Value, $"{o.Robots} / {o.MaxRobots}");
            SetText(robotsTile.Sub, $"{o.RobotsWithoutWeapon} without weapon");
            SetText(producingTile.Value, $"{o.ProducingRobots} / {o.Robots}");
            SetText(producingTile.Sub, "robots earning");

            RangeResult laneResult = RangeProjection.PreviewBuyLane(facility, balance);
            SetText(buyLaneButton, laneResult == RangeResult.AtMaxCapacity ? "Lanes at maximum" : $"Buy Lane ({UiFormat.Number(facility.NextLaneCost)})");
            buyLaneButton.SetEnabled(laneResult == RangeResult.Success);
            SetText(laneInfo, $"Lanes {o.Lanes} / {o.MaxLanes}  -  {o.EmptyLanes} empty (no robot)");
            SetText(laneNote, Reason(laneResult, true));

            RangeResult robotResult = RangeProjection.PreviewBuyRobot(facility, balance);
            SetText(buyRobotButton, robotResult == RangeResult.AtMaxCapacity ? "Robots at maximum" : $"Buy Robot ({UiFormat.Number(facility.NextRobotCost)})");
            buyRobotButton.SetEnabled(robotResult == RangeResult.Success);
            SetText(robotInfo, $"Robots {o.Robots} / {o.MaxRobots}  -  {o.RobotsWithoutWeapon} without a weapon, {o.ProducingRobots} producing");
            SetText(robotNote, Reason(robotResult, false));

            foreach (KeyValuePair<Button, double> entry in liveUnlockButtons) entry.Key.SetEnabled(balance >= entry.Value);
            if (tab == Tab.Upgrades) RefreshUpgradeCards(false);
        }

        private static string Reason(RangeResult result, bool lane)
        {
            switch (result)
            {
                case RangeResult.Success: return lane ? "Ready to buy." : "Ready to buy (a free lane is available).";
                case RangeResult.AtMaxCapacity: return "Maximum capacity reached for now.";
                case RangeResult.NotEnoughMoney: return "Not enough money.";
                case RangeResult.NoFreeLane: return "Every lane already has a robot. Buy a lane first.";
                default: return result.Describe();
            }
        }

        private static void SetText(TextElement element, string text)
        {
            if (element.text != text) element.text = text;
        }

        // ---------- Left: the robot list ----------

        private void RebuildList()
        {
            Vector2 offset = leftScroll.scrollOffset; // keep the list position across rebuilds
            leftScroll.contentContainer.Clear();

            ShootingRangeFacility facility = range.Facility;
            var laneNumbers = new Dictionary<string, int>();
            int laneIndex = 0;
            foreach (RangeLane lane in facility.Lanes) laneNumbers[lane.Id] = ++laneIndex;

            int robotNumber = 0;
            foreach (RangeRobot robot in facility.Robots)
            {
                robotNumber++;
                leftScroll.Add(BuildRobotRow(robot, robotNumber, laneNumbers.TryGetValue(robot.LaneId, out int n) ? n : 0));
            }

            foreach (RangeLane lane in facility.Lanes)
            {
                if (facility.GetRobotOnLane(lane.Id) != null) continue;
                var row = new VisualElement();
                row.AddToClassList("range-row");
                row.AddToClassList("range-row--empty");
                row.Add(MakeLabel($"Lane {laneNumbers[lane.Id]}: empty (no robot) - buy a robot in Expansion", "range-row__sub--muted"));
                leftScroll.Add(row);
            }

            leftScroll.schedule.Execute(() => leftScroll.scrollOffset = offset);
        }

        private VisualElement BuildRobotRow(RangeRobot robot, int robotNumber, int laneNumber)
        {
            double income = range.Production.GetRobotMoneyPerSecond(robot);
            TargetDefinition target = range.FindTarget(robot.TargetId);
            bool hasWeapon = robot.Weapon != null;
            bool producing = hasWeapon && income > 0d;

            var row = new VisualElement { focusable = false };
            row.AddToClassList("range-row");
            row.EnableInClassList("range-row--selected", robot.Id == selectedRobotId);
            row.EnableInClassList("range-row--idle", !producing);
            string robotId = robot.Id;
            row.RegisterCallback<ClickEvent>(_ => SelectRobot(robotId));

            var top = new VisualElement { pickingMode = PickingMode.Ignore };
            top.AddToClassList("range-row__line");
            Label title = MakeLabel($"Robot {robotNumber}  -  Lane {laneNumber}", "range-row__title");
            Label incomeLabel = MakeLabel(producing ? $"{UiFormat.Number(income)}/s" : "0/s", "range-row__title", producing ? "stat--better" : "stat--worse");
            title.pickingMode = incomeLabel.pickingMode = PickingMode.Ignore;
            top.Add(title);
            top.Add(incomeLabel);
            row.Add(top);

            var sub = new VisualElement { pickingMode = PickingMode.Ignore };
            sub.AddToClassList("range-row__line");
            Label weaponLabel;
            if (hasWeapon)
            {
                weaponLabel = MakeLabel(FullName(robot.Weapon), "range-row__sub");
                weaponLabel.style.color = RarityColor(robot.Weapon.Rarity);
            }
            else
            {
                weaponLabel = MakeLabel("No weapon assigned", "range-row__sub", "stat--worse");
            }
            Label targetLabel = MakeLabel($"{(target != null ? target.displayName : "no target")}  -  {UiFormat.Percent(range.Facility.EffectiveAccuracy)} acc.", "range-row__sub--muted");
            weaponLabel.pickingMode = targetLabel.pickingMode = PickingMode.Ignore;
            sub.Add(weaponLabel);
            sub.Add(targetLabel);
            row.Add(sub);

            if (hasWeapon)
            {
                WeaponInstance weapon = robot.Weapon;
                tooltips.Register(row, () => RowTooltip(weapon));
            }
            return row;
        }

        // ---------- Right: the selected robot ----------

        private void RebuildRight()
        {
            Vector2 offset = resetRightScroll ? Vector2.zero : rightScroll.scrollOffset;
            resetRightScroll = false;

            rightScroll.contentContainer.Clear();
            rightSummary.Clear();
            rightActions.Clear();
            rightControls.Clear();
            liveUnlockButtons.Clear();

            RangeRobot robot = selectedRobotId != null ? range.Facility.FindRobot(selectedRobotId) : null;
            if (robot == null)
            {
                SetText(rightTitle, "Robot details");
                rightScroll.Add(MakeLabel("Select a robot in the list.", "text", "text--small", "text--muted"));
                return;
            }

            int number = RobotNumber(robot);
            SetText(rightTitle, $"Robot {number}  -  Lane {LaneNumber(robot)}");
            BuildSummary(robot);
            BuildActions(robot);

            if (mode == Mode.Weapon) BuildWeaponPicker(robot);
            else if (mode == Mode.Target) BuildTargetSelector(robot);
            else BuildDetails(robot);

            rightScroll.schedule.Execute(() => rightScroll.scrollOffset = offset);
        }

        private int RobotNumber(RangeRobot robot)
        {
            int n = 0;
            foreach (RangeRobot candidate in range.Facility.Robots)
            {
                n++;
                if (candidate == robot) return n;
            }
            return 0;
        }

        private int LaneNumber(RangeRobot robot)
        {
            int n = 0;
            foreach (RangeLane lane in range.Facility.Lanes)
            {
                n++;
                if (lane.Id == robot.LaneId) return n;
            }
            return 0;
        }

        /// <summary>The pinned robot summary: always visible, so the current weapon stays in view while comparing replacements.</summary>
        private void BuildSummary(RangeRobot robot)
        {
            double income = range.Production.GetRobotMoneyPerSecond(robot);
            TargetDefinition target = range.FindTarget(robot.TargetId);

            var box = new VisualElement();
            box.AddToClassList("range-summary");

            if (robot.Weapon != null)
            {
                WeaponInstance weapon = robot.Weapon;
                Label name = MakeLabel(FullName(weapon), "range-summary__line");
                name.style.color = RarityColor(weapon.Rarity);
                box.Add(name);
                bool locked = playerInventory != null && playerInventory.Locks.IsLocked(weapon.Id);
                Label details = MakeLabel(
                    $"Level {weapon.ItemLevel}  -  roll {UiFormat.Percent(WeaponRollQuality.Overall(weapon))}  -  " +
                    $"DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}{(locked ? "  -  Locked" : string.Empty)}", "range-summary__line", "range-summary__line--muted");
                box.Add(details);
                tooltips.Register(details, () => RowTooltip(weapon));
            }
            else
            {
                box.Add(MakeLabel("No weapon - produces no income", "range-summary__line", "stat--worse"));
            }

            box.Add(MakeLabel(
                $"Target: {(target != null ? target.displayName : "unknown")}  -  accuracy {UiFormat.Percent(range.Facility.EffectiveAccuracy)}  -  " +
                $"income {UiFormat.Number(income)}/s", "range-summary__line", "range-summary__line--muted"));
            rightSummary.Add(box);
        }

        private void BuildActions(RangeRobot robot)
        {
            string robotId = robot.Id;
            bool hasWeapon = robot.Weapon != null;

            Button weaponButton = MakeButton(hasWeapon ? "Change Weapon" : "Assign Weapon", () => SetMode(robotId, Mode.Weapon));
            weaponButton.AddToClassList("button--small"); weaponButton.AddToClassList("range-action");
            weaponButton.EnableInClassList("button--primary", mode == Mode.Weapon);
            rightActions.Add(weaponButton);

            if (hasWeapon)
            {
                Button unassign = MakeButton("Unassign", () => Report(range.TryUnassignWeapon(robotId), "Weapon returned to your inventory."));
                unassign.AddToClassList("button--small"); unassign.AddToClassList("range-action");
                rightActions.Add(unassign);
            }

            Button targetButton = MakeButton("Select Target", () => SetMode(robotId, Mode.Target));
            targetButton.AddToClassList("button--small"); targetButton.AddToClassList("range-action");
            targetButton.EnableInClassList("button--primary", mode == Mode.Target);
            rightActions.Add(targetButton);
        }

        private void BuildDetails(RangeRobot robot)
        {
            TargetDefinition target = range.FindTarget(robot.TargetId);

            // production figures first: the numbers a player manages a robot by
            var tiles = new VisualElement(); tiles.AddToClassList("range-robot-tiles");
            double robotIncome = range.Production.GetRobotMoneyPerSecond(robot);
            AddRobotTile(tiles, "Income", robot.Weapon != null ? $"{UiFormat.Number(robotIncome)}/s" : "-", true);
            AddRobotTile(tiles, "Accuracy", UiFormat.Percent(range.Facility.EffectiveAccuracy), false);
            AddRobotTile(tiles, "Weapon DPS", robot.Weapon != null ? UiFormat.Number(robot.Weapon.Damage * robot.Weapon.ShotsPerSecond) : "-", false);
            AddRobotTile(tiles, "Target health", target != null ? UiFormat.Number(target.health) : "-", false);
            AddRobotTile(tiles, "Target reward", target != null ? UiFormat.Number(target.reward) : "-", true);
            AddRobotTile(tiles, "Respawn", target != null ? $"{UiFormat.Number(target.respawnSeconds)}s" : "-", false);
            rightScroll.Add(tiles);

            var detailCols = new VisualElement(); detailCols.AddToClassList("range-detail-cols"); rightScroll.Add(detailCols);
            var weaponCol = new VisualElement(); weaponCol.AddToClassList("range-detail-col"); detailCols.Add(weaponCol);
            var targetCol = new VisualElement(); targetCol.AddToClassList("range-detail-col"); detailCols.Add(targetCol);
            weaponCol.Add(MakeLabel("Weapon", "section-label"));
            if (robot.Weapon != null)
            {
                WeaponInstance weapon = robot.Weapon;
                AddStat(weaponCol, "Rarity", RarityName(weapon.Rarity));
                AddStat(weaponCol, "Item level", weapon.ItemLevel.ToString());
                AddStat(weaponCol, "Damage", UiFormat.Number(weapon.Damage));
                AddStat(weaponCol, "Fire rate", $"{UiFormat.Number(weapon.ShotsPerSecond)}/s");
                AddStat(weaponCol, "DPS", UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond));
                AddStat(weaponCol, "Damage roll", UiFormat.Percent(weapon.DamageRollQuality));
                AddStat(weaponCol, "Fire rate roll", UiFormat.Percent(weapon.FireRateRollQuality));
                if (trading != null) AddStat(weaponCol, "Sell value", UiFormat.Number(trading.GetSellValue(weapon)));
            }
            else
            {
                weaponCol.Add(MakeLabel("None. Use Assign Weapon above.", "text", "text--small", "text--muted"));
            }

            targetCol.Add(MakeLabel("Target", "section-label"));
            if (target != null)
            {
                AddStat(targetCol, "Name", target.displayName);
                AddStat(targetCol, "Health", UiFormat.Number(target.health));
                AddStat(targetCol, "Armor", UiFormat.Number(target.armor));
                AddStat(targetCol, "Reward", UiFormat.Number(target.reward));
                AddStat(targetCol, "Respawn", $"{UiFormat.Number(target.respawnSeconds)}s");
            }
        }

        private static void AddRobotTile(VisualElement parent, string caption, string value, bool money)
        {
            var tile = new VisualElement();
            tile.AddToClassList("range-robot-tile");
            if (money) tile.AddToClassList("range-robot-tile--money");
            tile.Add(MakeLabel(caption, "range-robot-tile__caption"));
            tile.Add(MakeLabel(value, "range-robot-tile__value"));
            parent.Add(tile);
        }

        private static void AddStat(VisualElement parent, string label, string value)
        {
            var line = new VisualElement();
            line.AddToClassList("stat-line");
            line.Add(MakeLabel(label, "stat-line__label"));
            line.Add(MakeLabel(value, "stat-line__value"));
            parent.Add(line);
        }

        // ---------- Weapon picker ----------

        private void BuildWeaponPicker(RangeRobot robot)
        {
            ShootingRangeFacility facility = range.Facility;
            double accuracy = facility.BaseAccuracy;
            TargetDefinition target = range.FindTarget(robot.TargetId);
            double currentIncome = range.Production.GetRobotMoneyPerSecond(robot);
            bool replacing = robot.Weapon != null;

            rightControls.Add(MakeLabel(
                $"Projected income on {(target != null ? target.displayName : "no target")} at {UiFormat.Percent(facility.EffectiveAccuracy)} accuracy, including your facility upgrades. " +
                "Character training does not apply to robots.", "text", "text--small", "text--muted", "range-note"));

            var bar = new VisualElement();
            bar.AddToClassList("sort-bar");
            for (int i = 0; i < sortChoices.Length; i++)
            {
                int index = i;
                Button chip = MakeButton(sortChoices[i].Label, () => { sortIndex = index; resetRightScroll = true; dirty = true; });
                chip.RemoveFromClassList("button");
                chip.AddToClassList("tab");
                chip.EnableInClassList("tab--active", i == sortIndex);
                bar.Add(chip);
            }
            rightControls.Add(bar);

            string equippedId = playerEquipment != null && playerEquipment.Slots != null && playerEquipment.Slots.PrimaryWeapon != null
                ? playerEquipment.Slots.PrimaryWeapon.Id
                : null;
            List<WeaponInstance> candidates = RangeProjection.AssignableWeapons(
                playerInventory != null ? playerInventory.Inventory.Items : null, equippedId,
                id => facility.FindRobotWithWeapon(id) != null);

            SortChoice choice = sortChoices[sortIndex];
            List<WeaponOption> options = RangeProjection.RankWeapons(candidates, accuracy, target, choice.Key, true,
                trading != null ? (Func<WeaponInstance, double>)trading.GetSellValue : null, facility.Modifiers);

            if (options.Count == 0)
                rightScroll.Add(MakeLabel("No weapon is available. Weapons that are equipped or already on a robot cannot be chosen.", "text", "text--small", "text--muted"));

            string robotId = robot.Id;
            foreach (WeaponOption option in options)
            {
                WeaponInstance weapon = option.Weapon;
                bool isLocked = playerInventory != null && playerInventory.Locks.IsLocked(weapon.Id);

                var row = new VisualElement { focusable = false };
                row.AddToClassList("weapon-row");
                row.AddToClassList("range-pick");
                row.style.borderLeftColor = RarityColor(weapon.Rarity);

                var info = new VisualElement { pickingMode = PickingMode.Ignore };
                info.AddToClassList("weapon-row__info");
                Label name = MakeLabel(FullName(weapon), "weapon-row__name");
                name.style.color = RarityColor(weapon.Rarity);
                Label subtitle = MakeLabel(
                    $"Level {weapon.ItemLevel}  -  roll {UiFormat.Percent(WeaponRollQuality.Overall(weapon))}  -  DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}{(isLocked ? "  -  Locked" : string.Empty)}",
                    "weapon-row__subtitle");
                name.pickingMode = subtitle.pickingMode = PickingMode.Ignore;
                info.Add(name);
                info.Add(subtitle);
                row.Add(info);

                var right = new VisualElement { pickingMode = PickingMode.Ignore };
                right.AddToClassList("range-pick__right");
                Label income = MakeLabel($"{UiFormat.Number(option.Income)}/s", "range-pick__income");
                income.pickingMode = PickingMode.Ignore;
                right.Add(income);
                if (replacing)
                {
                    Label change = ChangeLabel(currentIncome, option.Income);
                    change.pickingMode = PickingMode.Ignore;
                    right.Add(change);
                }
                row.Add(right);

                string weaponId = weapon.Id;
                row.RegisterCallback<ClickEvent>(_ => Report(range.TryAssignWeapon(robotId, weaponId),
                    replacing ? "Weapon replaced. The old weapon is back in your inventory." : "Weapon assigned."));
                tooltips.Register(row, () => RowTooltip(weapon));
                rightScroll.Add(row);
            }
        }

        /// <summary>The income change as a coloured label (shared comparison style): signs and numbers always, colour as a second cue.</summary>
        private static Label ChangeLabel(double currentIncome, double newIncome)
        {
            Label label = MakeLabel(string.Empty, "range-pick__change");
            StatComparison.Apply(label, StatComparison.Compare(currentIncome, newIncome), "/s", "  new income");
            return label;
        }

        // ---------- Target selector ----------

        private void BuildTargetSelector(RangeRobot robot)
        {
            ShootingRangeFacility facility = range.Facility;
            double accuracy = facility.BaseAccuracy;
            TargetCatalog catalog = range.Targets;
            double balance = playerWallet.Wallet.Balance;

            rightControls.Add(MakeLabel(
                robot.Weapon != null
                    ? $"Projected income with {FullName(robot.Weapon)} at {UiFormat.Percent(facility.EffectiveAccuracy)} accuracy, including your facility upgrades. The best unlocked target is marked. Nothing changes until you click."
                    : "This robot has no weapon, so no income can be projected yet. You can still choose its target.",
                "text", "text--small", "text--muted", "range-note"));

            List<TargetOption> options = RangeProjection.EvaluateTargets(
                catalog != null ? catalog.targets : null, robot.Weapon, accuracy, facility.IsTargetUnlocked, facility.Modifiers);

            if (options.Count == 0)
                rightScroll.Add(MakeLabel("No targets are configured (assign a Target Catalog).", "text", "text--small", "text--muted"));

            string robotId = robot.Id;
            foreach (TargetOption option in options)
            {
                TargetDefinition target = option.Target;
                bool current = robot.TargetId == target.id;

                var row = new VisualElement { focusable = false };
                row.AddToClassList("weapon-row");
                row.AddToClassList("range-pick");
                row.EnableInClassList("weapon-row--selected", current);
                row.EnableInClassList("range-row-best", option.IsBest);

                var info = new VisualElement { pickingMode = PickingMode.Ignore };
                info.AddToClassList("weapon-row__info");
                string tags = (current ? "  (current)" : string.Empty) + (option.IsBest ? "  - best for this weapon" : string.Empty);
                Label title = MakeLabel(target.displayName + tags, "weapon-row__name");
                if (option.IsBest) title.AddToClassList("range-tag");
                Label subtitle = MakeLabel(
                    $"Health {UiFormat.Number(target.health)}  -  armor {UiFormat.Number(target.armor)}  -  reward {UiFormat.Number(target.reward)}  -  respawn {UiFormat.Number(target.respawnSeconds)}s",
                    "weapon-row__subtitle");
                title.pickingMode = subtitle.pickingMode = PickingMode.Ignore;
                info.Add(title);
                info.Add(subtitle);
                row.Add(info);

                var right = new VisualElement();
                right.AddToClassList("range-pick__right");
                string incomeText = robot.Weapon == null ? "-" : $"{UiFormat.Number(option.Income)}/s";
                Label income = MakeLabel(incomeText, "range-pick__income");
                income.pickingMode = PickingMode.Ignore;
                right.Add(income);

                string targetId = target.id;
                if (option.Unlocked)
                {
                    row.RegisterCallback<ClickEvent>(_ => Report(range.TrySelectTarget(robotId, targetId), "Target selected."));
                }
                else
                {
                    double cost = target.unlockCost;
                    Button unlock = MakeButton($"Unlock ({UiFormat.Number(cost)})", () => Report(range.TryUnlockTarget(targetId), "Target unlocked."));
                    unlock.AddToClassList("button--small");
                    unlock.SetEnabled(balance >= cost);
                    liveUnlockButtons.Add(new KeyValuePair<Button, double>(unlock, cost));
                    right.Add(unlock);
                }
                row.Add(right);
                rightScroll.Add(row);
            }
        }

        // ---------- Upgrades tab ----------

        /// <summary>Creates one card per configured upgrade (the list comes from the Shooting Range Config, so new upgrades appear without UI changes).</summary>
        private void BuildUpgradeCards()
        {
            upgradesList.Clear();
            upgradeCards.Clear();

            foreach (UpgradeDefinition definition in range.Facility.Upgrades.Definitions)
            {
                var card = new UpgradeCardUi { Definition = definition };
                var root = new VisualElement();
                root.AddToClassList("card");
                root.AddToClassList("range-upgrade");

                // compact three-column row: name + description | current / next / income | cost + Buy
                var info = new VisualElement();
                info.AddToClassList("range-upgrade__info");
                var head = new VisualElement();
                head.AddToClassList("range-upgrade__head");
                head.Add(MakeLabel(definition.displayName, "section-title", "range-upgrade__name"));
                card.Level = MakeLabel(string.Empty, "text", "text--small", "range-upgrade__level");
                head.Add(card.Level);
                info.Add(head);
                if (!string.IsNullOrWhiteSpace(definition.description))
                    info.Add(MakeLabel(definition.description, "range-upgrade__line", "range-upgrade__line--muted"));
                root.Add(info);

                var lines = new VisualElement();
                lines.AddToClassList("range-upgrade__lines");
                card.Current = MakeLabel(string.Empty, "range-upgrade__line");
                card.Next = MakeLabel(string.Empty, "range-upgrade__line");
                card.Income = MakeLabel(string.Empty, "range-upgrade__line");
                lines.Add(card.Current);
                lines.Add(card.Next);
                lines.Add(card.Income);
                root.Add(lines);

                var buy = new VisualElement();
                buy.AddToClassList("range-upgrade__buy");
                card.Buy = new Button { text = "Buy", focusable = false };
                card.Buy.AddToClassList("button");
                card.Buy.AddToClassList("button--primary");
                card.Buy.AddToClassList("button--small");
                UpgradeKind kind = definition.kind;
                card.Buy.clicked += () => Report(range.TryBuyUpgrade(kind), "Upgrade bought.");
                card.Cost = MakeLabel(string.Empty, "text", "text--small", "text--money");
                card.Reason = MakeLabel(string.Empty, "range-upgrade__reason");
                var buyLine = new VisualElement();
                buyLine.AddToClassList("range-upgrade__buyline");
                buyLine.Add(card.Buy);
                buyLine.Add(card.Cost);
                buy.Add(buyLine);
                buy.Add(card.Reason);
                root.Add(buy);

                upgradesList.Add(root);
                upgradeCards.Add(card);
            }
        }

        /// <summary>
        /// Updates the cards in place. The (more expensive) income previews are recomputed only when the facility
        /// changed; the 4-per-second refresh only updates what money changes: the cost line, the button and the reason.
        /// </summary>
        private void RefreshUpgradeCards(bool recomputePreviews)
        {
            ShootingRangeFacility facility = range.Facility;
            FacilityUpgrades upgrades = facility.Upgrades;
            double balance = playerWallet.Wallet.Balance;

            foreach (UpgradeCardUi card in upgradeCards)
            {
                UpgradeDefinition definition = card.Definition;
                int level = upgrades.GetLevel(definition);
                bool maxed = upgrades.IsMaxed(definition);
                bool performance = definition.kind != UpgradeKind.LaneCapacity && definition.kind != UpgradeKind.RobotCapacity;

                if (recomputePreviews)
                {
                    SetText(card.Level, definition.maxLevel > 0 ? $"Level {level} / {definition.maxLevel}" : $"Level {level}");
                    UpgradeMetric current = Metric(facility, definition, level);
                    UpgradeMetric next = Metric(facility, definition, level + 1);

                    SetText(card.Current, $"Current: {current.Text}");
                    if (maxed)
                    {
                        SetText(card.Next, "Maximum level reached.");
                        StatComparison.SetKind(card.Next, DeltaKind.Same);
                    }
                    else
                    {
                        SetText(card.Next, $"Next level: {next.Text}");
                        StatComparison.SetKind(card.Next, StatComparison.Compare(current.Value, next.Value, definition.kind == UpgradeKind.FasterRespawn).Kind);
                    }

                    card.Preview = performance && !maxed
                        ? RangeProjection.PreviewUpgrade(facility, range.FindTarget, definition.kind)
                        : default;

                    if (!performance || maxed)
                    {
                        SetText(card.Income, string.Empty);
                        card.Income.style.display = DisplayStyle.None;
                    }
                    else
                    {
                        card.Income.style.display = DisplayStyle.Flex;
                        UpgradeIncomePreview p = card.Preview;
                        StatDelta delta = StatComparison.Compare(p.Before, p.After);
                        SetText(card.Income, p.Before <= 0d && p.After <= 0d
                            ? "Facility income: no armed robots yet, so no income to improve."
                            : $"Facility income: {UiFormat.Number(p.Before)}/s -> {UiFormat.Number(p.After)}/s  ({StatComparison.Text(delta, "/s")})");
                        StatComparison.SetKind(card.Income, delta.Kind);
                    }
                }

                RangeResult result = upgrades.PreviewBuy(definition.kind, balance);
                if (!facility.IsUnlocked) result = RangeResult.FacilityLocked;
                double cost = upgrades.NextCost(definition);

                SetText(card.Cost, maxed ? string.Empty : UiFormat.Number(cost));
                SetText(card.Buy, maxed ? "Maxed" : "Buy");
                card.Buy.SetEnabled(result == RangeResult.Success);
                SetText(card.Reason, result == RangeResult.Success ? string.Empty
                    : result == RangeResult.NotEnoughMoney ? $"Not enough money - need {UiFormat.Number(cost - balance)} more."
                    : result == RangeResult.AtMaxLevel ? "Maximum level reached."
                    : result.Describe());
            }
        }

        private struct UpgradeMetric
        {
            public double Value; // the number compared for "better or worse"
            public string Text;  // what the player reads
        }

        /// <summary>The effect of an upgrade at a level as readable text, plus the number used to judge whether a change is good.</summary>
        private UpgradeMetric Metric(ShootingRangeFacility facility, UpgradeDefinition definition, int level)
        {
            FacilityUpgrades upgrades = facility.Upgrades;
            double effect = upgrades.EffectAt(definition, level);
            switch (definition.kind)
            {
                case UpgradeKind.TargetRewards:
                    return new UpgradeMetric { Value = 1d + effect, Text = $"+{Pct(effect)} target rewards" };
                case UpgradeKind.FasterRespawn:
                    return new UpgradeMetric { Value = 1d - effect, Text = $"respawn time {Pct(1d - effect)} of normal (-{Pct(effect)})" }; // lower is better
                case UpgradeKind.RobotAccuracy:
                    return new UpgradeMetric { Value = facility.BaseAccuracy + effect, Text = $"robot accuracy {Pct(facility.BaseAccuracy + effect)} (limit {Pct(facility.Settings.AccuracyCap)})" };
                case UpgradeKind.RobotFireRate:
                    return new UpgradeMetric { Value = 1d + effect, Text = $"+{Pct(effect)} robot fire rate" };
                case UpgradeKind.LaneCapacity:
                    return new UpgradeMetric { Value = facility.Settings.MaxLanes + effect, Text = $"maximum lanes {facility.Settings.MaxLanes + (int)effect}" };
                default:
                    return new UpgradeMetric { Value = facility.Settings.MaxRobots + effect, Text = $"maximum robots {facility.Settings.MaxRobots + (int)effect}" };
            }
        }

        private static string Pct(double fraction)
            => (fraction * 100d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";

        // ---------- Helpers ----------

        private static Label MakeLabel(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (string c in classes) label.AddToClassList(c);
            return label;
        }

        private static Button MakeButton(string text, Action onClick)
        {
            var button = new Button(onClick) { text = text, focusable = false };
            button.AddToClassList("button");
            return button;
        }

        private string RowTooltip(WeaponInstance weapon)
        {
            string sell = trading != null ? $"\nSell value {UiFormat.Number(trading.GetSellValue(weapon))}" : string.Empty;
            return $"{FullName(weapon)}  (Level {weapon.ItemLevel})\n" +
                   $"Damage {UiFormat.Number(weapon.Damage)}   Fire rate {UiFormat.Number(weapon.ShotsPerSecond)}/s   DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}\n" +
                   $"Roll quality {UiFormat.Percent(WeaponRollQuality.Overall(weapon))} " +
                   $"(damage {UiFormat.Percent(weapon.DamageRollQuality)}, fire rate {UiFormat.Percent(weapon.FireRateRollQuality)})" + sell;
        }

        private string FullName(WeaponInstance weapon) => $"{RarityName(weapon.Rarity)} {DefinitionName(weapon)}";

        private string DefinitionName(WeaponInstance weapon)
        {
            WeaponCatalog catalog = playerInventory != null ? playerInventory.Catalog : null;
            return catalog != null && catalog.TryGetDefinition(weapon.DefinitionId, out WeaponDefinition definition)
                ? definition.displayName
                : weapon.DefinitionId;
        }

        private string RarityName(Rarity rarity)
        {
            RarityTier tier = playerInventory != null && playerInventory.Catalog != null ? playerInventory.Catalog.FindTier(rarity) : null;
            return tier != null ? tier.displayName : rarity.ToString();
        }

        private Color RarityColor(Rarity rarity)
        {
            RarityTier tier = playerInventory != null && playerInventory.Catalog != null ? playerInventory.Catalog.FindTier(rarity) : null;
            return tier != null ? UiColors.Readable(tier.color) : Color.white;
        }
    }
}
