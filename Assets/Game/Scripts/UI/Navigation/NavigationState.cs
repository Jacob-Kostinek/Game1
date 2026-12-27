using System;

namespace InfinityForge.UI
{
    /// <summary>
    /// Pure navigation rules: which page is open (none = the arena) and whether the sidebar is collapsed.
    /// No Unity objects, so it is easy to test and views only display it.
    /// </summary>
    public sealed class NavigationState
    {
        public PageDefinition CurrentPage { get; private set; }
        public bool SidebarCollapsed { get; private set; }

        public bool IsPageOpen => CurrentPage != null;

        /// <summary>True while an open page asks for arena combat to be paused. Coming Soon pages have nothing to manage, so they never pause.</summary>
        public bool CurrentPageStopsCombat => CurrentPage != null && !CurrentPage.comingSoon && CurrentPage.combatBehavior == CombatBehavior.PauseCombat;

        public event Action Changed;

        /// <summary>
        /// Opens a page, or closes it when it is already open. Choosing an arena entry closes any page.
        /// Returns false if the page is locked.
        /// </summary>
        public bool TryOpen(PageDefinition page, PageAvailability availability)
        {
            if (page == null) return false;

            if (page.showsArena)
            {
                Close();
                return true;
            }

            if (!availability.IsUnlocked) return false;

            if (CurrentPage != null && CurrentPage.id == page.id)
            {
                Close();
                return true;
            }

            CurrentPage = page;
            Changed?.Invoke();
            return true;
        }

        public void Close()
        {
            if (CurrentPage == null) return;
            CurrentPage = null;
            Changed?.Invoke();
        }

        public void ToggleSidebar()
        {
            SidebarCollapsed = !SidebarCollapsed;
            Changed?.Invoke();
        }
    }
}
