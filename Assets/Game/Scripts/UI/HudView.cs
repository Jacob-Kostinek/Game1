using InfinityForge.Automation;
using InfinityForge.Combat;
using InfinityForge.Economy;
using InfinityForge.Inventory;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The combat HUD (UI Toolkit). Presentation only: it reads the player's health, money, level, equipped
    /// weapon and respawn state every frame and updates the screen when a value changed. It never changes
    /// gameplay. Layout is in Hud.uxml, look in Theme.uss. Numbers use NumberFormatter so they stay
    /// readable when the economy reaches huge values.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class HudView : MonoBehaviour
    {
        [Tooltip("The shared theme stylesheet (Theme.uss).")]
        [SerializeField] private StyleSheet theme;

        private UIDocument document;
        private bool built;
        private NavigationController navigation;
        private VisualElement hudRoot;
        private bool hudHidden;
        private bool warnedMissingPlayer;

        // UI elements
        private StatBarView healthBar;
        private StatBarView xpBar;
        private Label moneyText;
        private Label incomeText;
        private Label weaponText;
        private Label respawnText;
        private Label levelValue, weaponStats;
        private VisualElement weaponCard;
        private bool shownCollapsed;

        // Gameplay sources (read only)
        private Damageable playerHealth;
        private PlayerWallet wallet;
        private PlayerCharacterLevel playerLevel;
        private PlayerEquipment equipment;
        private PlayerDeathHandler death;
        private IPassiveIncomeSource[] incomeSources = new IPassiveIncomeSource[0];

        // Last shown values, so the screen only changes when something changed
        private double shownHealth = -1d, shownMaxHealth = -1d, shownMoney = double.NaN;
        private int shownLevel = -1;
        private long shownXp = -1, shownXpNeeded = -1;
        private WeaponInstance shownWeapon;
        private bool weaponShown;
        private int shownRespawnSeconds = -1;
        private double shownIncome = double.NaN;
        private bool incomeVisible;

        private void Awake() => document = GetComponent<UIDocument>();

        private void Start()
        {
            BuildUi();
            BindPlayer();
        }

        private void BuildUi()
        {
            VisualElement root = document.rootVisualElement;
            UiToolkitSetup.ApplyTheme(root, theme);

            healthBar = new StatBarView(root.Q("health-bar"));
            xpBar = new StatBarView(root.Q("xp-bar"));
            moneyText = root.Q<Label>("money-text");
            incomeText = root.Q<Label>("income-text"); // optional: older layouts have none
            weaponText = root.Q<Label>("weapon-text");
            respawnText = root.Q<Label>("respawn-text");
            levelValue = root.Q<Label>("level-value");
            weaponStats = root.Q<Label>("weapon-stats");
            weaponCard = root.Q("hud-weapon");
            hudRoot = root.Q("hud-root");
            InfinityForge.Extended.ExtendedHud.Attach(root);   // Phase 10: active-weapon indicator and challenge tracker

            VisualElement moneyRow = root.Q("money-row");
            if (moneyRow != null) moneyRow.Insert(0, UiIcons.Create("coin", 28f, new Color(0.957f, 0.773f, 0.259f), new Color(0.957f, 0.773f, 0.259f)));

            respawnText.style.display = DisplayStyle.None;
            UiToolkitSetup.MakeNonInteractive(root); // the HUD never blocks the mouse
            built = true;
        }

        private void BindPlayer()
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;

            playerHealth = player.GetComponent<Damageable>();
            wallet = player.GetComponent<PlayerWallet>();
            playerLevel = player.GetComponent<PlayerCharacterLevel>();
            equipment = player.GetComponent<PlayerEquipment>();
            death = player.GetComponent<PlayerDeathHandler>();
            incomeSources = player.GetComponents<IPassiveIncomeSource>(); // the shooting range now, other facilities later
        }

        private void Update()
        {
            if (!built) return;

            UpdateVisibility();

            if (playerHealth == null)
            {
                BindPlayer();
                if (playerHealth == null)
                {
                    if (!warnedMissingPlayer) Debug.LogWarning("HudView: no player found yet.", this);
                    warnedMissingPlayer = true;
                    return;
                }
            }

            UpdateHealth();
            UpdateLevel();
            UpdateMoney();
            UpdateIncome();
            UpdateWeapon();
            UpdateRespawn();
        }

        /// <summary>
        /// The combat HUD (health, money, weapon) is hidden while a management page that pauses combat is open, so it
        /// can never show through or overlap the page. Pages show what they need themselves (the range page shows money).
        /// </summary>
        private void UpdateVisibility()
        {
            if (hudRoot == null) return;
            if (navigation == null) navigation = FindAnyObjectByType<NavigationController>();

            // Corner groups sit to the right of the sidebar, so they follow whether it is expanded or collapsed.
            bool collapsed = navigation != null && navigation.State.SidebarCollapsed;
            if (collapsed != shownCollapsed)
            {
                shownCollapsed = collapsed;
                hudRoot.EnableInClassList("hud-root--collapsed", collapsed);
            }
            ApplySafeInset();

            bool hide = navigation != null && navigation.State.CurrentPageStopsCombat;
            if (hide == hudHidden) return;
            hudHidden = hide;
            hudRoot.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private VisualElement sidebarRef, stackRef, topLeftRef; private float shownInset = -1f;

        /// <summary>
        /// Phase 11: the left edge of the corner groups comes from the sidebar's MEASURED right edge (plus a margin), not from hard-coded pixel offsets, so it is correct at
        /// every scale, density and sidebar state. The class based offsets remain only as the fallback until the sidebar has been laid out.
        /// </summary>
        private void ApplySafeInset()
        {
            if (hudRoot == null || hudRoot.panel == null) return;
            if (sidebarRef == null) sidebarRef = hudRoot.panel.visualTree.Q("sidebar");
            if (stackRef == null) stackRef = hudRoot.Q("hud-bl-stack");
            if (topLeftRef == null) topLeftRef = hudRoot.Q("hud-top-left");
            if (sidebarRef == null) return;
            Rect b = sidebarRef.worldBound;
            if (float.IsNaN(b.xMax) || b.width <= 1f) return;
            float inset = Mathf.Max(0f, b.xMax - hudRoot.worldBound.xMin) + 16f;
            if (Mathf.Abs(inset - shownInset) < 0.5f) return;
            shownInset = inset;
            if (stackRef != null) stackRef.style.left = inset;
            if (topLeftRef != null) topLeftRef.style.left = inset;
        }

        private void UpdateHealth()
        {
            Health health = playerHealth.Health;
            if (health.Current == shownHealth && health.Max == shownMaxHealth) return; // display cache only

            shownHealth = health.Current;
            shownMaxHealth = health.Max;
            healthBar.Set((float)(health.Current / health.Max),
                $"{NumberFormatter.Format(health.Current)} / {NumberFormatter.Format(health.Max)}");
        }

        private void UpdateLevel()
        {
            CharacterLevel level = playerLevel != null ? playerLevel.Level : null;
            if (level == null) return;
            if (level.Level == shownLevel && level.XpIntoLevel == shownXp && level.XpForNextLevel == shownXpNeeded) return;

            shownLevel = level.Level;
            shownXp = level.XpIntoLevel;
            shownXpNeeded = level.XpForNextLevel;

            if (levelValue != null) levelValue.text = level.Level.ToString();
            if (level.IsMaxLevel)
            {
                xpBar.Set(1f, "MAX LEVEL");
                return;
            }

            float fraction = level.XpForNextLevel > 0L ? (float)((double)level.XpIntoLevel / level.XpForNextLevel) : 0f;
            xpBar.Set(fraction,
                $"{NumberFormatter.Format(level.XpIntoLevel)} / {NumberFormatter.Format(level.XpForNextLevel)} XP");
        }

        private void UpdateMoney()
        {
            if (wallet == null) return;

            double balance = wallet.Wallet.Balance;
            if (balance == shownMoney) return;

            shownMoney = balance;
            moneyText.text = NumberFormatter.Format(balance);
        }

        /// <summary>
        /// "Passive income  +2.45/s": the combined income of every automation facility that has been bought. Hidden until
        /// one has. Display only; the income itself is paid by RangeProduction.
        /// </summary>
        private void UpdateIncome()
        {
            if (incomeText == null) return;

            bool anyActive = false;
            double total = 0d;
            foreach (IPassiveIncomeSource source in incomeSources)
            {
                if (source == null || !source.IsIncomeActive) continue;
                anyActive = true;
                total += source.IncomeMoneyPerSecond;
            }

            if (anyActive != incomeVisible)
            {
                incomeVisible = anyActive;
                incomeText.style.display = anyActive ? DisplayStyle.Flex : DisplayStyle.None; // inline style beats the stylesheet
                shownIncome = double.NaN;
            }
            if (!anyActive || total == shownIncome) return;

            shownIncome = total;
            incomeText.text = $"Passive income  +{UiFormat.Number(total)}/s";
        }

        private void UpdateWeapon()
        {
            if (equipment == null) return;

            WeaponInstance weapon = equipment.HasWeapon ? equipment.Weapon : null;
            if (weaponShown && weapon == shownWeapon) return;

            weaponShown = true;
            shownWeapon = weapon;

            if (weapon == null)
            {
                weaponText.text = "No weapon equipped";
                weaponStats.text = string.Empty;
                weaponText.style.color = StyleKeyword.Null;
                weaponCard.style.borderLeftColor = StyleKeyword.Null;
                return;
            }

            RarityTier tier = equipment.Catalog != null ? equipment.Catalog.FindTier(weapon.Rarity) : null;
            string rarityName = tier != null ? tier.displayName : weapon.Rarity.ToString();
            weaponText.text = $"{rarityName} {equipment.Definition.displayName}";
            weaponStats.text = $"Level {weapon.ItemLevel}   Base DPS {UiFormat.Number(weapon.Damage * weapon.ShotsPerSecond)}";
            Color tint = tier != null ? UiColors.Readable(tier.color) : Color.white;
            weaponText.style.color = tint;
            weaponCard.style.borderLeftColor = tint;
        }

        private void UpdateRespawn()
        {
            if (death == null) return;

            if (!death.IsRespawning)
            {
                if (shownRespawnSeconds != -1)
                {
                    shownRespawnSeconds = -1;
                    respawnText.style.display = DisplayStyle.None;
                }
                return;
            }

            int seconds = Mathf.CeilToInt(death.RemainingSeconds);
            if (seconds == shownRespawnSeconds) return;

            shownRespawnSeconds = seconds;
            respawnText.text = $"You were defeated\nRespawning in {seconds}";
            respawnText.style.display = DisplayStyle.Flex;
        }
    }
}
