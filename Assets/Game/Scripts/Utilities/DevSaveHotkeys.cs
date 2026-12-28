#if UNITY_EDITOR || DEBUG
using InfinityForge.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL: F5 saves now, plain F9 (no modifier keys) deletes the save files (and switches saving off until restart).
    /// Put it on an object tagged "EditorOnly" so it is removed from builds.
    /// </summary>
    public class DevSaveHotkeys : MonoBehaviour
    {
        private GameSaveController controller;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool save = keyboard.f5Key.wasPressedThisFrame;
            // Plain F9 only: Shift/Ctrl/Alt + F9 belong to the robot weapon dev shortcuts and must never delete the save.
            bool modifier = keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed;
            bool delete = keyboard.f9Key.wasPressedThisFrame && !modifier;
            if (!save && !delete) return;

            if (controller == null) controller = FindAnyObjectByType<GameSaveController>();
            if (controller == null) return;

            if (save)
            {
                SaveActionResult result = controller.SaveNow();
                if (result.Success) Debug.Log("Dev: saved.");
                else Debug.LogWarning($"Dev: save did not happen. {result.Message}");
            }
            if (delete) controller.DeleteSaveAndSuppress();
        }
    }
}
#endif
