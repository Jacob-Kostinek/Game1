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
        private bool warnedMissingPlayer;

        // UI elements
        private StatBarView healthBar;
        private StatBarView xpBar;
        private Label moneyText;
        private Label weaponText;
        private Label respawnText;

        // Gameplay sources (read only)
        private Damageable playerHealth;
        private PlayerWallet wallet;
        private PlayerCharacterLevel playerLevel;
        private PlayerEquipment equipment;
        private PlayerDeathHandler death;

        // Last shown values, so the screen only changes when something changed
        private double shownHealth = -1d, shownMaxHealth = -1d, shownMoney = double.NaN;
        private int shownLevel = -1;
        private long shownXp = -1, shownXpNeeded = -1;
        private WeaponInstance shownWeapon;
        private bool weaponShown;
        private int shownRespawnSeconds = -1;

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
            weaponText = root.Q<Label>("weapon-text");
            respawnText = root.Q<Label>("respawn-text");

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
        }

        private void Update()
        {
            if (!built) return;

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
            UpdateWeapon();
            UpdateRespawn();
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

            if (level.IsMaxLevel)
            {
                xpBar.Set(1f, $"Level {level.Level}  MAX");
                return;
            }

            float fraction = level.XpForNextLevel > 0L ? (float)((double)level.XpIntoLevel / level.XpForNextLevel) : 0f;
            xpBar.Set(fraction,
                $"Level {level.Level}   {NumberFormatter.Format(level.XpIntoLevel)} / {NumberFormatter.Format(level.XpForNextLevel)} XP");
        }

        private void UpdateMoney()
        {
            if (wallet == null) return;

            double balance = wallet.Wallet.Balance;
            if (balance == shownMoney) return;

            shownMoney = balance;
            moneyText.text = $"Money  {NumberFormatter.Format(balance)}";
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
                weaponText.text = "No weapon";
                weaponText.style.color = StyleKeyword.Null;
                return;
            }

            RarityTier tier = equipment.Catalog != null ? equipment.Catalog.FindTier(weapon.Rarity) : null;
            string rarityName = tier != null ? tier.displayName : weapon.Rarity.ToString();
            weaponText.text = $"{rarityName} {equipment.Definition.displayName}   Lv {weapon.ItemLevel}";
            if (tier != null) weaponText.style.color = tier.color;
            else weaponText.style.color = StyleKeyword.Null;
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
            respawnText.text = $"Respawning in {seconds}";
            respawnText.style.display = DisplayStyle.Flex;
        }
    }
}
