using System.Collections.Generic;
using System.Globalization;
using InfinityForge.Combat;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The Character page (UI Toolkit): permanent character training and character statistics.
    /// Presentation only. Purchases go through CharacterUpgrades.TryPurchase; multipliers and DPS come from
    /// the existing gameplay code (CharacterUpgrades, WeaponController), never from formulas in this class.
    /// Upgrade cards are generated from the upgrade definitions, so new upgrades appear without UI changes.
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    [RequireComponent(typeof(TooltipController))]
    public class CharacterPageView : MonoBehaviour
    {
        private sealed class CardEntry
        {
            public CharacterUpgradeDefinition Definition;
            public UpgradeCard Card;
        }

        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "character";

        private PageHost host;
        private TooltipController tooltips;

        private PlayerCharacterUpgrades upgrades;
        private PlayerWallet playerWallet;
        private PlayerCharacterLevel playerLevel;
        private PlayerEquipment equipment;
        private WeaponController weaponController;
        private Damageable damageable;

        private bool isOpen;
        private bool bound;
        private bool dirty;

        private VisualElement upgradeList;
        private readonly List<CardEntry> cards = new List<CardEntry>();
        private VisualElement pageLayout;
        private const float NarrowWidth = 1000f;
        private Label statLevel, statWeapon;
        private StatBarView xpBar;
        private Label healthValue, moneyValue, damageMultValue, fireMultValue, baseDpsValue, effectiveDpsValue;

        private string lastSignature;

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

            Subscribe();
            isOpen = true;
            lastSignature = null;
            dirty = true;
        }

        private void OnPageClosed(PageDefinition page)
        {
            if (page.id != pageId) return;
            isOpen = false;
            Unsubscribe();
        }

        private void Update()
        {
            if (!isOpen) return;

            // Money, health and XP can change while the page is open (production, regeneration later),
            // so compare a cheap signature each frame and only redraw when something changed.
            string signature = Signature();
            if (dirty || signature != lastSignature)
            {
                dirty = false;
                lastSignature = signature;
                Refresh();
            }
        }

        // ---------- Setup ----------

        private bool Bind(VisualElement root)
        {
            upgrades = FindAnyObjectByType<PlayerCharacterUpgrades>();
            if (upgrades == null)
            {
                Debug.LogWarning("CharacterPageView: no PlayerCharacterUpgrades found.", this);
                return false;
            }

            playerWallet = upgrades.GetComponent<PlayerWallet>();
            if (playerWallet == null)
            {
                Debug.LogWarning("CharacterPageView: the Player needs a Player Wallet.", this);
                return false;
            }

            playerLevel = upgrades.GetComponent<PlayerCharacterLevel>();
            equipment = upgrades.GetComponent<PlayerEquipment>();
            weaponController = upgrades.GetComponent<WeaponController>();
            damageable = upgrades.GetComponent<Damageable>();

            statLevel = root.Q<Label>("stat-level");
            statWeapon = root.Q<Label>("stat-weapon");
            xpBar = new StatBarView(root.Q("xp-bar"));
            healthValue = ValueOf(root, "row-health");
            moneyValue = ValueOf(root, "row-money");
            damageMultValue = ValueOf(root, "row-damage-mult");
            fireMultValue = ValueOf(root, "row-fire-mult");
            baseDpsValue = ValueOf(root, "row-base-dps");
            effectiveDpsValue = ValueOf(root, "row-effective-dps");
            upgradeList = root.Q("upgrade-list");
            pageLayout = root.Q(className: "character-page");
            pageLayout.RegisterCallback<GeometryChangedEvent>(evt =>
                pageLayout.EnableInClassList("character-page--narrow", evt.newRect.width > 0f && evt.newRect.width < NarrowWidth));

            tooltips.Register(root.Q("row-damage-mult"), () => "Total damage bonus from your permanent character training. Applies to every weapon you use.");
            tooltips.Register(root.Q("row-fire-mult"), () => "Total fire rate bonus from your permanent character training. Applies to every weapon you use.");
            tooltips.Register(root.Q("row-base-dps"), () => "Damage x fire rate of the weapon itself, before any character training.");
            tooltips.Register(root.Q("row-effective-dps"), () => "What the weapon actually does for you: its base stats with your character training applied.");

            BuildCards();
            bound = true;
            return true;
        }

        private static Label ValueOf(VisualElement root, string rowName)
            => root.Q(rowName).Q<Label>(className: "stat-line__value");

        private void BuildCards()
        {
            upgradeList.Clear();
            cards.Clear();

            CharacterUpgradeDefinition[] definitions = upgrades.Definitions;
            if (definitions == null) return;

            foreach (CharacterUpgradeDefinition definition in definitions)
            {
                if (definition == null) continue;
                var entry = new CardEntry { Definition = definition, Card = new UpgradeCard(definition.displayName, DescriptionOf(definition)) };
                CharacterUpgradeDefinition captured = definition;
                entry.Card.Buy += () => OnBuyClicked(captured);
                tooltips.Register(entry.Card.BuyButton, () => TrainingTooltip(captured));
                upgradeList.Add(entry.Card);
                cards.Add(entry);
            }
        }

        private string TrainingTooltip(CharacterUpgradeDefinition definition)
        {
            CharacterUpgrades state = upgrades.State;
            int level = state.GetLevel(definition);
            string text = "Permanent CHARACTER upgrade (not an equipment upgrade). It applies to every weapon you use and is never lost.\n" +
                          $"Now: +{UiFormat.Percent(definition.bonusPerLevel * level)} {StatName(definition.stat)}";
            if (!state.IsMaxed(definition))
            {
                double cost = state.NextCost(definition);
                text += $"\nNext: <color=#4ADE80>+{UiFormat.Percent(definition.bonusPerLevel * (level + 1))}</color> {StatName(definition.stat)} for {UiFormat.Number(cost)}";
                if (playerWallet.Wallet.Balance < cost) text += $"\n<color=#FB7B7B>Need {UiFormat.Number(cost - playerWallet.Wallet.Balance)} more</color>";
            }
            return text;
        }

        private static string DescriptionOf(CharacterUpgradeDefinition definition)
        {
            if (!string.IsNullOrWhiteSpace(definition.description)) return definition.description;
            return $"Permanently increases your {StatName(definition.stat)} by {UiFormat.Percent(definition.bonusPerLevel)} per level, for every weapon you use.";
        }

        private static string StatName(CharacterStat stat)
        {
            switch (stat)
            {
                case CharacterStat.Damage: return "damage";
                case CharacterStat.FireRate: return "fire rate";
                default: return stat.ToString().ToLowerInvariant();
            }
        }

        private void Subscribe()
        {
            upgrades.State.Changed += MarkDirty;
            playerWallet.Wallet.Changed += OnWalletChanged;
            if (equipment != null) equipment.Changed += MarkDirty;
        }

        private void Unsubscribe()
        {
            if (upgrades == null || upgrades.State == null) return;
            upgrades.State.Changed -= MarkDirty;
            if (playerWallet != null) playerWallet.Wallet.Changed -= OnWalletChanged;
            if (equipment != null) equipment.Changed -= MarkDirty;
        }

        private void MarkDirty() => dirty = true;
        private void OnWalletChanged(double _) => dirty = true;

        // ---------- Clicks ----------

        private void OnBuyClicked(CharacterUpgradeDefinition definition)
        {
            // The existing purchase rule decides everything: cost, affordability, maximum level.
            int before = upgrades.State.GetLevel(definition);
            upgrades.State.TryPurchase(definition, playerWallet.Wallet);
            int after = upgrades.State.GetLevel(definition);
            if (after > before)
                UiOverlay.Notify("train:" + definition.displayName, definition.displayName + " upgraded", $"Level {after}", NotificationKind.Good, NotificationPriority.Normal, "training");
            else
                UiOverlay.InsufficientFunds();
            dirty = true;
        }

        // ---------- Drawing ----------

        private string Signature()
        {
            CharacterLevel level = playerLevel != null ? playerLevel.Level : null;
            double health = damageable != null ? damageable.Health.Current : 0d;
            return $"{playerWallet.Wallet.Balance}|{(level != null ? level.TotalXp : 0)}|{health}";
        }

        private void Refresh()
        {
            RefreshStatistics();
            RefreshCards();
        }

        private void RefreshStatistics()
        {
            CharacterLevel level = playerLevel != null ? playerLevel.Level : null;
            if (level != null)
            {
                statLevel.text = $"Level {level.Level}";
                if (level.IsMaxLevel) xpBar.Set(1f, "Max level");
                else
                {
                    float fraction = level.XpForNextLevel > 0 ? (float)level.XpIntoLevel / level.XpForNextLevel : 0f;
                    xpBar.Set(fraction, $"XP {NumberFormatter.Format(level.XpIntoLevel)} / {NumberFormatter.Format(level.XpForNextLevel)}");
                }
            }

            if (damageable != null)
                healthValue.text = $"{UiFormat.Number(damageable.Health.Current)} / {UiFormat.Number(damageable.Health.Max)}";

            moneyValue.text = UiFormat.Number(playerWallet.Wallet.Balance);

            double damageMult = weaponController != null ? weaponController.DamageMultiplier : 1d;
            double fireMult = weaponController != null ? weaponController.FireRateMultiplier : 1d;
            damageMultValue.text = "x" + damageMult.ToString("0.##", CultureInfo.InvariantCulture);
            fireMultValue.text = "x" + fireMult.ToString("0.##", CultureInfo.InvariantCulture);

            bool hasWeapon = equipment != null && equipment.HasWeapon && weaponController != null;
            if (hasWeapon)
            {
                WeaponInstance weapon = equipment.Weapon;
                RarityTier tier = equipment.Catalog != null ? equipment.Catalog.FindTier(weapon.Rarity) : null;
                statWeapon.text = $"{(tier != null ? tier.displayName : weapon.Rarity.ToString())} {equipment.Definition.displayName}";
                statWeapon.style.color = tier != null ? UiColors.Readable(tier.color) : Color.white;
                baseDpsValue.text = UiFormat.Number(equipment.BaseStats.Dps);
                effectiveDpsValue.text = UiFormat.Number(weaponController.EffectiveStats.Dps);
            }
            else
            {
                statWeapon.text = "Nothing equipped";
                statWeapon.style.color = StyleKeyword.Null;
                baseDpsValue.text = "-";
                effectiveDpsValue.text = "-";
            }
        }

        private void RefreshCards()
        {
            Wallet wallet = playerWallet.Wallet;
            CharacterUpgrades state = upgrades.State;

            foreach (CardEntry entry in cards)
            {
                CharacterUpgradeDefinition definition = entry.Definition;
                int level = state.GetLevel(definition);
                bool maxed = state.IsMaxed(definition);
                string levelText = definition.maxLevel > 0 ? $"Level {level} / {definition.maxLevel}" : $"Level {level}";
                string current = $"Current bonus: +{UiFormat.Percent(definition.bonusPerLevel * level)} {StatName(definition.stat)}";

                if (maxed)
                {
                    entry.Card.Set(levelText, current, "Maximum level reached", null, false, true, null);
                    continue;
                }

                double cost = state.NextCost(definition);
                bool canBuy = state.CanPurchase(definition, wallet);
                string next = $"<color=#4ADE80>Next level: +{UiFormat.Percent(definition.bonusPerLevel * (level + 1))} {StatName(definition.stat)}</color>";
                entry.Card.Set(levelText, current, next, cost, canBuy, false, canBuy ? null : $"Need {UiFormat.Number(cost - wallet.Balance)} more");
            }
        }
    }
}
