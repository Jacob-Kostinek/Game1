#if UNITY_EDITOR || DEBUG
using InfinityForge.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>DEVELOPER TOOL: press F3 to add XP for testing. Editor and debug builds only.</summary>
    public class DevXpHotkey : MonoBehaviour
    {
        [SerializeField] private long xpPerPress = 100L;

        private PlayerCharacterLevel playerLevel;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.f3Key.wasPressedThisFrame) return;
            if (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed) return; // Ctrl+F3 opens the Phase 7 progression dev panel

            if (playerLevel == null) playerLevel = FindAnyObjectByType<PlayerCharacterLevel>();
            if (playerLevel != null && playerLevel.Level != null) playerLevel.Level.AddXp(xpPerPress);
        }
    }
}
#endif
