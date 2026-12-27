using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>Sidebar sections. Values are permanent; add new ones at the end.</summary>
    public enum NavigationCategory
    {
        Gameplay = 0,
        Character = 1,
        Economy = 2,
        Automation = 3,
        Progress = 4,
        General = 5
    }

    /// <summary>What happens to arena combat while a page is open. Extend with more options when needed.</summary>
    public enum CombatBehavior
    {
        /// <summary>Player, enemies, spawning and bullets are paused (production and automation keep running).</summary>
        PauseCombat = 0,

        /// <summary>Combat keeps running (for pages used while auto-farming, later).</summary>
        ContinueCombat = 1
    }

    /// <summary>One navigation entry. Pages are data: add an entry here to add a page.</summary>
    [Serializable]
    public class PageDefinition
    {
        [Tooltip("Permanent unique id, lowercase, e.g. inventory.")]
        public string id;

        public string displayName;
        public NavigationCategory category;

        [Tooltip("Short text shown in the placeholder icon square (1-2 letters). Real icons come later.")]
        public string iconText;

        [Tooltip("Optional keyboard shortcut that opens and closes this page. None = no shortcut.")]
        public Key shortcut = Key.None;

        [Tooltip("Optional second shortcut for the same page (for example when an old key should keep working).")]
        public Key alternateShortcut = Key.None;

        [Tooltip("On: choosing this entry just shows the arena (closes any page), like Combat.")]
        public bool showsArena;

        [Tooltip("The page layout (UXML). Leave empty to show a simple 'not built yet' placeholder.")]
        public VisualTreeAsset content;

        public CombatBehavior combatBehavior = CombatBehavior.PauseCombat;

        [Tooltip("Placeholder for future unlock requirements. A locked page shows a greyed button and its hint as a tooltip.")]
        public bool startsLocked;

        [TextArea] public string lockedHint;
    }

    /// <summary>
    /// The list of all pages in the sidebar. Create via Assets > Create > Infinity Forge > Navigation Config.
    /// New pages are added as entries here (plus their own page layout and code), not by changing navigation code.
    /// </summary>
    [CreateAssetMenu(fileName = "NavigationConfig", menuName = "Infinity Forge/Navigation Config")]
    public class NavigationConfig : ScriptableObject
    {
        public List<PageDefinition> pages = DefaultPages();

        public static List<PageDefinition> DefaultPages() => new List<PageDefinition>
        {
            new PageDefinition { id = "combat", displayName = "Combat", category = NavigationCategory.Gameplay, iconText = "CB", showsArena = true },
            new PageDefinition { id = "inventory", displayName = "Inventory & Equipment", category = NavigationCategory.Character, iconText = "IN", shortcut = Key.I },
            new PageDefinition { id = "character", displayName = "Character", category = NavigationCategory.Character, iconText = "CH", shortcut = Key.C, alternateShortcut = Key.B },
            new PageDefinition { id = "research", displayName = "Research", category = NavigationCategory.Automation, iconText = "RS",
                startsLocked = true, lockedHint = "Unlocked later in the game. (This entry is an example of a locked page.)" },
            new PageDefinition { id = "settings", displayName = "Settings", category = NavigationCategory.General, iconText = "ST" },
        };

        public PageDefinition Find(string id)
        {
            for (int i = 0; i < pages.Count; i++)
                if (pages[i].id == id) return pages[i];
            return null;
        }

        private void OnValidate()
        {
            var seen = new HashSet<string>();
            foreach (PageDefinition page in pages)
            {
                if (string.IsNullOrWhiteSpace(page.id)) Debug.LogWarning($"{name}: a page has no id.", this);
                else if (!seen.Add(page.id)) Debug.LogWarning($"{name}: duplicate page id '{page.id}'.", this);
            }
        }
    }
}
