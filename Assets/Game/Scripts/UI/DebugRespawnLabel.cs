using InfinityForge.Player;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>TEMPORARY: shows a centered "Respawning in N" message while the player is dead.</summary>
    [RequireComponent(typeof(PlayerDeathHandler))]
    public class DebugRespawnLabel : MonoBehaviour
    {
        private PlayerDeathHandler handler;
        private GUIStyle style;

        private void Awake() => handler = GetComponent<PlayerDeathHandler>();

        private void OnGUI()
        {
            if (!handler.IsRespawning) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 48,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                style.normal.textColor = Color.red;
            }

            int seconds = Mathf.CeilToInt(handler.RemainingSeconds);
            GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 100), $"Respawning in {seconds}", style);
        }
    }
}
