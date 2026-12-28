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

        [Tooltip("The feature does not exist yet. The page shows 'Coming Soon' and cannot be unlocked. " +
                 "Use 'Starts Locked' instead for real features that are locked behind a progression requirement.")]
        public bool comingSoon;

        [Tooltip("Optional text for the Coming Soon page, describing what the feature will be.")]
        [TextArea] public string comingSoonText;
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
            new PageDefinition { id = "shooting_range", displayName = "Shooting Range", category = NavigationCategory.Automation, iconText = "SR", shortcut = Key.G },
            new PageDefinition { id = "marketplace", displayName = "Marketplace", category = NavigationCategory.Economy, iconText = "MK", comingSoon = true,
                comingSoonText = "Buy and sell gear with other traders." },
            new PageDefinition { id = "research", displayName = "Research", category = NavigationCategory.Automation, iconText = "RS", comingSoon = true,
                comingSoonText = "Spend resources on long-term research that improves production and automation." },
            new PageDefinition { id = "robots", displayName = "Robots", category = NavigationCategory.Automation, iconText = "RB", comingSoon = true,
                comingSoonText = "Build and manage robots that fight and produce for you." },
            new PageDefinition { id = "statistics", displayName = "Statistics", category = NavigationCategory.Progress, iconText = "SX", comingSoon = true,
                comingSoonText = "Lifetime statistics and records." },
            new PageDefinition { id = "save", displayName = "Save", category = NavigationCategory.General, iconText = "SV" },
            new PageDefinition { id = "settings", displayName = "Settings", category = NavigationCategory.General, iconText = "ST" },
        };

        public PageDefinition Find(string id)
        {
            for (int i = 0; i < pages.Count; i++)
                if (pages[i].id == id) return pages[i];
            return null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor helper (right-click this asset's header in the Inspector): adds any default page that is
        /// missing and marks the future-feature pages as Coming Soon. Existing pages keep their layout and settings.
        /// </summary>
        [ContextMenu("Add Missing Default Pages")]
        private void AddMissingDefaultPages()
        {
            foreach (PageDefinition fresh in DefaultPages())
            {
                PageDefinition existing = Find(fresh.id);
                if (existing == null)
                {
                    pages.Add(fresh);
                    continue;
                }

                if (fresh.id == "shooting_range" && existing.shortcut == Key.None) existing.shortcut = fresh.shortcut;

                if (fresh.comingSoon)
                {
                    existing.comingSoon = true;
                    existing.startsLocked = false;
                    if (string.IsNullOrWhiteSpace(existing.comingSoonText)) existing.comingSoonText = fresh.comingSoonText;
                }
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"{name}: default pages added or updated.", this);
        }
#endif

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
