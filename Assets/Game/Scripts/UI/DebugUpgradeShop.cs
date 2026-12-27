using InfinityForge.Economy;
using InfinityForge.Player;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// TEMPORARY: a plain panel for buying character upgrades. Press B to open or close it.
    /// While open it blocks player movement and shooting so clicks do not fire the weapon.
    /// Will be replaced by the real interface (UI Toolkit) in the interface phase.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacterUpgrades))]
    [RequireComponent(typeof(PlayerWallet))]
    [RequireComponent(typeof(PlayerController))]
    public class DebugUpgradeShop : MonoBehaviour
    {
        private PlayerCharacterUpgrades upgrades;
        private PlayerWallet playerWallet;
        private PlayerController player;
        private bool open;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle title;

        private void Awake()
        {
            upgrades = GetComponent<PlayerCharacterUpgrades>();
            playerWallet = GetComponent<PlayerWallet>();
            player = GetComponent<PlayerController>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.bKey.wasPressedThisFrame) SetOpen(!open);
        }

        private void OnDisable() => SetOpen(false);

        private void SetOpen(bool value)
        {
            if (open == value || player == null) return;
            open = value;
            if (open) player.BlockInput();
            else player.UnblockInput();
        }

        private void OnGUI()
        {
            if (!open) return;

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
                title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            }

            Wallet wallet = playerWallet.Wallet;
            GUILayout.BeginArea(new Rect(Screen.width - 520, 20, 500, Screen.height - 40), GUI.skin.box);
            GUILayout.Label("Character Training", title);
            GUILayout.Label($"Money: {NumberFormatter.Format(wallet.Balance)}", label);
            GUILayout.Space(10);

            foreach (CharacterUpgradeDefinition upgrade in upgrades.Definitions)
            {
                if (upgrade == null) continue;

                int level = upgrades.State.GetLevel(upgrade);
                double totalBonusPercent = upgrade.bonusPerLevel * level * 100d;
                double perLevelPercent = upgrade.bonusPerLevel * 100d;

                GUILayout.Label($"{upgrade.displayName}  -  Level {level}  (+{totalBonusPercent:0.##}%)", label);

                if (upgrades.State.IsMaxed(upgrade))
                {
                    GUILayout.Label("Maxed", label);
                }
                else
                {
                    double cost = upgrades.State.NextCost(upgrade);
                    GUI.enabled = upgrades.State.CanPurchase(upgrade, wallet);
                    if (GUILayout.Button($"Buy: +{perLevelPercent:0.##}% for {NumberFormatter.Format(cost)}", button))
                    {
                        upgrades.State.TryPurchase(upgrade, wallet);
                    }
                    GUI.enabled = true;
                }
                GUILayout.Space(10);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label("Press B to close.", label);
            GUILayout.EndArea();
        }
    }
}
