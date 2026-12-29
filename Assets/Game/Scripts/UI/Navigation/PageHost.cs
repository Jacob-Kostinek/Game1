using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Shows the content of the open page next to the sidebar. A page's layout comes from its UXML; without
    /// one a placeholder is shown. Page code (inventory, character, ...) listens to PageOpened / PageClosed to
    /// fill its layout with data. Only presents the NavigationState.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(NavigationController))]
    public class PageHost : MonoBehaviour
    {
        private readonly Dictionary<string, VisualElement> pageRoots = new Dictionary<string, VisualElement>();
        private NavigationController navigation;
        private VisualElement pageArea;
        private Label title;
        private VisualElement contentContainer;
        private PageDefinition shown;

        /// <summary>Raised when a page becomes visible, with the root element of its content.</summary>
        public event Action<PageDefinition, VisualElement> PageOpened;

        /// <summary>Raised when a page is closed.</summary>
        public event Action<PageDefinition> PageClosed;

        private void Start()
        {
            navigation = GetComponent<NavigationController>();
            if (navigation.Config == null) return;

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            pageArea = root.Q("page-area");
            title = root.Q<Label>("page-title");
            contentContainer = root.Q("page-content");

            VisualElement closeButton = root.Q("page-close");
            closeButton.focusable = false;
            closeButton.RegisterCallback<ClickEvent>(_ => navigation.State.Close());

            pageArea.style.display = DisplayStyle.None;
            navigation.State.Changed += Refresh;
        }

        private void OnDestroy()
        {
            if (navigation != null) navigation.State.Changed -= Refresh;
        }

        private void Refresh()
        {
            PageDefinition current = navigation.State.CurrentPage;
            if (current == shown) return;

            if (shown != null)
            {
                PageDefinition closed = shown;
                shown = null;
                contentContainer.Clear();
                PageClosed?.Invoke(closed);
            }

            if (current == null)
            {
                pageArea.style.display = DisplayStyle.None;
                return;
            }

            shown = current;
            title.text = current.displayName;
            VisualElement content = GetOrCreateContent(current);
            contentContainer.Add(content);
            pageArea.style.display = DisplayStyle.Flex;
            PageOpened?.Invoke(current, content);
        }

        private VisualElement GetOrCreateContent(PageDefinition page)
        {
            if (pageRoots.TryGetValue(page.id, out VisualElement existing)) return existing;

            VisualElement content;
            if (page.comingSoon)
            {
                content = CreateComingSoon(page);
            }
            else if (page.content != null)
            {
                content = page.content.Instantiate();
                content.style.flexGrow = 1f; // the page layout fills the page area
            }
            else
            {
                content = new VisualElement();
                var heading = new Label(page.displayName);
                heading.AddToClassList("text");
                var note = new Label("This page is not built yet. It will be added in a later task.");
                note.AddToClassList("text");
                note.AddToClassList("text--muted");
                content.Add(heading);
                content.Add(note);
            }

            pageRoots[page.id] = content;
            return content;
        }

        /// <summary>The shared page for features that do not exist yet. It never suggests the player can unlock it.</summary>
        private static VisualElement CreateComingSoon(PageDefinition page)
        {
            var content = new VisualElement();
            content.AddToClassList("coming-soon");
            if (UiIcons.Has(page.id)) content.Add(UiIcons.Create(page.id, 48f, new Color(0.66f, 0.71f, 0.79f), new Color(0.376f, 0.647f, 0.98f)));

            var heading = new Label(page.displayName);
            heading.AddToClassList("card-title");

            var badge = new Label("Coming Soon");
            badge.AddToClassList("coming-soon__badge");

            var text = new Label(string.IsNullOrWhiteSpace(page.comingSoonText)
                ? "This feature is planned for a future update."
                : page.comingSoonText);
            text.AddToClassList("text");
            text.AddToClassList("text--muted");

            var note = new Label("It is not available yet, and there is nothing to unlock for it right now.");
            note.AddToClassList("text");
            note.AddToClassList("text--small");
            note.AddToClassList("text--muted");

            content.Add(heading);
            content.Add(badge);
            content.Add(text);
            content.Add(note);
            return content;
        }
    }
}
