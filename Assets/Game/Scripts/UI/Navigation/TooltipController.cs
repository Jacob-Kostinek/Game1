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
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class TooltipController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float showDelaySeconds = 0.35f;

        /// <summary>The active tooltip service, so reusable components can register tooltips without a reference (V3). May be null.</summary>
        public static TooltipController Current { get; private set; }

        private UIDocument document;
        private Label tooltip;
        private IVisualElementScheduledItem pendingShow;

        private void Awake() => Current = this;

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private bool EnsureBuilt()
        {
            if (tooltip != null) return true;

            if (document == null) document = GetComponent<UIDocument>();
            tooltip = document.rootVisualElement?.Q<Label>("tooltip");
            if (tooltip == null) return false;

            tooltip.pickingMode = PickingMode.Ignore;
            tooltip.enableRichText = true; // tooltips may use <color=#4ADE80>..</color> to show better / worse values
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
            target.RegisterCallback<WheelEvent>(_ => Hide());                                       // scrolling moves the content under a still pointer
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
                tooltip.RegisterCallbackOnce<GeometryChangedEvent>(_ => Place(position)); // re-place once its real size is known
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

            // Keep it fully on screen once its size is known: shift left when it would run off the right edge,
            // and flip above the pointer when it would run off the bottom edge.
            float parentWidth = tooltip.parent.resolvedStyle.width;
            float parentHeight = tooltip.parent.resolvedStyle.height;
            float width = tooltip.resolvedStyle.width;
            float height = tooltip.resolvedStyle.height;
            if (!float.IsNaN(width) && !float.IsNaN(parentWidth) && left + width > parentWidth - 8f)
                left = Mathf.Max(8f, parentWidth - width - 8f);
            if (!float.IsNaN(height) && !float.IsNaN(parentHeight) && top + height > parentHeight - 8f)
            {
                top = local.y - height - 14f;                                   // flip above the pointer
                if (top < 8f)                                                    // too tall for either side: sit beside the pointer, clamped on screen, never over it
                {
                    top = Mathf.Clamp(local.y - height * 0.5f, 8f, Mathf.Max(8f, parentHeight - height - 8f));
                    float leftSide = local.x - width - 18f;
                    if (!float.IsNaN(width) && left < local.x + 18f + 0.5f && leftSide >= 8f && left + width > local.x - 4f) left = leftSide;
                }
            }

            tooltip.style.left = left;
            tooltip.style.top = top;
        }
    }
}
