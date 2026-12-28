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
    /// The Shooting Range management page (UI Toolkit, Task 6.6). Presentation only: every purchase and change goes
    /// through PlayerShootingRange (the facility rules), and every projected income comes from RangeProjection,
    /// which uses the existing production calculator without touching production state.
    /// The overview and the purchase buttons are updated in place (4 times a second), the robot cards and the
    /// picker are rebuilt only when the facility, the inventory, locks or equipment really change, so money ticking
    /// up never rebuilds the page. The selected robot, the open picker and the scroll positions are kept.
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    [RequireComponent(typeof(TooltipController))]
    public class ShootingRangePageView : MonoBehaviour
    {
        private enum Mode { None, Weapon, Target }

        private struct SortChoice
        {
            public string Label;
            public InventorySortKey? Key; // null = projected income
        }

        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "shooting_range";

        private PageHost host;
        private TooltipController tooltips;

        private PlayerShootingRange range;
        private PlayerInventory playerInventory;
        private PlayerEquipment playerEquipment;
        private PlayerWallet playerWallet;
        private PlayerWeaponTrading trading;

        private bool isOpen;
        private bool bound;
        private bool dirty;
        private float nextLive;

        private string selectedRobotId;
        private Mode mode;
        private int sortIndex; // 0 = projected income
        private Vector2 pickerScroll;
        private string message;
        private bool messageIsError;

        private ScrollView scroll;
        private Label statusLabel, lockedText, laneNote, robotNote;
        private VisualElement lockedCard, facilityRoot, robotsContainer, detailRoot;
        private Button unlockButton, buyLaneButton, buyRobotButton;
        private Label incomeValue, hourlyValue, lifetimeValue, offlineValue, lanesValue, robotsValue, producingValue, noWeaponValue, emptyValue;

        private ScrollView pickerList;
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
                playerInventory.Inventory.Changed += MarkDirty;
                playerInventory.Locks.Changed += MarkDirty;
            }
            if (playerEquipment != null) playerEquipment.Changed += MarkDirty;
            subscribedInventory = playerInventory != null ? playerInventory.Inventory : null;
        }

        private WeaponInventory subscribedInventory;

        private void Unsubscribe()
        {
            if (range != null) range.Changed -= MarkDirty;
            if (subscribedInventory != null) subscribedInventory.Changed -= MarkDirty;
            subscribedInventory = null;
            if (playerInventory != null) playerInventory.Locks.Changed -= MarkDirty;
            if (playerEquipment != null) playerEquipment.Changed -= MarkDirty;
        }

        private void MarkDirty() => dirty = true;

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

        private bool Bind(VisualElement root)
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

            scroll = root.Q<ScrollView>("range-scroll");
            statusLabel = root.Q<Label>("range-status");
            lockedCard = root.Q("locked-card");
            lockedText = root.Q<Label>("locked-text");
            unlockButton = root.Q<Button>("unlock-button");
            facilityRoot = root.Q("facility-root");
            robotsContainer = root.Q("robots-container");
            detailRoot = root.Q("detail-root");
            buyLaneButton = root.Q<Button>("buy-lane-button");
            buyRobotButton = root.Q<Button>("buy-robot-button");
            laneNote = root.Q<Label>("lane-note");
            robotNote = root.Q<Label>("robot-note");

            incomeValue = ValueOf(root, "row-income");
            hourlyValue = ValueOf(root, "row-hourly");
            lifetimeValue = ValueOf(root, "row-lifetime");
            offlineValue = ValueOf(root, "row-offline");
            lanesValue = ValueOf(root, "row-lanes");
            robotsValue = ValueOf(root, "row-robots");
            producingValue = ValueOf(root, "row-producing");
            noWeaponValue = ValueOf(root, "row-noweapon");
            emptyValue = ValueOf(root, "row-empty");

            foreach (Button button in new[] { unlockButton, buyLaneButton, buyRobotButton }) button.focusable = false;

            unlockButton.clicked += () => Report(range.TryUnlockFacility(), "Shooting range bought.");
            buyLaneButton.clicked += () => Report(range.TryBuyLane(), "Lane bought.");
            buyRobotButton.clicked += () => Report(range.TryBuyRobot(), "Robot bought.");

            bound = true;
            return true;
        }

        private static Label ValueOf(VisualElement root, string rowName)
            => root.Q(rowName).Q<Label>(className: "stat-line__value");

        // ---------- Actions (all rules live in PlayerShootingRange / the facility) ----------

        private void Report(RangeResult result, string success)
        {
            message = result == RangeResult.Success ? success : result.Describe();
            messageIsError = result != RangeResult.Success;
            dirty = true;
        }

        // ---------- Drawing ----------

        private void RebuildAll()
        {
            Vector2 offset = scroll.scrollOffset;

            if (selectedRobotId != null && range.Facility.FindRobot(selectedRobotId) == null)
            {
                selectedRobotId = null;
                mode = Mode.None;
            }

            RebuildRobots();
            RebuildDetail();
            UpdateLive();

            scroll.schedule.Execute(() => scroll.scrollOffset = offset); // layout is ready one frame later
        }

        /// <summary>Cheap in-place updates: numbers, purchase buttons and affordability. Never rebuilds lists.</summary>
        private void UpdateLive()
        {
            ShootingRangeFacility facility = range.Facility;
            double balance = playerWallet.Wallet.Balance;

            statusLabel.text = string.IsNullOrEmpty(message) ? " " : message;
            statusLabel.EnableInClassList("status--ok", !string.IsNullOrEmpty(message) && !messageIsError);
            statusLabel.EnableInClassList("status--error", !string.IsNullOrEmpty(message) && messageIsError);

            bool unlocked = facility.IsUnlocked;
            lockedCard.style.display = unlocked ? DisplayStyle.None : DisplayStyle.Flex;
            facilityRoot.style.display = unlocked ? DisplayStyle.Flex : DisplayStyle.None;

            if (!unlocked)
            {
                double cost = facility.Settings.UnlockCost;
                bool levelOk = range.MeetsLevelRequirement;
                lockedText.text = $"Robots shoot targets for you and earn money all the time, even while you are away.\n" +
                                  $"Requires character level {range.RequiredCharacterLevel} (you are level {range.CharacterLevel}) " +
                                  $"and costs {UiFormat.Number(cost)}.";
                unlockButton.text = $"Buy Shooting Range ({UiFormat.Number(cost)})";
                unlockButton.SetEnabled(levelOk && balance >= cost);
                return;
            }

            FacilityOverview overview = RangeProjection.Summarize(facility, range.Production);
            RangeStatistics stats = range.Production.Statistics;

            incomeValue.text = $"{UiFormat.Number(overview.IncomePerSecond)}/s";
            hourlyValue.text = $"{UiFormat.Number(overview.IncomePerHour)}/h";
            lifetimeValue.text = UiFormat.Number(stats.LifetimeEarnings);
            offlineValue.text = UiFormat.Number(stats.LifetimeOfflineEarnings);
            lanesValue.text = $"{overview.Lanes} / {overview.MaxLanes}";
            robotsValue.text = $"{overview.Robots} / {overview.MaxRobots}";
            producingValue.text = $"{overview.ProducingRobots} of {overview.Robots}";
            noWeaponValue.text = overview.RobotsWithoutWeapon.ToString();
            emptyValue.text = overview.EmptyLanes.ToString();

            RangeResult laneResult = RangeProjection.PreviewBuyLane(facility, balance);
            buyLaneButton.text = laneResult == RangeResult.AtMaxCapacity ? "Lanes at maximum" : $"Buy Lane ({UiFormat.Number(facility.NextLaneCost)})";
            buyLaneButton.SetEnabled(laneResult == RangeResult.Success);
            laneNote.text = $"Lanes {overview.Lanes} / {overview.MaxLanes}. " + Reason(laneResult, true);

            RangeResult robotResult = RangeProjection.PreviewBuyRobot(facility, balance);
            buyRobotButton.text = robotResult == RangeResult.AtMaxCapacity ? "Robots at maximum" : $"Buy Robot ({UiFormat.Number(facility.NextRobotCost)})";
            buyRobotButton.SetEnabled(robotResult == RangeResult.Success);
            robotNote.text = $"Robots {overview.Robots} / {overview.MaxRobots}. " + Reason(robotResult, false);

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

        // ---------- Robot cards ----------

        private void RebuildRobots()
        {
            robotsContainer.Clear();
            ShootingRangeFacility facility = range.Facility;
            if (!facility.IsUnlocked) return;

            var laneNumbers = new Dictionary<string, int>();
            int laneIndex = 0;
            foreach (RangeLane lane in facility.Lanes) laneNumbers[lane.Id] = ++laneIndex;

            int robotIndex = 0;
            foreach (RangeRobot robot in facility.Robots)
            {
                robotIndex++;
                robotsContainer.Add(BuildRobotCard(robot, robotIndex, laneNumbers.TryGetValue(robot.LaneId, out int n) ? n : 0));
            }

            foreach (RangeLane lane in facility.Lanes)
            {
                if (facility.GetRobotOnLane(lane.Id) != null) continue;
                var empty = new VisualElement();
                empty.AddToClassList("range-robot");
                var label = new Label($"Lane {laneNumbers[lane.Id]}: empty (no robot). Buy a robot to use this lane.");
                label.AddToClassList("text");
                label.AddToClassList("text--small");
                label.AddToClassList("text--muted");
                empty.Add(label);
                robotsContainer.Add(empty);
            }
        }

        private VisualElement BuildRobotCard(RangeRobot robot, int robotNumber, int laneNumber)
        {
            double income = range.Production.GetRobotMoneyPerSecond(robot);
            TargetDefinition target = range.FindTarget(robot.TargetId);
            bool hasWeapon = robot.Weapon != null;

            var card = new VisualElement();
            card.AddToClassList("range-robot");
            card.EnableInClassList("range-robot--selected", robot.Id == selectedRobotId);
            card.EnableInClassList("range-robot--idle", !hasWeapon);

            var head = new VisualElement();
            head.AddToClassList("range-robot__head");
            head.Add(MakeLabel($"Robot {robotNumber}  -  Lane {laneNumber}", "range-robot__title"));
            var incomeLabel = MakeLabel(hasWeapon && income > 0d ? $"{UiFormat.Number(income)}/s" : "No income", "text", "text--money");
            if (!(hasWeapon && income > 0d)) incomeLabel.style.color = new StyleColor(new Color(1f, 0.39f, 0.39f));
            head.Add(incomeLabel);
            card.Add(head);

            card.Add(MakeLabel($"Standard robot  -  accuracy {UiFormat.Percent(range.Facility.Settings.RobotAccuracy)}", "text", "text--small", "text--muted"));

            if (hasWeapon)
            {
                WeaponInstance weapon = robot.Weapon;
                Label name = MakeLabel(FullName(weapon), "text");
                name.style.color = RarityColor(weapon.Rarity);
                card.Add(name);
                string locked = playerInventory != null && playerInventory.Locks.IsLocked(weapon.Id) ? "  -  Locked" : string.Empty;
                Label details = MakeLabel(
                    $"Item level {weapon.ItemLevel}  -  roll quality {UiFormat.Percent(WeaponRollQuality.Overall(weapon))}  -  " +
                    $"DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}{locked}", "text", "text--small", "text--muted");
                card.Add(details);
                tooltips.Register(details, () => RowTooltip(weapon));
            }
            else
            {
                Label none = MakeLabel("No weapon assigned - this robot produces no income.", "text", "text--small");
                none.style.color = new StyleColor(new Color(1f, 0.39f, 0.39f));
                card.Add(none);
            }

            card.Add(MakeLabel($"Target: {(target != null ? target.displayName : "unknown")}", "text", "text--small"));

            var buttons = new VisualElement();
            buttons.AddToClassList("range-robot__buttons");
            string robotId = robot.Id;

            Button assign = MakeButton(hasWeapon ? "Change Weapon" : "Assign Weapon", () => OpenPicker(robotId, Mode.Weapon));
            assign.AddToClassList("button--small");
            buttons.Add(assign);

            if (hasWeapon)
            {
                Button unassign = MakeButton("Unassign", () =>
                {
                    Report(range.TryUnassignWeapon(robotId), "Weapon returned to your inventory.");
                });
                unassign.AddToClassList("button--small");
                buttons.Add(unassign);
            }

            Button targetButton = MakeButton("Select Target", () => OpenPicker(robotId, Mode.Target));
            targetButton.AddToClassList("button--small");
            buttons.Add(targetButton);

            card.Add(buttons);
            return card;
        }

        private void OpenPicker(string robotId, Mode newMode)
        {
            bool same = selectedRobotId == robotId && mode == newMode;
            selectedRobotId = same ? null : robotId; // clicking the same button again closes it
            mode = same ? Mode.None : newMode;
            pickerScroll = Vector2.zero;
            message = null;
            dirty = true;
        }

        // ---------- Weapon picker and target selector ----------

        private void RebuildDetail()
        {
            if (pickerList != null) pickerScroll = pickerList.scrollOffset;
            pickerList = null;
            liveUnlockButtons.Clear();
            detailRoot.Clear();

            RangeRobot robot = selectedRobotId != null ? range.Facility.FindRobot(selectedRobotId) : null;
            if (robot == null || mode == Mode.None)
            {
                detailRoot.style.display = DisplayStyle.None;
                return;
            }

            detailRoot.style.display = DisplayStyle.Flex;
            if (mode == Mode.Weapon) BuildWeaponPicker(robot);
            else BuildTargetSelector(robot);

            if (pickerList != null)
            {
                Vector2 offset = pickerScroll;
                pickerList.schedule.Execute(() => pickerList.scrollOffset = offset);
            }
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

        private void AddCloseButton(VisualElement parent)
        {
            Button close = MakeButton("Close", () => { mode = Mode.None; selectedRobotId = null; dirty = true; });
            close.AddToClassList("button--small");
            parent.Add(close);
        }

        private void BuildWeaponPicker(RangeRobot robot)
        {
            ShootingRangeFacility facility = range.Facility;
            double accuracy = facility.Settings.RobotAccuracy;
            TargetDefinition target = range.FindTarget(robot.TargetId);
            double currentIncome = range.Production.GetRobotMoneyPerSecond(robot);
            bool replacing = robot.Weapon != null;

            detailRoot.Add(MakeLabel($"{(replacing ? "Change" : "Assign")} weapon - Robot {RobotNumber(robot)}", "card-title", "card-title--small"));
            detailRoot.Add(MakeLabel(
                $"Projected income uses this robot's target ({(target != null ? target.displayName : "none")}) and {UiFormat.Percent(accuracy)} accuracy. " +
                (replacing ? $"Current income: {UiFormat.Number(currentIncome)}/s. " : "This robot has no weapon yet. ") +
                "Character training does not apply to robots.", "text", "text--small", "text--muted", "training-note"));

            // Sort chips
            var bar = new VisualElement();
            bar.AddToClassList("sort-bar");
            for (int i = 0; i < sortChoices.Length; i++)
            {
                int index = i;
                Button chip = MakeButton(sortChoices[i].Label, () => { sortIndex = index; pickerScroll = Vector2.zero; dirty = true; });
                chip.AddToClassList("chip");
                chip.EnableInClassList("chip--active", i == sortIndex);
                bar.Add(chip);
            }
            detailRoot.Add(bar);

            // Candidates: inventory only (assigned weapons are not in the inventory), never the equipped weapon.
            string equippedId = playerEquipment != null && playerEquipment.Slots != null && playerEquipment.Slots.PrimaryWeapon != null
                ? playerEquipment.Slots.PrimaryWeapon.Id
                : null;
            List<WeaponInstance> candidates = RangeProjection.AssignableWeapons(
                playerInventory != null ? playerInventory.Inventory.Items : null, equippedId,
                id => facility.FindRobotWithWeapon(id) != null);

            SortChoice choice = sortChoices[sortIndex];
            List<WeaponOption> options = RangeProjection.RankWeapons(candidates, accuracy, target, choice.Key, true,
                trading != null ? (System.Func<WeaponInstance, double>)trading.GetSellValue : null);

            pickerList = new ScrollView();
            pickerList.AddToClassList("range-list-scroll");

            if (options.Count == 0)
            {
                pickerList.Add(MakeLabel("No weapon is available. Weapons that are equipped or already on a robot cannot be chosen.", "text", "text--small", "text--muted"));
            }

            foreach (WeaponOption option in options)
            {
                WeaponInstance weapon = option.Weapon;
                bool isLocked = playerInventory != null && playerInventory.Locks.IsLocked(weapon.Id);
                string subtitle = $"Item level {weapon.ItemLevel}  -  roll {UiFormat.Percent(WeaponRollQuality.Overall(weapon))}  -  " +
                                  $"DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}{(isLocked ? "  -  Locked" : string.Empty)}";

                string incomeText = $"{UiFormat.Number(option.Income)}/s";
                if (replacing) incomeText += "  " + ChangeText(RangeProjection.Compare(currentIncome, option.Income));

                string weaponId = weapon.Id, robotId = robot.Id;
                VisualElement row = WeaponListRow.Create(FullName(weapon), subtitle, incomeText, RarityColor(weapon.Rarity), false);
                row.RegisterCallback<ClickEvent>(_ => Report(range.TryAssignWeapon(robotId, weaponId),
                    replacing ? "Weapon replaced. The old weapon is back in your inventory." : "Weapon assigned."));
                tooltips.Register(row, () => RowTooltip(weapon));
                pickerList.Add(row);
            }

            detailRoot.Add(pickerList);
            AddCloseButton(detailRoot);
        }

        private static string ChangeText(IncomeChange change)
        {
            string sign = change.Difference > 0d ? "+" : (change.Difference < 0d ? "-" : string.Empty);
            string amount = $"{sign}{UiFormat.Number(System.Math.Abs(change.Difference))}/s";
            if (!change.HasPercent) return $"({amount}, new income)";
            string percent = $"{(change.Percent > 0d ? "+" : (change.Percent < 0d ? "-" : string.Empty))}{System.Math.Abs(change.Percent):0.#}%";
            return $"({amount}, {percent})";
        }

        private void BuildTargetSelector(RangeRobot robot)
        {
            ShootingRangeFacility facility = range.Facility;
            double accuracy = facility.Settings.RobotAccuracy;
            TargetCatalog catalog = range.Targets;
            double balance = playerWallet.Wallet.Balance;

            detailRoot.Add(MakeLabel($"Select target - Robot {RobotNumber(robot)}", "card-title", "card-title--small"));
            detailRoot.Add(MakeLabel(
                robot.Weapon != null
                    ? $"Projected income with {FullName(robot.Weapon)} at {UiFormat.Percent(accuracy)} accuracy. The best unlocked target is marked. Nothing changes until you click."
                    : "This robot has no weapon, so no income can be projected yet. You can still choose its target.",
                "text", "text--small", "text--muted", "training-note"));

            pickerList = new ScrollView();
            pickerList.AddToClassList("range-list-scroll");

            List<TargetOption> options = RangeProjection.EvaluateTargets(
                catalog != null ? catalog.targets : null, robot.Weapon, accuracy, facility.IsTargetUnlocked);

            if (options.Count == 0) pickerList.Add(MakeLabel("No targets are configured (assign a Target Catalog).", "text", "text--small", "text--muted"));

            string robotId = robot.Id;
            foreach (TargetOption option in options)
            {
                TargetDefinition target = option.Target;
                bool current = robot.TargetId == target.id;

                var row = new VisualElement();
                row.AddToClassList("weapon-row");
                row.EnableInClassList("weapon-row--selected", current);
                row.EnableInClassList("range-row-best", option.IsBest);

                var info = new VisualElement { pickingMode = PickingMode.Ignore };
                info.AddToClassList("weapon-row__info");
                string tags = (current ? "  (current)" : string.Empty) + (option.IsBest ? "  - best for this weapon" : string.Empty);
                Label title = MakeLabel(target.displayName + tags, "weapon-row__name");
                title.pickingMode = PickingMode.Ignore;
                if (option.IsBest) title.AddToClassList("range-tag");
                info.Add(title);
                Label subtitle = MakeLabel(
                    $"Health {UiFormat.Number(target.health)}  -  armor {UiFormat.Number(target.armor)}  -  reward {UiFormat.Number(target.reward)}  -  respawn {UiFormat.Number(target.respawnSeconds)}s",
                    "weapon-row__subtitle");
                subtitle.pickingMode = PickingMode.Ignore;
                info.Add(subtitle);
                row.Add(info);

                var right = new VisualElement();
                right.style.alignItems = Align.FlexEnd;
                string incomeText = robot.Weapon == null ? "-" : (option.Income > 0d ? $"{UiFormat.Number(option.Income)}/s" : "0/s");
                Label income = MakeLabel(incomeText, "weapon-row__quality");
                income.pickingMode = PickingMode.Ignore;
                right.Add(income);

                if (option.Unlocked)
                {
                    string targetId = target.id;
                    row.RegisterCallback<ClickEvent>(_ => Report(range.TrySelectTarget(robotId, targetId), "Target selected."));
                }
                else
                {
                    string targetId = target.id;
                    double cost = target.unlockCost;
                    Button unlock = MakeButton($"Unlock ({UiFormat.Number(cost)})", () => Report(range.TryUnlockTarget(targetId), "Target unlocked."));
                    unlock.AddToClassList("button--small");
                    unlock.SetEnabled(balance >= cost);
                    liveUnlockButtons.Add(new KeyValuePair<Button, double>(unlock, cost));
                    right.Add(unlock);
                    row.tooltip = string.Empty;
                }
                row.Add(right);
                pickerList.Add(row);
            }

            detailRoot.Add(pickerList);
            AddCloseButton(detailRoot);
        }

        // ---------- Helpers ----------

        private static Label MakeLabel(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (string c in classes) label.AddToClassList(c);
            return label;
        }

        private static Button MakeButton(string text, System.Action onClick)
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
