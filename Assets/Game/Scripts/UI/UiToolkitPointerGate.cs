using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Put next to a UIDocument. While the mouse is over a clickable element of that document it tells
    /// gameplay (UiPointer) so clicking the interface never also fires the weapon. Display-only elements
    /// (picking mode Ignore, like the whole HUD) do not count.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class UiToolkitPointerGate : MonoBehaviour
    {
        private UIDocument document;

        private void Awake() => document = GetComponent<UIDocument>();

        private void Update()
        {
            VisualElement root = document.rootVisualElement;
            Mouse mouse = Mouse.current;
            if (root == null || root.panel == null || mouse == null) return;

            Vector2 screen = mouse.position.ReadValue();
            Vector2 flipped = new Vector2(screen.x, Screen.height - screen.y); // input is bottom-up, UI is top-down
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel, flipped);

            VisualElement picked = root.panel.Pick(panelPosition);
            if (picked != null && picked != root.panel.visualTree) UiPointer.ReportOver();
        }
    }
}
