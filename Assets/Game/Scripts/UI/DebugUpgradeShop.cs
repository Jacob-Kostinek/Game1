using InfinityForge.Economy;
using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.UI
{
    /// <summary>
    /// TEMPORARY: a plain panel for buying character upgrades. Press B to open or close it.
    /// The player can still move while it is open; the weapon does not fire while the mouse is over the panel.
    /// Will be replaced by the real interface (UI Toolkit) in the interface phase.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacterUpgrades))]
    [RequireComponent(typeof(PlayerWallet))]
    public class DebugUpgradeShop : MonoBehaviour
    {
        private PlayerCharacterUpgrades upgrades;
        private PlayerWallet playerWallet;
        private bool open;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle title;

        private void Awake()
        {
            upgrades = GetComponent<PlayerCharacterUpgrades>();
            playerWallet = GetComponent<PlayerWallet>();
        }

        private static Rect PanelRect => new Rect(Screen.width - 520, 20, 500, Screen.height - 40);

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.bKey.wasPressedThisFrame) open = !open;

            UiPointer.IsOverUi = open && IsMouseOverPanel();
        }

        private void OnDisable()
        {
            open = false;
            UiPointer.IsOverUi = false;
        }

        private static bool IsMouseOverPanel()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;

            Vector2 position = mouse.position.ReadValue();
            // The input system measures from the bottom-left; the GUI measures from the top-left.
            Vector2 guiPosition = new Vector2(position.x, Screen.height - position.y);
            return PanelRect.Contains(guiPosition);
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
            GUILayout.BeginArea(PanelRect, GUI.skin.box);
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
