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

        [NonSerialized] private List<PageDefinition> effective;

        /// <summary>Page ids from earlier versions that were replaced (V3). They are hidden from the sidebar.</summary>
        private static bool IsRetired(string id) => id == "marketplace" || id == "robots";

        /// <summary>
        /// The pages the sidebar shows (V3): the V3 page list in its order, using the asset's own entry (layout, shortcuts, locks) when it
        /// has one and a built-in entry otherwise, followed by any extra pages the asset defines. Nothing in the asset is changed, so
        /// saves and scene references stay valid; the Editor menu "Infinity Forge > UI > Upgrade Navigation Config" writes this list into the asset.
        /// </summary>
        public IReadOnlyList<PageDefinition> EffectivePages
        {
            get
            {
                if (effective != null) return effective;

                var result = new List<PageDefinition>();
                var used = new HashSet<string>();
                foreach (PageDefinition fresh in DefaultPages())
                {
                    PageDefinition own = null;
                    foreach (PageDefinition p in pages) if (p != null && p.id == fresh.id) { own = p; break; }
                    PageDefinition page = own ?? fresh;
                    if (own != null)
                    {
                        if (fresh.id == "save") own.displayName = fresh.displayName;
                        if (fresh.id == "inventory" || fresh.id == "character") own.category = fresh.category;
                        // Phase 7: Skills and Talents are real pages now. An older asset may still mark them Coming Soon; the page code builds their content.
                        if (fresh.id == "skills" || fresh.id == "talents" || fresh.id == "dimensions" || fresh.id == "arenas" || fresh.id == "bosses" || fresh.id == "materials" || fresh.id == "crafting" || fresh.id == "salvaging" || fresh.id == "mining" || fresh.id == "manufacturing" || fresh.id == "research" || fresh.id == "automation" || fresh.id == "equipment" || fresh.id == "pets" || fresh.id == "shop" || fresh.id == "statistics" || fresh.id == "bestiary" || fresh.id == "collections" || fresh.id == "achievements" || fresh.id == "challenges" || fresh.id == "endgame") { own.comingSoon = false; own.startsLocked = false; own.category = fresh.category; }
                        if (own.shortcut == Key.None && own.alternateShortcut == Key.None) { own.shortcut = fresh.shortcut; own.alternateShortcut = fresh.alternateShortcut; }
                    }
                    result.Add(page);
                    used.Add(fresh.id);
                }
                foreach (PageDefinition p in pages)
                    if (p != null && !string.IsNullOrWhiteSpace(p.id) && !used.Contains(p.id) && !IsRetired(p.id)) result.Add(p);

                effective = result;
                return effective;
            }
        }

        private void OnEnable() => effective = null;

        private static PageDefinition Soon(string id, string name, NavigationCategory category, string text)
            => new PageDefinition { id = id, displayName = name, category = category, iconText = id, comingSoon = true, comingSoonText = text };

        public static List<PageDefinition> DefaultPages() => new List<PageDefinition>
        {
            // Gameplay
            new PageDefinition { id = "combat", displayName = "Combat", category = NavigationCategory.Gameplay, iconText = "combat", showsArena = true },
            // Phase 8: real pages (built by WorldPagesView)
            new PageDefinition { id = "dimensions", displayName = "Dimensions", category = NavigationCategory.Gameplay, iconText = "dimensions" },
            new PageDefinition { id = "arenas", displayName = "Arenas", category = NavigationCategory.Gameplay, iconText = "arenas" },
            new PageDefinition { id = "bosses", displayName = "Bosses", category = NavigationCategory.Gameplay, iconText = "bosses" },
            // Character
            new PageDefinition { id = "character", displayName = "Character", category = NavigationCategory.Character, iconText = "character", shortcut = Key.C, alternateShortcut = Key.B },
            new PageDefinition { id = "inventory", displayName = "Inventory & Equipment", category = NavigationCategory.Character, iconText = "inventory", shortcut = Key.I },
            new PageDefinition { id = "skills", displayName = "Skills", category = NavigationCategory.Character, iconText = "skills", shortcut = Key.K },
            new PageDefinition { id = "talents", displayName = "Talents", category = NavigationCategory.Character, iconText = "talents", shortcut = Key.T },
            new PageDefinition { id = "equipment", displayName = "Equipment", category = NavigationCategory.Character, iconText = "equipment", shortcut = Key.U },
            new PageDefinition { id = "pets", displayName = "Pets", category = NavigationCategory.Character, iconText = "pets", shortcut = Key.P },
            // Economy
            new PageDefinition { id = "shop", displayName = "Shop", category = NavigationCategory.Economy, iconText = "shop" },
            new PageDefinition { id = "materials", displayName = "Materials", category = NavigationCategory.Economy, iconText = "inventory" },
            new PageDefinition { id = "crafting", displayName = "Crafting", category = NavigationCategory.Economy, iconText = "crafting" },
            new PageDefinition { id = "salvaging", displayName = "Salvaging", category = NavigationCategory.Economy, iconText = "salvaging" },
            // Automation
            new PageDefinition { id = "shooting_range", displayName = "Shooting Range", category = NavigationCategory.Automation, iconText = "shooting_range", shortcut = Key.G },
            new PageDefinition { id = "mining", displayName = "Mining", category = NavigationCategory.Automation, iconText = "mining" },
            new PageDefinition { id = "manufacturing", displayName = "Manufacturing", category = NavigationCategory.Automation, iconText = "manufacturing" },
            new PageDefinition { id = "research", displayName = "Research", category = NavigationCategory.Automation, iconText = "research" },
            new PageDefinition { id = "automation", displayName = "Automation", category = NavigationCategory.Automation, iconText = "automation" },
            // Progress
            new PageDefinition { id = "statistics", displayName = "Statistics", category = NavigationCategory.Progress, iconText = "statistics" },
            new PageDefinition { id = "bestiary", displayName = "Bestiary", category = NavigationCategory.Progress, iconText = "bestiary" },
            new PageDefinition { id = "collections", displayName = "Collections", category = NavigationCategory.Progress, iconText = "collections" },
            new PageDefinition { id = "achievements", displayName = "Achievements", category = NavigationCategory.Progress, iconText = "achievements" },
            new PageDefinition { id = "challenges", displayName = "Challenges", category = NavigationCategory.Progress, iconText = "target" },
            new PageDefinition { id = "endgame", displayName = "Milestones", category = NavigationCategory.Progress, iconText = "star" },
            // General
            new PageDefinition { id = "settings", displayName = "Settings", category = NavigationCategory.General, iconText = "settings" },
            new PageDefinition { id = "save", displayName = "Save Management", category = NavigationCategory.General, iconText = "save" },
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
