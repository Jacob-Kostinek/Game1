#if UNITY_EDITOR || DEBUG
using System.Text;
using InfinityForge.Weapons;

namespace InfinityForge.UI
{
    /// <summary>
    /// DEVELOPER TOOL: checks the pure logic of the V3 interface (notification queue rules, inventory search and filters, navigation
    /// page list, icon set). It cannot check how anything LOOKS; that needs the manual tests in Docs/V3_TESTS.md.
    /// Runs with the regression suite (Ctrl+F8).
    /// </summary>
    public static class UiSelfTest
    {
        private static bool Has(NotificationQueue queue, string key)
        {
            for (int i = 0; i < queue.Active.Count; i++) if (queue.Active[i].Key == key) return true;
            return false;
        }

        public static bool Run(out string report)
        {
            var text = new StringBuilder();
            int passed = 0, failed = 0;

            void Check(string name, bool condition)
            {
                if (condition) { passed++; return; }
                failed++;
                text.AppendLine($"  FAIL {name}");
            }

            // ---- notification queue ----
            var q = new NotificationQueue(3);
            q.Post(0f, "a", "A", "x", NotificationKind.Info, NotificationPriority.Normal, "info");
            q.Post(0.1f, "a", "A", "x", NotificationKind.Info, NotificationPriority.Normal, "info");
            Check("same key merges into one", q.Active.Count == 1 && q.Active[0].Count == 2);
            Check("merged title shows the count", q.Active[0].DisplayTitle.Contains("x2"));

            for (int i = 0; i < 50; i++) q.Post(0.2f, "loot", "Loot", null, NotificationKind.Info, NotificationPriority.Low, "weapon", 1d, (c, a) => c + " weapons");
            Check("a burst of 50 is one line", q.Active.Count == 2 && q.Active[1].Count == 50);
            Check("formatter output is used", q.Active[1].Body == "50 weapons");
            Check("amount adds up", System.Math.Abs(q.Active[1].Amount - 50d) < 1e-9);

            q.Post(0.3f, "b", "B", null, NotificationKind.Info, NotificationPriority.Normal, "info");
            Check("fills to the maximum", q.Active.Count == 3);
            q.Post(0.4f, "c", "C", null, NotificationKind.Bad, NotificationPriority.High, "warning");
            Check("never more than the maximum", q.Active.Count == 3);
            Check("lowest priority was dropped", !Has(q, "loot"));
            Check("drop is counted", q.DroppedCount == 1);

            var full = new NotificationQueue(2);
            full.Post(0f, "h1", "H1", null, NotificationKind.Major, NotificationPriority.Critical, "info");
            full.Post(0f, "h2", "H2", null, NotificationKind.Major, NotificationPriority.High, "info");
            Check("low priority newcomer is not shown when all are more important", full.Post(0.1f, "l", "L", null, NotificationKind.Info, NotificationPriority.Low, "info") == null);
            Check("important newcomer replaces a less important one", full.Post(0.1f, "h3", "H3", null, NotificationKind.Major, NotificationPriority.Critical, "info") != null && !Has(full, "h2"));

            Check("higher priority lasts longer", NotificationQueue.Duration(NotificationPriority.High, NotificationKind.Info) > NotificationQueue.Duration(NotificationPriority.Low, NotificationKind.Info));
            var t = new NotificationQueue(4);
            t.Post(0f, "x", "X", null, NotificationKind.Info, NotificationPriority.Low, "info");
            Check("not expired early", !t.Tick(1f) && t.Active.Count == 1);
            Check("expires", t.Tick(10f) && t.Active.Count == 0);

            // ---- inventory filter ----
            var f = new InventoryViewFilter();
            Check("empty filter matches", f.Matches("Rare Pistol", Rarity.Rare, WeaponCategory.Pistol, false) && !f.IsActive);
            f.Search = "rare pis";
            Check("search words all match, any case", f.Matches("Rare Pistol", Rarity.Rare, WeaponCategory.Pistol, false));
            Check("search misses", !f.Matches("Epic Smg", Rarity.Epic, WeaponCategory.Smg, false));
            f.Clear();
            f.RarityFilter = Rarity.Epic;
            Check("rarity filter", f.Matches("Epic Smg", Rarity.Epic, WeaponCategory.Smg, false) && !f.Matches("Rare Pistol", Rarity.Rare, WeaponCategory.Pistol, false));
            f.Clear();
            f.CategoryFilter = WeaponCategory.Smg;
            Check("type filter", f.Matches("Epic Smg", Rarity.Epic, WeaponCategory.Smg, false) && !f.Matches("Rare Pistol", Rarity.Rare, WeaponCategory.Pistol, false));
            f.Clear();
            f.Lock = LockFilter.Locked;
            Check("locked filter", f.Matches("a", Rarity.Common, WeaponCategory.Pistol, true) && !f.Matches("a", Rarity.Common, WeaponCategory.Pistol, false));
            f.Lock = LockFilter.Unlocked;
            Check("unlocked filter", !f.Matches("a", Rarity.Common, WeaponCategory.Pistol, true) && f.Matches("a", Rarity.Common, WeaponCategory.Pistol, false));
            f.Search = "zzz";
            f.Clear();
            Check("clear resets everything", !f.IsActive);

            // ---- navigation page list ----
            var defaults = NavigationConfig.DefaultPages();
            var ids = new System.Collections.Generic.HashSet<string>();
            bool unique = true;
            foreach (PageDefinition page in defaults) unique &= ids.Add(page.id);
            Check("default page ids are unique", unique);
            foreach (string required in new[] { "combat", "character", "inventory", "shooting_range", "settings", "save", "dimensions", "arenas", "bosses", "skills", "talents", "pets", "shop", "crafting", "salvaging", "mining", "manufacturing", "research", "statistics", "bestiary", "collections", "achievements" })
                Check("page exists: " + required, ids.Contains(required));
            bool allIcons = true;
            foreach (PageDefinition page in defaults) allIcons &= UiIcons.Has(page.id);
            Check("every page has an icon", allIcons);

            report = failed == 0 ? $"{passed} checks passed" : $"{failed} of {passed + failed} checks FAILED\n{text}";
            return failed == 0;
        }
    }
}
#endif
