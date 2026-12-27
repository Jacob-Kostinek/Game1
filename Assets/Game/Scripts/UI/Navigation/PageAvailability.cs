namespace InfinityForge.UI
{
    /// <summary>Whether a page can be opened right now, and if not, why (shown as a tooltip).</summary>
    public readonly struct PageAvailability
    {
        public readonly bool IsUnlocked;
        public readonly string Reason;

        public PageAvailability(bool isUnlocked, string reason)
        {
            IsUnlocked = isUnlocked;
            Reason = reason;
        }

        public static PageAvailability Unlocked => new PageAvailability(true, null);
        public static PageAvailability Locked(string reason) => new PageAvailability(false, reason);
    }

    /// <summary>
    /// Decides which pages are unlocked. The navigation asks this; real progression rules (levels, research,
    /// purchases) will plug in later by implementing it, without changing the navigation code.
    /// </summary>
    public interface IPageAvailability
    {
        PageAvailability Get(PageDefinition page);
    }

    /// <summary>Default: a page is locked only if its data says so. No progression rules yet.</summary>
    public sealed class DataPageAvailability : IPageAvailability
    {
        public PageAvailability Get(PageDefinition page)
            => page.startsLocked ? PageAvailability.Locked(page.lockedHint) : PageAvailability.Unlocked;
    }
}
