using InfinityForge.Combat;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>
    /// TEMPORARY: draws the player's health in the top-left corner with Unity's immediate-mode GUI.
    /// Will be replaced by the real HUD (UI Toolkit) in the interface phase.
    /// </summary>
    [RequireComponent(typeof(Damageable))]
    public class DebugHealthLabel : MonoBehaviour
    {
        private Damageable damageable;
        private GUIStyle style;

        private void Awake() => damageable = GetComponent<Damageable>();

        private void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                style.normal.textColor = Color.white;
            }

            Health h = damageable.Health;
            GUI.Label(new Rect(20, 20, 500, 50), $"Health: {h.Current:0} / {h.Max:0}", style);
        }
    }
}
