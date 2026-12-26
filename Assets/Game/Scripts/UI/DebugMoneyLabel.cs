using InfinityForge.Economy;
using InfinityForge.Utilities;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>TEMPORARY: draws the player's money under the health label with Unity's immediate-mode GUI.</summary>
    [RequireComponent(typeof(PlayerWallet))]
    public class DebugMoneyLabel : MonoBehaviour
    {
        private PlayerWallet playerWallet;
        private GUIStyle style;

        private void Awake() => playerWallet = GetComponent<PlayerWallet>();

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                style.normal.textColor = new Color(1f, 0.85f, 0.2f);
            }

            GUI.Label(new Rect(20, 65, 500, 50), $"Money: {NumberFormatter.Format(playerWallet.Wallet.Balance)}", style);
        }
    }
}
