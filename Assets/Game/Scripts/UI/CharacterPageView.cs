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
        private sealed class UpgradeCard
        {
            public CharacterUpgradeDefinition Definition;
            public Label Level;
            public Label Bonus;
            public Label Next;
            public Label Cost;
            public Button Buy;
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
        private readonly List<UpgradeCard> cards = new List<UpgradeCard>();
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
                var card = new UpgradeCard { Definition = definition };
                upgradeList.Add(CreateCardElement(card));
                cards.Add(card);
            }
        }

        private VisualElement CreateCardElement(UpgradeCard card)
        {
            CharacterUpgradeDefinition definition = card.Definition;

            var root = new VisualElement();
            root.AddToClassList("card");
            root.AddToClassList("upgrade-card");

            var header = new VisualElement();
            header.AddToClassList("split-row");
            var name = new Label(definition.displayName);
            name.AddToClassList("section-title");
            card.Level = new Label();
            card.Level.AddToClassList("text");
            header.Add(name);
            header.Add(card.Level);

            var description = new Label(DescriptionOf(definition));
            description.AddToClassList("text");
            description.AddToClassList("text--small");
            description.AddToClassList("text--muted");

            card.Bonus = new Label();
            card.Bonus.AddToClassList("text");
            card.Bonus.AddToClassList("text--small");
            card.Next = new Label();
            card.Next.AddToClassList("text");
            card.Next.AddToClassList("text--small");
            card.Next.AddToClassList("delta--better"); // buying is a beneficial change (shared comparison colour)

            card.Buy = new Button { focusable = false };
            card.Buy.AddToClassList("button");
            card.Buy.AddToClassList("button--primary");
            card.Buy.style.marginTop = 8;
            card.Buy.clicked += () => OnBuyClicked(card);

            card.Cost = new Label();
            card.Cost.AddToClassList("text");
            card.Cost.AddToClassList("text--small");
            card.Cost.AddToClassList("text--money"); // money is always gold

            root.Add(header);
            root.Add(description);
            root.Add(card.Bonus);
            root.Add(card.Next);
            root.Add(card.Buy);
            root.Add(card.Cost);

            tooltips.Register(card.Buy, () => "Permanent character upgrade. It applies to all of your weapons and is never lost.");
            return root;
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

        private void OnBuyClicked(UpgradeCard card)
        {
            // The existing purchase rule decides everything: cost, affordability, maximum level.
            upgrades.State.TryPurchase(card.Definition, playerWallet.Wallet);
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

            foreach (UpgradeCard card in cards)
            {
                CharacterUpgradeDefinition definition = card.Definition;
                int level = state.GetLevel(definition);
                bool maxed = state.IsMaxed(definition);

                card.Level.text = definition.maxLevel > 0 ? $"Level {level} / {definition.maxLevel}" : $"Level {level}";
                card.Bonus.text = $"Current bonus: +{UiFormat.Percent(definition.bonusPerLevel * level)} {StatName(definition.stat)}";

                if (maxed)
                {
                    card.Next.text = "Maximum level reached";
                    card.Buy.text = "Maxed";
                    card.Buy.SetEnabled(false);
                    card.Cost.text = " ";
                    continue;
                }

                double cost = state.NextCost(definition);
                bool canBuy = state.CanPurchase(definition, wallet);

                card.Next.text = $"Next level: +{UiFormat.Percent(definition.bonusPerLevel * (level + 1))} {StatName(definition.stat)}";
                card.Buy.text = $"Buy for {UiFormat.Number(cost)}";
                card.Buy.SetEnabled(canBuy);
                card.Cost.text = canBuy ? " " : $"Need {UiFormat.Number(cost - wallet.Balance)} more";
            }
        }
    }
}
