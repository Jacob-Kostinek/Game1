namespace InfinityForge.UI
{
    /// <summary>The three states a page can be in.</summary>
    public enum PageState
    {
        /// <summary>The page works and can be opened.</summary>
        Available = 0,

        /// <summary>The feature exists but is locked behind a real progression requirement.</summary>
        Locked = 1,

        /// <summary>The feature does not exist yet. It can be opened but only shows "Coming Soon". It can NOT be unlocked.</summary>
        ComingSoon = 2
    }

    /// <summary>Whether a page can be used right now, and if not, why (shown as a tooltip).</summary>
    public readonly struct PageAvailability
    {
        /// <summary>False only for Locked pages. Coming Soon pages can be opened (they show a placeholder).</summary>
        public readonly bool IsUnlocked;
        public readonly string Reason;
        public readonly PageState State;

        private PageAvailability(PageState state, string reason)
        {
            State = state;
            IsUnlocked = state != PageState.Locked;
            Reason = reason;
        }

        public static PageAvailability Unlocked => new PageAvailability(PageState.Available, null);
        public static PageAvailability Locked(string reason) => new PageAvailability(PageState.Locked, reason);
        public static PageAvailability ComingSoon(string reason) => new PageAvailability(PageState.ComingSoon, reason);
    }

    /// <summary>
    /// Decides which pages are unlocked. The navigation asks this; real progression rules (levels, research,
    /// purchases) will plug in later by implementing it, without changing the navigation code.
    /// </summary>
    public interface IPageAvailability
    {
        PageAvailability Get(PageDefinition page);
    }

    /// <summary>
    /// Default: the page's data decides. Coming Soon wins over Locked, because a feature that does not exist
    /// yet must never look like something the player can unlock. No progression rules yet.
    /// </summary>
    public sealed class DataPageAvailability : IPageAvailability
    {
        public PageAvailability Get(PageDefinition page)
        {
            if (page.comingSoon) return PageAvailability.ComingSoon("Coming soon");
            if (page.startsLocked) return PageAvailability.Locked(page.lockedHint);
            return PageAvailability.Unlocked;
        }
    }
}
