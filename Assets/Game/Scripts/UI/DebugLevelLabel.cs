using InfinityForge.Progression;
using InfinityForge.Utilities;
using UnityEngine;

namespace InfinityForge.UI
{
    /// <summary>TEMPORARY: shows level and XP under the money label with Unity's immediate-mode GUI.</summary>
    [RequireComponent(typeof(PlayerCharacterLevel))]
    public class DebugLevelLabel : MonoBehaviour
    {
        private PlayerCharacterLevel playerLevel;
        private GUIStyle style;

        private void Awake() => playerLevel = GetComponent<PlayerCharacterLevel>();

        private void OnGUI()
        {
            CharacterLevel level = playerLevel.Level;
            if (level == null) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
                style.normal.textColor = new Color(0.5f, 0.9f, 1f);
            }

            string progress = level.IsMaxLevel
                ? "MAX"
                : $"{NumberFormatter.Format(level.XpIntoLevel)} / {NumberFormatter.Format(level.XpForNextLevel)} XP";
            GUI.Label(new Rect(20, 110, 700, 50), $"Level {level.Level}   {progress}", style);
        }
    }
}
