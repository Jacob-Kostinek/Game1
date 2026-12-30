using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The collapsible sidebar. Builds one button per page from the NavigationConfig, grouped by category,
    /// in a scrolling list so it stays usable with many pages. Only presents the NavigationState.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(NavigationController))]
    [RequireComponent(typeof(TooltipController))]
    public class NavigationView : MonoBehaviour
    {
        private class Entry
        {
            public PageDefinition page;
            public VisualElement button;
            public Label badge;
            public Label points;   // Phase 7: unspent attribute / talent points (Character, Talents)
        }

        [SerializeField] private StyleSheet theme;

        private readonly List<Entry> entries = new List<Entry>();
        private NavigationController navigation;
        private TooltipController tooltips;
        private VisualElement sidebar;
        private Label collapseLabel;
        private ScrollView list;
        private float nextAvailabilityRefresh;

        private void Start()
        {
            navigation = GetComponent<NavigationController>();
            tooltips = GetComponent<TooltipController>();
            if (navigation.Config == null) return;

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            UiToolkitSetup.ApplyTheme(root, theme);

            sidebar = root.Q("sidebar");
            list = root.Q<ScrollView>("nav-list");
            list.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            collapseLabel = root.Q<Label>("collapse-label");

            VisualElement collapseButton = root.Q("collapse-button");
            collapseButton.focusable = false;
            collapseButton.RegisterCallback<ClickEvent>(_ => navigation.State.ToggleSidebar());
            tooltips.Register(collapseButton, () => "Collapse or expand the sidebar (Tab)");

            Build();
            navigation.State.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (navigation != null) navigation.State.Changed -= Refresh;
        }

        private void Update()
        {
            // Unlock rules can change at any time, so re-check now and then (cheap).
            if (entries.Count == 0 || Time.unscaledTime < nextAvailabilityRefresh) return;
            nextAvailabilityRefresh = Time.unscaledTime + 0.25f;
            RefreshLockedStyles();
            RefreshPointBadges();
        }

        /// <summary>Shows how many attribute points (Character) or talent points (Talents) are waiting to be spent. Reads the derived points only.</summary>
        private void RefreshPointBadges()
        {
            foreach (Entry entry in entries)
            {
                if (entry.points == null) continue;
                int count = 0;
                if (entry.page.id == "character") count = InfinityForge.Progression.ProgressionRuntime.Attributes.UnspentConfirmed;
                else if (entry.page.id == "talents") count = InfinityForge.Progression.ProgressionRuntime.Talents.AvailableConfirmed;
                else if (entry.page.id == "pets") { var ps = InfinityForge.Extended.ExtendedRuntime.Pets; if (ps != null && ps.Pets.Count > ps.ActiveIds.Count && ps.ActiveIds.Count < ps.UnlockedSlots) count = 1; }   // actionable only: free slot and a pet waiting
                string text = count > 0 ? (count > 999 ? "999+" : count.ToString()) : string.Empty;
                if (entry.points.text != text) entry.points.text = text;
                entry.points.EnableInClassList("nav-button__points--visible", count > 0);
            }
        }

        private void Build()
        {
            foreach (NavigationCategory category in Enum.GetValues(typeof(NavigationCategory)))
            {
                VisualElement group = null;

                foreach (PageDefinition page in navigation.Config.EffectivePages)
                {
                    if (page.category != category || string.IsNullOrWhiteSpace(page.id)) continue;

                    if (group == null) group = CreateCategory(category);
                    group.Add(CreateButton(page));
                }

                if (group != null) list.Add(group);
            }
        }

        private VisualElement CreateCategory(NavigationCategory category)
        {
            var group = new VisualElement();
            group.AddToClassList("nav-category");

            var heading = new Label(category.ToString().ToUpperInvariant());
            heading.AddToClassList("nav-heading");
            heading.RegisterCallback<ClickEvent>(_ => group.ToggleInClassList("nav-category--folded")); // click to fold a section
            group.Add(heading);
            return group;
        }

        private VisualElement CreateButton(PageDefinition page)
        {
            var button = new VisualElement { focusable = false };
            button.AddToClassList("nav-button");

            // Icon: drawn from the production icon set by page id (or the page's icon name); letters only for an unknown icon.
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("nav-button__icon");
            string iconName = UiIcons.Has(page.id) ? page.id : (UiIcons.Has(page.iconText) ? page.iconText : null);
            if (iconName != null) icon.Add(UiIcons.Create(iconName, 24f));
            else icon.Add(new Label(string.IsNullOrEmpty(page.iconText) ? page.displayName.Substring(0, Math.Min(2, page.displayName.Length)) : page.iconText) { pickingMode = PickingMode.Ignore });
            var label = new Label(page.displayName) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("nav-button__label");
            var badge = new Label("Soon") { pickingMode = PickingMode.Ignore }; // only visible for Coming Soon pages (see Theme.uss)
            badge.AddToClassList("nav-button__badge");
            var lockIcon = UiIcons.Create("lock", 16f, new Color(0.66f, 0.71f, 0.79f), new Color(0.957f, 0.773f, 0.259f));
            lockIcon.AddToClassList("nav-button__lock");
            button.Add(icon);
            button.Add(label);
            var pointsBadge = new Label(string.Empty) { pickingMode = PickingMode.Ignore };
            pointsBadge.AddToClassList("nav-button__points");
            button.Add(badge);
            button.Add(pointsBadge);
            button.Add(lockIcon);

            button.RegisterCallback<ClickEvent>(_ => navigation.TryOpen(page));
            tooltips.Register(button, () => TooltipFor(page));

            entries.Add(new Entry { page = page, button = button, badge = badge, points = pointsBadge });
            return button;
        }

        private string TooltipFor(PageDefinition page)
        {
            PageAvailability availability = navigation.GetAvailability(page);
            bool collapsed = navigation.State.SidebarCollapsed;

            string text = collapsed ? page.displayName : string.Empty; // expanded buttons already show their name
            if (page.shortcut != Key.None)
            {
                string keys = page.alternateShortcut != Key.None ? $"{page.shortcut} / {page.alternateShortcut}" : page.shortcut.ToString();
                text += (text.Length > 0 ? "  " : "") + $"[{keys}]";
            }
            if (availability.State == PageState.ComingSoon)
                text += (text.Length > 0 ? "\n" : "") + (string.IsNullOrEmpty(availability.Reason) ? "Coming soon" : availability.Reason);
            if (!availability.IsUnlocked)
            {
                string reason = string.IsNullOrEmpty(availability.Reason) ? "Locked" : availability.Reason;
                text += (text.Length > 0 ? "\n" : "") + reason;
            }
            return text;
        }

        private void Refresh()
        {
            NavigationState state = navigation.State;
            sidebar.EnableInClassList("sidebar--collapsed", state.SidebarCollapsed);
            collapseLabel.text = state.SidebarCollapsed ? ">" : "<";

            foreach (Entry entry in entries)
            {
                bool active = entry.page.showsArena
                    ? !state.IsPageOpen
                    : state.CurrentPage != null && state.CurrentPage.id == entry.page.id;
                entry.button.EnableInClassList("nav-button--active", active);
            }
            RefreshLockedStyles();
        }

        private void RefreshLockedStyles()
        {
            foreach (Entry entry in entries)
            {
                PageState state = navigation.GetAvailability(entry.page).State;
                entry.button.EnableInClassList("nav-button--locked", state == PageState.Locked);
                entry.button.EnableInClassList("nav-button--soon", state == PageState.ComingSoon);
            }
        }
    }
}
