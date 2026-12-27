using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Reusable tooltip for any UI Toolkit element: tooltips.Register(element, () => "text").
    /// Shows after a short delay while the pointer rests on the element. An empty text shows nothing.
    /// Needs a Label named "tooltip" (class "tooltip") in this object's UI document.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class TooltipController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float showDelaySeconds = 0.35f;

        private UIDocument document;
        private Label tooltip;
        private IVisualElementScheduledItem pendingShow;

        private bool EnsureBuilt()
        {
            if (tooltip != null) return true;

            if (document == null) document = GetComponent<UIDocument>();
            tooltip = document.rootVisualElement?.Q<Label>("tooltip");
            if (tooltip == null) return false;

            tooltip.pickingMode = PickingMode.Ignore;
            return true;
        }

        public void Register(VisualElement target, Func<string> getText)
        {
            if (!EnsureBuilt())
            {
                Debug.LogWarning("TooltipController: the UI document has no Label named 'tooltip'.", this);
                return;
            }

            target.RegisterCallback<PointerEnterEvent>(evt => Begin(getText, evt.position));
            target.RegisterCallback<PointerMoveEvent>(evt => { if (IsShown) Place(evt.position); });
            target.RegisterCallback<PointerLeaveEvent>(_ => Hide());
            target.RegisterCallback<PointerDownEvent>(_ => Hide());
        }

        private bool IsShown => tooltip.style.display == DisplayStyle.Flex;

        private void Begin(Func<string> getText, Vector2 position)
        {
            pendingShow?.Pause();
            pendingShow = tooltip.schedule.Execute(() =>
            {
                string text = getText();
                if (string.IsNullOrEmpty(text)) return;

                tooltip.text = text;
                tooltip.style.display = DisplayStyle.Flex;
                Place(position);
            }).StartingIn((long)(showDelaySeconds * 1000f));
        }

        private void Hide()
        {
            pendingShow?.Pause();
            if (tooltip != null) tooltip.style.display = DisplayStyle.None;
        }

        private void Place(Vector2 panelPosition)
        {
            Vector2 local = tooltip.parent.WorldToLocal(panelPosition);
            float left = local.x + 18f;
            float top = local.y + 22f;

            // Keep it on screen once its size is known.
            float parentWidth = tooltip.parent.resolvedStyle.width;
            float width = tooltip.resolvedStyle.width;
            if (!float.IsNaN(width) && !float.IsNaN(parentWidth) && left + width > parentWidth - 8f)
                left = Mathf.Max(8f, parentWidth - width - 8f);

            tooltip.style.left = left;
            tooltip.style.top = top;
        }
    }
}
