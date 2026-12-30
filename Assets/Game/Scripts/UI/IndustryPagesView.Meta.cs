using System;
using System.Collections.Generic;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        // ======================================================================= Bestiary
        private string beSel; private int beFilter, beSort;
        private readonly List<BestiaryEntry> beShown = new List<BestiaryEntry>();
        private ListView beList; private VisualElement beDetail;

        private void BuildBestiaryPage(VisualElement root)
        {
            ExtReset();
            Header(root, "Every enemy type you defeat is recorded permanently. Kill milestones give permanent bonuses against that enemy.");
            Split(root, 0.42f, out VisualElement left, out VisualElement right);
            var ms = ExtendedRuntime.Mastery;
            var bar = Toolbar(left);
            CycleButton(bar, "Show: ", new[] { "All", "Species", "Classes", "Bosses", "Discovered", "Undiscovered" }, () => beFilter, v => beFilter = v, RefreshBestiary);
            CycleButton(bar, "Sort: ", new[] { "Default", "Kills", "Progress" }, () => beSort, v => beSort = v, RefreshBestiary);
            left.Add(L("", "ind-muted")); Label sum = (Label)left[left.childCount - 1];
            pageLive.Add(() => { int d = 0; foreach (BestiaryEntry e in ms.Entries) if (ms.Discovered(e)) d++; SetText(sum, d + " / " + ms.Entries.Count + " entries discovered · " + ms.TotalMilestones + " milestones reached"); });
            beList = VirtualList(left, beShown, 66f, () => { var r = TwoLineRow(66f, out VisualElement ic, out Label a, out Label b, out Label t); r.userData = new object[] { a, b, t }; var bb = Bar(6f); bb.style.width = 60; bb.style.flexShrink = 0f; r.Add(bb); r.userData = new object[] { a, b, t, bb }; return r; },
                (el, e) =>
                {
                    var o = (object[])el.userData; bool disc = ms.Discovered(e); int m = ms.Milestones(e);
                    var a = (Label)o[0]; a.text = disc ? e.name : "Unknown enemy"; a.style.color = disc ? Color.white : new Color(0.6f, 0.66f, 0.76f);
                    ((Label)o[1]).text = disc ? N(ms.Kills(e)) + " defeated · " + m + " / " + e.thresholds.Length + " milestones" : "Not yet defeated";
                    ((Label)o[2]).text = e.kind == "boss" ? "Boss" : e.kind == "class" ? "Class" : "";
                    long next = ms.NextThreshold(e); SetBar((VisualElement)o[3], next > 0 ? (double)ms.Kills(e) / next : 1d);
                }, e => { beSel = e.id; BuildBestiaryDetail(); });
            beDetail = right; RefreshBestiary(); BuildBestiaryDetail();
            extRefresh = () => { RefreshBestiary(); BuildBestiaryDetail(); };
        }

        private void RefreshBestiary()
        {
            var ms = ExtendedRuntime.Mastery; beShown.Clear();
            foreach (BestiaryEntry e in ms.Entries)
            {
                bool disc = ms.Discovered(e);
                switch (beFilter)
                {
                    case 1: if (e.kind != "species") continue; break;
                    case 2: if (e.kind != "class") continue; break;
                    case 3: if (e.kind != "boss") continue; break;
                    case 4: if (!disc) continue; break;
                    case 5: if (disc) continue; break;
                }
                beShown.Add(e);
            }
            if (beSort == 1) beShown.Sort((a, b) => ms.Kills(b).CompareTo(ms.Kills(a)));
            else if (beSort == 2) beShown.Sort((a, b) => ((double)ms.Milestones(b) / b.thresholds.Length).CompareTo((double)ms.Milestones(a) / a.thresholds.Length));
            if (beList != null) beList.RefreshItems();
        }

        private void BuildBestiaryDetail()
        {
            if (beDetail == null) return;
            DetailFrame(beDetail, out VisualElement body, out VisualElement actions); detailLive.Clear();
            var ms = ExtendedRuntime.Mastery; BestiaryEntry e = null; foreach (BestiaryEntry x in ms.Entries) if (x.id == beSel) e = x;
            if (e == null) { body.Add(L("Select an entry to see its milestones.", "ind-muted")); return; }
            bool disc = ms.Discovered(e);
            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; body.Add(head);
            var tile = UiCards.IconTile(!disc ? "lock" : e.kind == "boss" ? "bosses" : "target", 56f); tile.style.marginRight = 10; head.Add(tile);
            var hc = new VisualElement(); head.Add(hc); hc.Add(L(disc ? e.name : "Unknown enemy", "ind-head2__name"));
            Label sub = L("", "uc-muted"); hc.Add(sub);
            detailLive.Add(() => SetText(sub, (e.kind == "boss" ? "Boss" : e.kind == "class" ? "Enemy class" : "Species") + " \u00B7 " + N(ms.Kills(e)) + " lifetime kills"));
            if (disc && !string.IsNullOrEmpty(e.description)) body.Add(Hint(e.description));
            var card = UiKit.MakeCard(); body.Add(card);
            var lb = UiCards.LabeledBar(out Label ml, out Label mr, out UiCards.Bar mb, 8f, UiCards.Gold, null); card.Add(lb);
            var nextLine = L("", "ind-l2"); nextLine.style.whiteSpace = WhiteSpace.Normal; card.Add(nextLine);
            detailLive.Add(() =>
            {
                int m = ms.Milestones(e); SetText(ml, m + " / " + e.thresholds.Length + " mastery milestones"); long next = ms.NextThreshold(e);
                if (next > 0) { long prev = m > 0 ? e.thresholds[m - 1] : 0L; SetText(mr, N(ms.Kills(e)) + " / " + N(next)); mb.Set((double)(ms.Kills(e) - prev) / Math.Max(1L, next - prev)); SetText(nextLine, "Next milestone: " + MasteryState.RewardText(m)); }
                else { SetText(mr, "Complete"); mb.Set(1d); SetText(nextLine, "All milestones reached."); }
            });
            body.Add(Section("Earned permanent bonuses"));
            for (int i = 0; i < e.thresholds.Length; i++)
            {
                int idx = i; var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.marginBottom = 2; row.style.flexShrink = 0f; body.Add(row);
                var mk = new VisualElement(); mk.style.width = 18; mk.style.flexShrink = 0f; row.Add(mk); Label t = L("", "ind-l2"); t.style.whiteSpace = WhiteSpace.Normal; t.style.marginLeft = 6; row.Add(t);
                bool shown = false;
                detailLive.Add(() => { bool ok = ms.Kills(e) >= e.thresholds[idx]; if (!shown || mk.childCount == 0 || ok != (mk.userData is bool bo && bo)) { shown = true; mk.userData = ok; mk.Clear(); mk.Add(UiCards.Mark(ok)); } SetText(t, N(e.thresholds[idx]) + " kills: " + MasteryState.RewardText(idx)); SetClass(t, "ind-good", ok); });
            }
            body.Add(Hint("A bonus applies only to the enemy it names (material collection is global and capped). Normal enemies never scale with your level."));
        }

        // ======================================================================= Collections
        private string colCat = "weapons", colSelKey; private int colFilter, colSort; private string colSearch = "";
        private struct ColEntry { public string key, name; public int tier; public string icon; public bool has; }
        private readonly List<ColEntry> colAll = new List<ColEntry>(), colShown = new List<ColEntry>();
        private UiCards.CardGrid<ColEntry> colGrid; private VisualElement colDetail, colHead; private string colBuiltFor; private int colBuiltStamp = -1;

        private static string CatIcon(string cat)
        {
            switch (cat) { case "weapons": return "weapon"; case "armor": return "chestplate"; case "accessories": return "ring"; case "sets": return "shield"; case "pets": return "pet"; case "materials": return "mining"; case "enemies": return "target"; case "bosses": return "bosses"; case "arenas": return "arenas"; case "titles": return "trophy"; case "challenges": return "challenges"; default: return "star"; }
        }

        private void BuildCollectionsPage(VisualElement root)
        {
            ExtReset(); var cs = ExtendedRuntime.Collections; colBuiltFor = null;
            Header(root, "Everything you find is recorded permanently, even after it is sold or salvaged. Complete categories for permanent rewards.");
            Split(root, 0.30f, out VisualElement left, out VisualElement right);
            left.Add(Kv(pageLive, "Overall completion", () => UiFormat.Percent(cs.Overall())));
            var sc = PageScroll(left);
            foreach (CollectionCategory c0 in cs.Categories)
            {
                CollectionCategory c = c0; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 62; row.style.flexShrink = 0f;
                var tile = UiCards.IconTile(CatIcon(c.id), 40f); tile.style.marginRight = 8; row.Add(tile);
                var col = new VisualElement(); col.style.flexGrow = 1f; col.style.flexShrink = 1f; col.style.minWidth = 0; row.Add(col);
                Label a = L(c.name, "ind-l1"), b = L("", "ind-l2"); col.Add(a); col.Add(b); var bar = new UiCards.Bar(6f, null, new float[] { 0.25f, 0.5f, 0.75f, 1f }); bar.style.marginTop = 2; col.Add(bar);
                pageLive.Add(() => { cs.Progress(c.id, out int h, out int t); SetText(b, h + " / " + t + " \u00B7 " + UiFormat.Percent(t > 0 ? (double)h / t : 0d)); bar.Set(t > 0 ? (double)h / t : 0d); SetClass(row, "ind-row--selected", colCat == c.id); });
                row.RegisterCallback<ClickEvent>(e => { colCat = c.id; colSelKey = null; BuildCollectionHead(right); }); sc.Add(row);
            }
            colHead = right; BuildCollectionHead(right);
            extRefresh = () => { if (colBuiltStamp != extStamp) RefreshCollection(true); colGrid?.Refresh(); BuildCollectionDetail(); };
        }

        private void BuildCollectionHead(VisualElement right)
        {
            right.Clear(); detailLive.Clear(); var cs = ExtendedRuntime.Collections; CollectionCategory cat = null; foreach (CollectionCategory c in cs.Categories) if (c.id == colCat) cat = c;
            if (cat == null) return;
            var title = new VisualElement(); title.style.flexDirection = FlexDirection.Row; title.style.alignItems = Align.Center; title.style.flexShrink = 0f; right.Add(title);
            title.Add(L(cat.name, "ind-head2__name")); var pct = L("", "ind-card__title"); pct.style.marginLeft = 12; title.Add(pct);
            detailLive.Add(() => { cs.Progress(cat.id, out int h, out int t); SetText(pct, h + " / " + t + " \u00B7 " + UiFormat.Percent(t > 0 ? (double)h / t : 0d)); });
            var rewards = new VisualElement(); rewards.AddToClassList("uc-row"); right.Add(rewards);
            for (int i = 0; i < CollectionState.Milestones.Length; i++)
            {
                int idx = i; double v = idx < cat.rewardValues.Length ? cat.rewardValues[idx] : 0d; var chip = UiCards.RewardChip("trophy", UiFormat.Percent(CollectionState.Milestones[idx]) + ": " + FormatLine(cat.rewardStat, cat.rewardKind, v)); rewards.Add(chip);
                detailLive.Add(() => { bool ok = cs.ReachedMilestones(cat.id) > idx; UiCards.SetClass(chip, "uc-reward--claimed", ok); });
            }
            var bar = Toolbar(right);
            CycleButton(bar, "Show: ", new[] { "All", "Discovered", "Missing" }, () => colFilter, v => colFilter = v, () => RefreshCollection(false));
            CycleButton(bar, "Sort: ", new[] { "Default", "Name", "Rarity", "Discovered first" }, () => colSort, v => colSort = v, () => RefreshCollection(false));
            bar.Add(UiKit.MakeSearchField("Search", s => { colSearch = s; RefreshCollection(false); }, out TextField f));
            colGrid = new UiCards.CardGrid<ColEntry>(132f, 112f,
                () => { var c = new UiCards.ItemCard(132f, 38f, false); c.Title.style.fontSize = 14; return c; },
                (el, e, idx) =>
                {
                    var c = (UiCards.ItemCard)el; Color rc = e.tier >= 0 ? Rc((Rarity)e.tier) : new Color(0.62f, 0.72f, 0.86f);
                    UiCards.SetBorder(c, e.has ? rc : UiCards.LockedBorder); c.ShowIcon(e.has ? e.icon : "lock", e.has ? rc : new Color(0.66f, 0.71f, 0.79f));
                    c.Title.text = e.has ? e.name : HiddenName(e.name); c.SetRarity(Mathf.Max(0, e.tier), rc, e.tier >= 0); c.Line1.text = e.has ? "Discovered" : "Undiscovered"; c.Line2.text = "";
                    UiCards.SetClass(c, "uc-card--selected", colSelKey == e.key);
                }, e => { colSelKey = e.key; colGrid.Refresh(); BuildCollectionDetail(); }, 8f);
            right.Add(colGrid);
            colDetail = new VisualElement(); colDetail.AddToClassList("ind-card"); colDetail.style.flexShrink = 0f; colDetail.style.minHeight = 96; right.Add(colDetail);
            RefreshCollection(true); BuildCollectionDetail();
        }

        private void RefreshCollection(bool rebuildAll)
        {
            var cs = ExtendedRuntime.Collections;
            if (rebuildAll || colBuiltFor != colCat)
            {
                colAll.Clear(); colBuiltFor = colCat; colBuiltStamp = extStamp;
                foreach (var kv in cs.EntriesOf(colCat)) colAll.Add(MakeColEntry(kv.Key, kv.Value));
            }
            for (int i = 0; i < colAll.Count; i++) { ColEntry e = colAll[i]; e.has = cs.Has(e.key); colAll[i] = e; }
            colShown.Clear();
            foreach (ColEntry e in colAll)
            {
                if (colFilter == 1 && !e.has) continue; if (colFilter == 2 && e.has) continue;
                if (!string.IsNullOrEmpty(colSearch) && (!e.has || e.name.IndexOf(colSearch, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                colShown.Add(e);
            }
            if (colSort == 1) colShown.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            else if (colSort == 2) colShown.Sort((a, b) => b.tier.CompareTo(a.tier));
            else if (colSort == 3) colShown.Sort((a, b) => b.has.CompareTo(a.has));
            if (colGrid != null) colGrid.SetItems(colShown);
        }

        // Undiscovered entries keep their rarity/type visible but not the exact item, so the list stays a goal without spoiling names.
        private static string HiddenName(string n) { int sp = n.IndexOf(' '); return sp > 0 && Array.IndexOf(RarityNames, n.Substring(0, sp)) >= 0 ? n : "???"; }

        private ColEntry MakeColEntry(string key, string name)
        {
            var e = new ColEntry { key = key, name = name, tier = -1, icon = "star" };
            string[] p = key.Split(':');
            switch (p[0])
            {
                case "w": e.icon = "weapon"; int.TryParse(p[2], out e.tier); break;
                case "g": { int.TryParse(p[2], out e.tier); e.icon = GearCatalog.TryGet(p[1], out GearDef d) ? (d.type == GearType.Ring ? "ring" : d.type == GearType.Amulet ? "amulet" : SlotIcon(GearStore.SlotFor(d.type))) : "chestplate"; break; }
                case "set": e.icon = "shield"; break;
                case "pet": e.icon = "pet"; if (PetCatalog.TryGet(p[1], out PetDef pd)) e.tier = (int)pd.rarity; break;
                case "mat": e.icon = "mining"; break;
                case "be": e.icon = "target"; break;
                case "arena": e.icon = "arenas"; break;
                case "title": e.icon = "trophy"; break;
                case "ch": e.icon = "challenges"; break;
            }
            return e;
        }

        private string CollectionSource(ColEntry e)
        {
            string[] p = e.key.Split(':');
            switch (p[0])
            {
                case "w": return "Dropped by enemies in arenas, or bought Common in the Shop.";
                case "g": if (GearCatalog.TryGet(p[1], out GearDef d)) { string where = d.maxArena >= 99 ? InfinityForge.World.WorldCatalog.Arena(d.minArena).name + " and later arenas" : InfinityForge.World.WorldCatalog.Arena(d.minArena).name + " to " + InfinityForge.World.WorldCatalog.Arena(Math.Min(d.maxArena, InfinityForge.World.WorldCatalog.Arenas.Count - 1)).name; return "Dropped in " + where + (d.setId != null ? " (set piece)" : "") + "."; } return "";
                case "set": return "Wear or own all five pieces of the set.";
                case "pet": if (PetCatalog.TryGet(p[1], out PetDef pd)) return SourceText(pd); return "";
                case "mat": { foreach (MaterialDef m in MaterialCatalog.All) if (m.id == p[1]) return string.IsNullOrEmpty(m.sources) ? "" : m.sources; return ""; }
                case "be": return "Defeat this enemy at least once.";
                case "arena": return "Unlock the arena.";
                case "title": return "Unlocked through achievements, mastery, collections, challenges, milestones or the Shop.";
                case "ch": return "Clear this challenge tier.";
            }
            return "";
        }

        private void BuildCollectionDetail()
        {
            if (colDetail == null) return; colDetail.Clear();
            ColEntry sel = default; bool found = false; foreach (ColEntry e in colAll) if (e.key == colSelKey) { sel = e; found = true; break; }
            if (!found) { colDetail.Add(L("Select an entry to see where it comes from.", "ind-muted")); return; }
            bool has = ExtendedRuntime.Collections.Has(sel.key);
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; colDetail.Add(row);
            Color rc = sel.tier >= 0 ? Rc((Rarity)sel.tier) : Color.white; var tile = UiCards.IconTile(has ? sel.icon : "lock", 48f, has ? rc : (Color?)null, has ? rc : (Color?)null); tile.style.marginRight = 10; row.Add(tile);
            var col = new VisualElement(); col.style.flexShrink = 1f; row.Add(col); var nm = L(has ? sel.name : HiddenName(sel.name), "ind-card__title"); if (has) nm.style.color = rc; col.Add(nm);
            if (sel.tier >= 0) col.Add(UiCards.RarityBadge(sel.tier, rc)); col.Add(L(has ? "Discovered. This record is permanent." : "Not discovered yet.", "uc-muted"));
            string src = CollectionSource(sel); if (!string.IsNullOrEmpty(src)) { var sl = L("Source: " + src, "uc-muted"); sl.style.whiteSpace = WhiteSpace.Normal; sl.style.marginTop = 4; colDetail.Add(sl); }
        }

        // ======================================================================= Achievements
        private int achFilter; private string achCategory = ""; private string achSearch = "";
        private readonly HashSet<string> achExpanded = new HashSet<string>();
        private readonly List<List<AchievementDef>> achShown = new List<List<AchievementDef>>();
        private ListView achList; private int achTick;
        private static readonly string[] AchStatus = { "All", "In progress", "Completed" };

        private static string CategoryTitle(string c) { return c == "Endgame" ? "Milestones" : c; }
        private static string CategoryIcon(string c)
        {
            string k = (c ?? "").ToLowerInvariant().Replace(" ", "_"); if (UiIcons.Has(k)) return k;
            switch (k) { case "kills": return "target"; case "money": case "economy": return "coin"; case "equipment": return "chestplate"; case "collections": case "endgame": return "trophy"; case "enhancement": return "upgrade"; case "pets": return "pet"; default: return "star"; }
        }

        private static string RewardTextOf(AchievementDef a)
        {
            var parts = new List<string>();
            if (a.rewardMoney > 0d) parts.Add(UiFormat.Number(a.rewardMoney) + " money");
            if (!string.IsNullOrEmpty(a.rewardMaterial) && a.rewardMaterialAmount > 0) parts.Add(a.rewardMaterialAmount + " " + MaterialCatalog.NameOf(a.rewardMaterial));
            if (a.statValue != 0d) parts.Add(FormatLine(a.stat, BonusKind.Additive, a.statValue));
            if (!string.IsNullOrEmpty(a.rewardPet) && PetCatalog.TryGet(a.rewardPet, out PetDef pd)) parts.Add("pet: " + pd.name);
            if (!string.IsNullOrEmpty(a.title)) parts.Add("title: " + ExtendedRuntime.Titles.NameOf(a.title));
            return parts.Count > 0 ? string.Join(", ", parts) : "no reward";
        }

        /// <summary>Index of the tier currently being worked on (first locked), or the last tier when the chain is complete.</summary>
        private static int CurrentTier(List<AchievementDef> chain, AchievementState ac, out bool complete)
        {
            for (int i = 0; i < chain.Count; i++) if (!ac.IsUnlocked(chain[i].id)) { complete = false; return i; }
            complete = true; return chain.Count - 1;
        }

        private double ChainFraction(List<AchievementDef> chain, AchievementState ac)
        {
            int t = CurrentTier(chain, ac, out bool done); if (done) return 1d; AchievementDef d = chain[t];
            return Math.Min(1d, ac.ProgressOf(d) / Math.Max(1d, d.target));
        }

        private void BuildAchievementsPage(VisualElement root)
        {
            ExtReset(); var ac = ExtendedRuntime.Achievements;
            Header(root, "Achievements are permanent and pay their reward exactly once. Chains unlock tier by tier.");
            // summary row
            var sum = new VisualElement(); sum.AddToClassList("uc-row"); root.Add(sum);
            var c1 = UiCards.StatCard("Completed", out Label v1, out Label s1); var c2 = UiCards.StatCard("Recently unlocked", out Label v2, out Label s2); var c3 = UiCards.StatCard("Nearly done", out Label v3, out Label s3);
            v1.style.fontSize = 26; v2.style.fontSize = 17; v3.style.fontSize = 17; v2.style.whiteSpace = WhiteSpace.Normal; v3.style.whiteSpace = WhiteSpace.Normal; sum.Add(c1); sum.Add(c2); sum.Add(c3);
            var gold = new UiCards.Bar(6f, UiCards.Gold); c1.Add(gold);
            pageLive.Add(() => { SetText(v1, ac.UnlockedCount + " / " + ac.All.Count); SetText(s1, UiFormat.Percent(ac.All.Count > 0 ? (double)ac.UnlockedCount / ac.All.Count : 0d) + " complete"); gold.Set(ac.All.Count > 0 ? (double)ac.UnlockedCount / ac.All.Count : 0d); });
            pageLive.Add(() => { SetText(v2, RecentText(ac)); SetText(s2, ""); if ((achTick & 3) == 0) SetText(v3, NearText(ac)); SetText(s3, ""); });
            // categories
            var cats = new List<string>(); foreach (AchievementDef a in ac.All) if (!cats.Contains(a.category)) cats.Add(a.category);
            var catBar = Toolbar(root); Chip(catBar, "All", achCategory == "", () => { achCategory = ""; Rebuild(); });
            foreach (string c0 in cats) { string c = c0; var b = Chip(catBar, CategoryTitle(c), achCategory == c, () => { achCategory = c; Rebuild(); }); }
            var bar = Toolbar(root);
            CycleButton(bar, "Status: ", AchStatus, () => achFilter, v => achFilter = v, RefreshAchievements);
            bar.Add(UiKit.MakeSearchField("Search achievements", s => { achSearch = s; RefreshAchievements(); }, out TextField f));
            achList = new ListView { selectionType = SelectionType.None, virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight, showAlternatingRowBackgrounds = AlternatingRowBackground.None };
            achList.AddToClassList("ind-list"); achList.horizontalScrollingEnabled = false; achList.itemsSource = achShown; achList.makeItem = MakeChainCard; achList.bindItem = BindChainCard; achList.style.flexGrow = 1f; root.Add(achList);
            RefreshAchievements(); extRefresh = RefreshAchievements;
            pageLive.Add(() => { if ((++achTick & 3) == 0 && achList != null) achList.RefreshItems(); });
        }

        private static string RecentText(AchievementState ac) { var r = ac.Recent; if (r.Count == 0) return "None yet"; var l = new List<string>(); for (int i = 0; i < Math.Min(3, r.Count); i++) foreach (AchievementDef d in ac.All) if (d.id == r[i]) l.Add(d.name); return string.Join(", ", l); }
        private string NearText(AchievementState ac)
        {
            string best1 = null, best2 = null; double f1 = 0.5d, f2 = 0.5d;
            foreach (var kv in ac.Chains) { List<AchievementDef> ch = kv.Value; double f = ChainFraction(ch, ac); if (f >= 1d) continue; AchievementDef d = ch[CurrentTier(ch, ac, out _)]; if (f > f1) { f2 = f1; best2 = best1; f1 = f; best1 = d.name; } else if (f > f2) { f2 = f; best2 = d.name; } }
            if (best1 == null) return "Nothing close yet"; return best1 + (best2 != null ? ", " + best2 : "");
        }

        private sealed class ChainCard : VisualElement
        {
            public string ChainId; public VisualElement Tile, Body; public Label Name, Sub, Progress, Arrow; public UiCards.Bar Bar; public VisualElement Rewards; public Button Track; public UiIcon Icon; public bool Built;
        }

        private VisualElement MakeChainCard()
        {
            var card = new ChainCard { focusable = false }; card.AddToClassList("uc-expand"); card.style.marginRight = 6;
            var head = new VisualElement(); head.AddToClassList("uc-expand__head"); card.Add(head);
            card.Arrow = L("\u25B8", "uc-expand__arrow"); head.Add(card.Arrow);
            card.Tile = UiCards.IconTile("star", 44f); card.Tile.style.marginRight = 10; head.Add(card.Tile);
            var col = new VisualElement(); col.style.flexGrow = 1f; col.style.flexShrink = 1f; col.style.minWidth = 0; head.Add(col);
            var top = new VisualElement(); top.style.flexDirection = FlexDirection.Row; top.style.justifyContent = Justify.SpaceBetween; col.Add(top);
            card.Name = L("", "ind-l1"); top.Add(card.Name); card.Progress = L("", "uc-muted"); top.Add(card.Progress);
            card.Sub = L("", "ind-l2"); card.Sub.style.whiteSpace = WhiteSpace.Normal; col.Add(card.Sub);
            card.Bar = new UiCards.Bar(6f); card.Bar.style.marginTop = 3; col.Add(card.Bar);
            card.Track = UiKit.MakeButton("Track", null); card.Track.focusable = false; card.Track.style.marginLeft = 8; head.Add(card.Track);
            card.Body = new VisualElement(); card.Body.AddToClassList("uc-expand__body"); card.Add(card.Body);
            head.RegisterCallback<ClickEvent>(e => { if (card.ChainId == null || e.target is Button) return; if (!achExpanded.Add(card.ChainId)) achExpanded.Remove(card.ChainId); achList.RefreshItems(); });
            card.Track.clicked += () => { if (card.ChainId == null) return; var ac = ExtendedRuntime.Achievements; if (!ac.Chains.TryGetValue(card.ChainId, out List<AchievementDef> ch)) return; var d = ch[CurrentTier(ch, ac, out _)]; if (ExtendedPrefs.IsTracked(d.chainId)) ExtendedPrefs.Untrack(d.chainId); else if (!ExtendedPrefs.Track(d.chainId)) UiOverlay.Error("You can track up to " + ExtendedPrefs.MaxTracked + " achievements. Remove one first."); achList.RefreshItems(); };
            return card;
        }

        private void BindChainCard(VisualElement el, int index)
        {
            var card = (ChainCard)el; if (index < 0 || index >= achShown.Count) { card.ChainId = null; return; }
            var ac = ExtendedRuntime.Achievements; List<AchievementDef> ch = achShown[index]; card.ChainId = ch[0].chainId;
            int t = CurrentTier(ch, ac, out bool complete); AchievementDef d = ch[t]; double cur = ac.ProgressOf(d); int doneTiers = 0; foreach (AchievementDef x in ch) if (ac.IsUnlocked(x.id)) doneTiers++;
            bool started = doneTiers > 0 || cur > 0d;
            card.Name.text = d.name; SetClass(card.Name, "ind-good", false); card.Name.style.color = complete ? UiCards.Gold : Color.white;
            card.Progress.text = "Tier " + (complete ? ch.Count : t + 1) + " / " + ch.Count + (complete ? " \u00B7 complete" : "");
            card.Sub.text = d.description; card.Bar.Set(complete ? 1d : Math.Min(1d, cur / Math.Max(1d, d.target)));
            UiCards.SetBorder(card, complete ? new Color(0.59f, 0.47f, 0.16f) : new Color(0.24f, 0.30f, 0.39f));
            card.Tile.Clear(); Color tc = complete ? UiCards.Gold : started ? new Color(0.38f, 0.66f, 0.98f) : UiCards.LockedBorder; card.Tile.Add(UiIcons.Create(complete ? "trophy" : started ? CategoryIcon(d.category) : "lock", 26f, tc, tc));
            bool tracked = ExtendedPrefs.IsTracked(card.ChainId); card.Track.text = tracked ? "Untrack" : "Track"; card.Track.style.display = complete ? DisplayStyle.None : DisplayStyle.Flex;
            bool open = achExpanded.Contains(card.ChainId); card.Arrow.text = open ? "\u25BE" : "\u25B8"; card.Body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open)
            {
                card.Body.Clear();
                foreach (AchievementDef x in ch)
                {
                    bool done = ac.IsUnlocked(x.id), isCur = !complete && x.id == d.id; var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.marginBottom = 3; card.Body.Add(row);
                    row.Add(UiCards.Mark(done)); var txt = L(x.name + " \u2014 " + x.description, isCur ? "ind-l1" : "ind-l2"); txt.style.whiteSpace = WhiteSpace.Normal; txt.style.flexShrink = 1f; txt.style.marginLeft = 8; if (done) txt.style.color = UiCards.Gold; row.Add(txt);
                    var rw = UiCards.RewardChip("coin", RewardTextOf(x), done); rw.style.marginLeft = 8; rw.style.flexShrink = 0f; row.Add(rw);
                    if (isCur) { var pr = L(AchievementState.Fmt(Math.Min(cur, x.target)) + " / " + AchievementState.Fmt(x.target), "uc-muted"); pr.style.marginLeft = 8; row.Add(pr); }
                }
            }
        }

        private void RefreshAchievements()
        {
            var ac = ExtendedRuntime.Achievements; achShown.Clear();
            foreach (var kv in ac.Chains)
            {
                List<AchievementDef> ch = kv.Value; if (ch.Count == 0) continue; AchievementDef first = ch[0];
                if (achCategory != "" && first.category != achCategory) continue;
                CurrentTier(ch, ac, out bool complete);
                if (achFilter == 1 && (complete || ChainFraction(ch, ac) <= 0d && !ac.IsUnlocked(first.id))) continue; if (achFilter == 2 && !complete) continue;
                if (!string.IsNullOrEmpty(achSearch) && first.name.IndexOf(achSearch, StringComparison.OrdinalIgnoreCase) < 0 && first.description.IndexOf(achSearch, StringComparison.OrdinalIgnoreCase) < 0) continue;
                achShown.Add(ch);
            }
            achShown.Sort((a, b) => { CurrentTier(a, ac, out bool ca); CurrentTier(b, ac, out bool cb); if (ca != cb) return ca ? 1 : -1; return ChainFraction(b, ac).CompareTo(ChainFraction(a, ac)); });
            if (achList != null) achList.RefreshItems();
        }
    }
}
