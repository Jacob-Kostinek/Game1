#if UNITY_EDITOR || DEBUG
using InfinityForge.Saving;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Utilities
{
    /// <summary>
    /// DEVELOPER TOOL: F5 saves now, F9 deletes the save files (and switches saving off until restart).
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
            bool delete = keyboard.f9Key.wasPressedThisFrame;
            if (!save && !delete) return;

            if (controller == null) controller = FindAnyObjectByType<GameSaveController>();
            if (controller == null) return;

            if (save)
            {
                controller.SaveNow();
                Debug.Log("Dev: saved.");
            }
            if (delete) controller.DeleteSaveAndSuppress();
        }
    }
}
#endif
