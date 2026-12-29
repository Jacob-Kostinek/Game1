using System;
using InfinityForge.Weapons;

namespace InfinityForge.UI
{
    public enum LockFilter { All = 0, Locked = 1, Unlocked = 2 }

    /// <summary>
    /// The inventory page's search and filters (pure logic, covered by UiSelfTest). Display only: it never changes the inventory.
    /// Search: every word the player typed must appear in the weapon's full name (rarity + type), case-insensitive.
    /// </summary>
    public sealed class InventoryViewFilter
    {
        public string Search = string.Empty;
        public Rarity? RarityFilter;
        public WeaponCategory? CategoryFilter;
        public LockFilter Lock = LockFilter.All;

        public bool IsActive => !string.IsNullOrWhiteSpace(Search) || RarityFilter.HasValue || CategoryFilter.HasValue || Lock != LockFilter.All;

        public void Clear()
        {
            Search = string.Empty;
            RarityFilter = null;
            CategoryFilter = null;
            Lock = LockFilter.All;
        }

        public bool Matches(string fullName, Rarity rarity, WeaponCategory category, bool locked)
        {
            if (RarityFilter.HasValue && rarity != RarityFilter.Value) return false;
            if (CategoryFilter.HasValue && category != CategoryFilter.Value) return false;
            if (Lock == LockFilter.Locked && !locked) return false;
            if (Lock == LockFilter.Unlocked && locked) return false;

            if (string.IsNullOrWhiteSpace(Search)) return true;
            foreach (string word in Search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (fullName == null || fullName.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }
    }
}
