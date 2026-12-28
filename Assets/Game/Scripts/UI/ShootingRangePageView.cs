using System;
using System.Collections.Generic;
using InfinityForge.Automation;
using InfinityForge.Economy;
using InfinityForge.Inventory;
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
        private enum Tab { Robots, Upgrades, Expansion }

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
            buyLaneButton = content.Q<Button>("buy-lane-button");
            buyRobotButton = content.Q<Button>("buy-robot-button");
            laneInfo = content.Q<Label>("lane-info");
            laneNote = content.Q<Label>("lane-note");
            robotInfo = content.Q<Label>("robot-info");
            robotNote = content.Q<Label>("robot-note");

            moneyTile = MakeTile("Money");
            incomeTile = MakeTile("Passive income");
            lifetimeTile = MakeTile("Lifetime earnings");
            lanesTile = MakeTile("Lanes");
            robotsTile = MakeTile("Robots");
            producingTile = MakeTile("Producing");

            foreach (Tab t in new[] { Tab.Robots, Tab.Upgrades, Tab.Expansion })
            {
                Tab captured = t;
                Button chip = MakeButton(t.ToString(), () => { tab = captured; dirty = true; });
                chip.RemoveFromClassList("button");
                chip.AddToClassList("chip");
                tabChips[t] = chip;
                tabBar.Add(chip);
            }

            foreach (Button button in new[] { unlockButton, buyLaneButton, buyRobotButton, rightClose }) button.focusable = false;

            unlockButton.clicked += () => Report(range.TryUnlockFacility(), "Shooting range bought.");
            buyLaneButton.clicked += () => Report(range.TryBuyLane(), "Lane bought.");
            buyRobotButton.clicked += () => Report(range.TryBuyRobot(), "Robot bought.");
            rightClose.clicked += CloseRight;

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
            UpdateLive();
        }

        private void ApplyLayout()
        {
            tabRobots.style.display = tab == Tab.Robots ? DisplayStyle.Flex : DisplayStyle.None;
            tabUpgrades.style.display = tab == Tab.Upgrades ? DisplayStyle.Flex : DisplayStyle.None;
            tabExpansion.style.display = tab == Tab.Expansion ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (KeyValuePair<Tab, Button> entry in tabChips) entry.Value.EnableInClassList("chip--active", entry.Key == tab);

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
            Label targetLabel = MakeLabel($"{(target != null ? target.displayName : "no target")}  -  {UiFormat.Percent(range.Facility.Settings.RobotAccuracy)} acc.", "range-row__sub--muted");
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
                $"Target: {(target != null ? target.displayName : "unknown")}  -  accuracy {UiFormat.Percent(range.Facility.Settings.RobotAccuracy)}  -  " +
                $"income {UiFormat.Number(income)}/s", "range-summary__line", "range-summary__line--muted"));
            rightSummary.Add(box);
        }

        private void BuildActions(RangeRobot robot)
        {
            string robotId = robot.Id;
            bool hasWeapon = robot.Weapon != null;

            Button weaponButton = MakeButton(hasWeapon ? "Change Weapon" : "Assign Weapon", () => SetMode(robotId, Mode.Weapon));
            weaponButton.AddToClassList("button--small");
            weaponButton.EnableInClassList("button--primary", mode == Mode.Weapon);
            rightActions.Add(weaponButton);

            if (hasWeapon)
            {
                Button unassign = MakeButton("Unassign", () => Report(range.TryUnassignWeapon(robotId), "Weapon returned to your inventory."));
                unassign.AddToClassList("button--small");
                rightActions.Add(unassign);
            }

            Button targetButton = MakeButton("Select Target", () => SetMode(robotId, Mode.Target));
            targetButton.AddToClassList("button--small");
            targetButton.EnableInClassList("button--primary", mode == Mode.Target);
            rightActions.Add(targetButton);
        }

        private void BuildDetails(RangeRobot robot)
        {
            TargetDefinition target = range.FindTarget(robot.TargetId);

            rightScroll.Add(MakeLabel("Weapon", "section-label"));
            if (robot.Weapon != null)
            {
                WeaponInstance weapon = robot.Weapon;
                AddStat(rightScroll, "Rarity", RarityName(weapon.Rarity));
                AddStat(rightScroll, "Item level", weapon.ItemLevel.ToString());
                AddStat(rightScroll, "Damage", UiFormat.Number(weapon.Damage));
                AddStat(rightScroll, "Fire rate", $"{UiFormat.Number(weapon.ShotsPerSecond)}/s");
                AddStat(rightScroll, "DPS", UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond));
                AddStat(rightScroll, "Damage roll", UiFormat.Percent(weapon.DamageRollQuality));
                AddStat(rightScroll, "Fire rate roll", UiFormat.Percent(weapon.FireRateRollQuality));
                if (trading != null) AddStat(rightScroll, "Sell value", UiFormat.Number(trading.GetSellValue(weapon)));
            }
            else
            {
                rightScroll.Add(MakeLabel("None. Use Assign Weapon above.", "text", "text--small", "text--muted"));
            }

            rightScroll.Add(MakeLabel("Target", "section-label"));
            if (target != null)
            {
                AddStat(rightScroll, "Name", target.displayName);
                AddStat(rightScroll, "Health", UiFormat.Number(target.health));
                AddStat(rightScroll, "Armor", UiFormat.Number(target.armor));
                AddStat(rightScroll, "Reward", UiFormat.Number(target.reward));
                AddStat(rightScroll, "Respawn", $"{UiFormat.Number(target.respawnSeconds)}s");
            }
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
            double accuracy = facility.Settings.RobotAccuracy;
            TargetDefinition target = range.FindTarget(robot.TargetId);
            double currentIncome = range.Production.GetRobotMoneyPerSecond(robot);
            bool replacing = robot.Weapon != null;

            rightControls.Add(MakeLabel(
                $"Projected income on {(target != null ? target.displayName : "no target")} at {UiFormat.Percent(accuracy)} accuracy. " +
                "Character training does not apply to robots.", "text", "text--small", "text--muted", "range-note"));

            var bar = new VisualElement();
            bar.AddToClassList("sort-bar");
            for (int i = 0; i < sortChoices.Length; i++)
            {
                int index = i;
                Button chip = MakeButton(sortChoices[i].Label, () => { sortIndex = index; resetRightScroll = true; dirty = true; });
                chip.RemoveFromClassList("button");
                chip.AddToClassList("chip");
                chip.EnableInClassList("chip--active", i == sortIndex);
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
                trading != null ? (Func<WeaponInstance, double>)trading.GetSellValue : null);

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
                    Label change = ChangeLabel(RangeProjection.Compare(currentIncome, option.Income));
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

        /// <summary>The income change as a coloured label: green for more, red for less, grey for no change. Always with numbers.</summary>
        private static Label ChangeLabel(IncomeChange change)
        {
            double difference = change.Difference;
            string sign = difference > 1e-9 ? "+" : (difference < -1e-9 ? "-" : string.Empty);
            string text = $"{sign}{UiFormat.Number(Math.Abs(difference))}/s";
            if (change.HasPercent)
            {
                double percent = change.Percent;
                text += $"  {(percent > 1e-9 ? "+" : (percent < -1e-9 ? "-" : string.Empty))}{Math.Abs(percent):0.#}%";
            }
            else if (difference > 1e-9)
            {
                text += "  new income";
            }

            Label label = MakeLabel(text, "range-pick__change");
            label.AddToClassList(difference > 1e-9 ? "stat--better" : (difference < -1e-9 ? "stat--worse" : "text--muted"));
            return label;
        }

        // ---------- Target selector ----------

        private void BuildTargetSelector(RangeRobot robot)
        {
            ShootingRangeFacility facility = range.Facility;
            double accuracy = facility.Settings.RobotAccuracy;
            TargetCatalog catalog = range.Targets;
            double balance = playerWallet.Wallet.Balance;

            rightControls.Add(MakeLabel(
                robot.Weapon != null
                    ? $"Projected income with {FullName(robot.Weapon)} at {UiFormat.Percent(accuracy)} accuracy. The best unlocked target is marked. Nothing changes until you click."
                    : "This robot has no weapon, so no income can be projected yet. You can still choose its target.",
                "text", "text--small", "text--muted", "range-note"));

            List<TargetOption> options = RangeProjection.EvaluateTargets(
                catalog != null ? catalog.targets : null, robot.Weapon, accuracy, facility.IsTargetUnlocked);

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
            return tier != null ? tier.color : Color.white;
        }
    }
}
