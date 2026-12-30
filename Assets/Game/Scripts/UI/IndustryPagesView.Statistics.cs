using System;
using System.Collections.Generic;
using InfinityForge.Extended;
using InfinityForge.Industry;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        // ======================================================================= Statistics
        private string stTab = "overview";
        private static readonly string[] IndCounters = { "mined_units", "machine_cycles", "research_completed", "auto_collected_weapons", "auto_sold", "salvaged_weapons", "enhancements", "machines_purchased", "drills_purchased", "facility_upgrades_purchased" };
        private static readonly Dictionary<string, string> IndNames = new Dictionary<string, string> {
            { "mined_units", "Units mined" }, { "machine_cycles", "Machine cycles" }, { "research_completed", "Research completed" }, { "auto_collected_weapons", "Weapons auto-collected" }, { "auto_sold", "Items auto-sold" },
            { "salvaged_weapons", "Weapons salvaged" }, { "enhancements", "Weapon enhancements" }, { "machines_purchased", "Machines purchased" }, { "drills_purchased", "Drills purchased" }, { "facility_upgrades_purchased", "Facility upgrades" } };

        private void StRow(VisualElement p, string label, Func<string> val) { p.Add(Kv(pageLive, label, val)); }
        private static string M(string key) { return UiFormat.Number(ExtendedRuntime.Metric(key)); }
        private static string C(string key) { return UiFormat.Number(ExtendedRuntime.Counter(key)); }

        private void BuildStatisticsPage(VisualElement root)
        {
            ExtReset();
            Header(root, "Lifetime totals come from the same saved counters the game uses; nothing here is invented. Rates need real play time to measure.");
            var tabsHost = new VisualElement(); tabsHost.style.flexShrink = 0f; root.Add(tabsHost);
            MakeTabs(tabsHost, stTab, id => stTab = id, "overview", "Overview", "combat", "Combat", "economy", "Economy", "equipment", "Equipment", "arenas", "Arenas", "skills", "Skills", "industry", "Industry", "pets", "Pets", "challenges", "Challenges", "lifetime", "Lifetime", "session", "Current Session");
            var sc = PageScroll(root);
            switch (stTab)
            {
                case "combat": StatCombat(sc); break;
                case "economy": StatEconomy(sc); break;
                case "equipment": StatEquipment(sc); break;
                case "arenas": StatArenas(sc); break;
                case "skills": StatSkills(sc); break;
                case "industry": StatIndustry(sc); break;
                case "pets": StatPets(sc); break;
                case "challenges": StatChallenges(sc); break;
                case "lifetime": StatLifetime(sc); break;
                case "session": StatSession(sc); break;
                default: StatOverview(sc); break;
            }
        }

        private void StatOverview(VisualElement p)
        {
            var cards = new VisualElement(); cards.AddToClassList("uc-row"); p.Add(cards);
            AddStatCard(cards, "Character level", () => M("character_level"), () => "Active play " + UiFormat.Duration(ExtendedRuntime.Metric("active_hours") * 3600d));
            AddStatCard(cards, "Enemies defeated", () => M("kills_total"), () => "Bosses " + M("bosses_defeated"));
            AddStatCard(cards, "Damage dealt", () => M("dmg_dealt"), () => "Best hit " + M("highest_hit"));
            AddStatCard(cards, "Money earned in combat", () => M("money_earned"), () => "Titles " + ExtendedRuntime.Titles.UnlockedCount);
            p.Add(Section("Completion progress"));
            CompletionBar(p, "arenas", "Arenas unlocked", () => M("arenas_unlocked") + " / " + WorldCatalog.Arenas.Count, () => WorldCatalog.Arenas.Count > 0 ? ExtendedRuntime.Metric("arenas_unlocked") / WorldCatalog.Arenas.Count : 0d);
            CompletionBar(p, "target", "Bestiary entries discovered", () => M("bestiary_discovered") + " / " + ExtendedRuntime.Mastery.Entries.Count, () => ExtendedRuntime.Mastery.Entries.Count > 0 ? ExtendedRuntime.Metric("bestiary_discovered") / ExtendedRuntime.Mastery.Entries.Count : 0d);
            CompletionBar(p, "star", "Achievements", () => ExtendedRuntime.Achievements.UnlockedCount + " / " + ExtendedRuntime.Achievements.All.Count, () => ExtendedRuntime.Achievements.All.Count > 0 ? (double)ExtendedRuntime.Achievements.UnlockedCount / ExtendedRuntime.Achievements.All.Count : 0d);
            CompletionBar(p, "trophy", "Collections", () => UiFormat.Percent(ExtendedRuntime.Collections.Overall()), () => ExtendedRuntime.Collections.Overall());
            CompletionBar(p, "pet", "Pets discovered", () => ExtendedRuntime.Pets.DiscoveredCount + " / " + PetCatalog.All.Count, () => PetCatalog.All.Count > 0 ? (double)ExtendedRuntime.Pets.DiscoveredCount / PetCatalog.All.Count : 0d);
            CompletionBar(p, "check", "Milestones", () => ExtendedRuntime.Endgame.DoneCount + " / " + EndgameState.Defs.Count, () => EndgameState.Defs.Count > 0 ? (double)ExtendedRuntime.Endgame.DoneCount / EndgameState.Defs.Count : 0d);
            p.Add(Section("Progress"));
            StRow(p, "Bosses defeated", () => M("bosses_defeated") + " / " + BossCatalog.All.Count);
        }

        private void AddStatCard(VisualElement row, string title, Func<string> value, Func<string> sub)
        {
            var c = UiCards.StatCard(title, out Label v, out Label s); row.Add(c); pageLive.Add(() => { SetText(v, value()); SetText(s, sub()); });
        }

        private void CompletionBar(VisualElement p, string icon, string title, Func<string> right, Func<double> fraction)
        {
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.flexShrink = 0f; row.style.marginBottom = 4; p.Add(row);
            row.Add(UiIcons.Create(icon, 20f)); var lb = UiCards.LabeledBar(out Label a, out Label b, out UiCards.Bar bar, 8f); lb.style.flexGrow = 1f; lb.style.marginLeft = 8; row.Add(lb);
            pageLive.Add(() => { SetText(a, title); SetText(b, right()); bar.Set(Math.Max(0d, Math.Min(1d, fraction()))); });
        }

        private void StatCombat(VisualElement p)
        {
            p.Add(Section("Kills")); StRow(p, "Total enemies defeated", () => M("kills_total")); StRow(p, "Elite", () => M("kills_elite")); StRow(p, "Rare", () => M("kills_rare")); StRow(p, "Mini-boss", () => M("kills_miniboss"));
            StRow(p, "Boss clears", () => M("boss_clears_total"));
            p.Add(Section("Damage")); StRow(p, "Damage dealt", () => M("dmg_dealt")); StRow(p, "Damage taken", () => M("damage_taken")); StRow(p, "Highest single hit", () => M("highest_hit")); StRow(p, "Critical hits", () => C("crits")); StRow(p, "Deaths", () => M("deaths"));
            p.Add(Section("Farming efficiency (measured)"));
            p.Add(Hint("Measured over the last five minutes of real combat in the current arena. Paused time and time in menus are not counted. Shown only after one minute of data."));
            var d = FindAnyObjectByType<ArenaDirector>();
            StRow(p, "Sample length", () => d != null ? UiFormat.Duration(d.Window.ActiveSeconds) : "no arena");
            StRow(p, "Kills per minute", () => d != null && d.Window.HasEnoughData ? d.Window.KillsPerMinute.ToString("0.0", Inv) : "not enough data");
            StRow(p, "Money per minute", () => d != null && d.Window.HasEnoughData ? UiFormat.Number(d.Window.MoneyPerMinute) : "not enough data");
            StRow(p, "Character XP per minute", () => d != null && d.Window.HasEnoughData ? UiFormat.Number(d.Window.XpPerMinute) : "not enough data");
            StRow(p, "Drops per hour", () => d != null && d.Window.HasEnoughData ? d.Window.DropsPerHour.ToString("0.0", Inv) : "not enough data");
            StRow(p, "Average time to kill", () => d != null && d.Window.AverageKillSeconds > 0d ? d.Window.AverageKillSeconds.ToString("0.00", Inv) + " s" : "not enough data");
        }

        private void StatEconomy(VisualElement p)
        {
            p.Add(Section("Money")); StRow(p, "Money held", () => UiFormat.Number(Money)); StRow(p, "Combat money earned", () => M("money_earned"));
            StRow(p, "Shop purchases", () => C("shop_purchases")); StRow(p, "Inventory expansions", () => ExtendedRuntime.Shop.Expansions + " / " + ShopState.MaxExpansions); StRow(p, "Consumables used", () => C("consumables_used"));
            p.Add(Section("Materials (lifetime gathered)"));
            foreach (MaterialDef m0 in MaterialCatalog.All) { MaterialDef m = m0; StRow(p, m.name, () => UiFormat.Number(IndustryRuntime.Materials.Get(m.id)) + " held"); }
        }

        private void StatEquipment(VisualElement p)
        {
            p.Add(Section("Gear")); StRow(p, "Gear pieces found", () => C("gear_found")); StRow(p, "Weapons found", () => C("weapons_found")); StRow(p, "Gear sold", () => C("gear_sold")); StRow(p, "Gear salvaged", () => C("gear_salvaged")); StRow(p, "Gear enhancements", () => C("gear_enhancements"));
            StRow(p, "Highest enhancement rank", () => M("gear_rank_max")); StRow(p, "Equipment slots filled", () => ExtendedRuntime.EquippedSlotCount() + " / 10"); StRow(p, "Best set pieces worn", () => M("set_pieces_max") + " / 5"); StRow(p, "Sets completed (collected)", () => M("sets_complete") + " / " + GearCatalog.Sets.Count);
            p.Add(Section("Found by rarity"));
            for (int r = 0; r < 7; r++) { int rr = r; StRow(p, RarityNames[r], () => C("gear_rarity_" + rr)); }
        }

        private void StatArenas(VisualElement p)
        {
            foreach (ArenaData a0 in WorldCatalog.Arenas)
            {
                ArenaData a = a0; var card = new VisualElement(); card.AddToClassList("ind-card"); p.Add(card); card.Add(L(a.name, "ind-card__title"));
                Label l1 = L("", "ind-card__line"), l2 = L("", "ind-card__line"), l3 = L("", "ind-muted"); card.Add(l1); card.Add(l2); card.Add(l3);
                pageLive.Add(() =>
                {
                    if (!WorldRuntime.IsUnlocked(a.id)) { SetText(l1, "Locked"); SetText(l2, ""); SetText(l3, ""); return; }
                    SavedArenaStats s = WorldRuntime.Progress(a.id).stats;
                    SetText(l1, N(WorldRuntime.TotalKills(a.id)) + " kills · mastery " + WorldRuntime.MasteryLevel(a.id) + " · " + UiFormat.Duration(s.activeSeconds) + " active");
                    SetText(l2, "Money " + N(s.money) + " · damage " + N(s.damageDealt) + " · deaths " + s.deaths);
                    SetText(l3, s.recSampleSeconds > 0d ? "Recorded rates (from " + UiFormat.Duration(s.recSampleSeconds) + " of play): " + s.recKillsPerMinute.ToString("0.0", Inv) + " kills/min, " + N(s.recMoneyPerMinute) + " money/min" : "No measured rates recorded yet.");
                });
            }
        }

        private void StatSkills(VisualElement p)
        {
            StRow(p, "Total skill levels", () => M("skill_levels_total")); StRow(p, "Skills at level 10+", () => M("skills_at_10")); StRow(p, "Skills at level 50+", () => M("skills_at_50"));
            foreach (SkillDefinition s0 in SkillCatalog.All) { SkillDefinition s = s0; if (!s.Active) continue; StRow(p, s.Name, () => "level " + ProgressionRuntime.Skills.Level(s)); }
        }

        private void StatIndustry(VisualElement p)
        {
            foreach (string k0 in IndCounters) { string k = k0; StRow(p, IndNames[k], () => UiFormat.Number(IndustryRuntime.Count(k))); }
        }

        private void StatPets(VisualElement p)
        {
            StRow(p, "Pets found", () => C("pets_found")); StRow(p, "Species discovered", () => ExtendedRuntime.Pets.DiscoveredCount + " / " + PetCatalog.All.Count); StRow(p, "Highest pet level", () => M("pet_level_max")); StRow(p, "Evolutions", () => M("pet_evolutions"));
            StRow(p, "Pet Essence held", () => UiFormat.Number(ExtendedRuntime.Pets.Essence)); StRow(p, "Kills assisted by pets", () => C("pet_assisted_kills"));
        }

        private void StatChallenges(VisualElement p)
        {
            StRow(p, "Tiers cleared", () => C("challenges_completed") + " / " + (ChallengeCatalog.All.Count * ChallengeCatalog.Tiers.Length));
            foreach (ChallengeDef d0 in ChallengeCatalog.All) { ChallengeDef d = d0; StRow(p, d.name, () => { ChallengeRecord r = ChallengeRuntime.Record(d.id); return r.attempts + " attempts · " + r.completions + " cleared"; }); }
        }

        // Player-facing names for the extended counters. Every known counter is listed even at zero (a missing value means "nothing yet", never "hidden").
        private static readonly string[][] CounterLabels =
        {
            new[] { "kills_session", "Enemies defeated" }, new[] { "boss_kills_session", "Bosses defeated" }, new[] { "crits", "Critical hits" },
            new[] { "money_kills", "Money earned from defeated enemies" }, new[] { "weapons_found", "Weapons found" }, new[] { "gear_found", "Gear pieces found" },
            new[] { "gear_sold", "Gear sold" }, new[] { "gear_salvaged", "Gear salvaged" }, new[] { "gear_enhancements", "Enhancements performed" },
            new[] { "gear_rank_best", "Highest enhancement rank" }, new[] { "pets_found", "Pets found" }, new[] { "pet_assisted_kills", "Kills assisted by pets" },
            new[] { "consumables_used", "Consumables used" }, new[] { "shop_purchases", "Shop purchases" }, new[] { "expansions_bought", "Inventory expansions bought" },
            new[] { "challenges_completed", "Challenge tiers cleared" },
        };
        private static readonly string[] RarityLabel = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };

        /// <summary>Readable name of a counter key ("kills_session" becomes "Enemies defeated"; unknown keys are capitalised word by word).</summary>
        public static string CounterName(string key)
        {
            foreach (string[] c in CounterLabels) if (c[0] == key) return c[1];
            if (key.StartsWith("gear_rarity_") && int.TryParse(key.Substring(12), out int r) && r >= 0 && r < RarityLabel.Length) return RarityLabel[r] + " or better gear found";
            string t = key.Replace('_', ' ').Replace(" session", "").Trim();
            return t.Length == 0 ? key : char.ToUpperInvariant(t[0]) + t.Substring(1);
        }

        private void StatLifetime(VisualElement p)
        {
            p.Add(Hint("Totals for this character across every session. Counters that have not started yet show 0."));
            StRow(p, "Enemies defeated", () => M("kills_total")); StRow(p, "Boss clears", () => M("boss_clears_total"));
            var shown = new HashSet<string> { "kills_session", "boss_kills_session" };
            foreach (string[] c in CounterLabels) { if (shown.Contains(c[0])) continue; string k = c[0]; shown.Add(k); StRow(p, c[1], () => UiFormat.Number(ExtendedRuntime.Counter(k))); }
            var extra = new List<string>();
            foreach (string k in ExtendedRuntime.Lifetime.Keys) if (!shown.Contains(k) && !k.EndsWith("_session")) extra.Add(k);
            extra.Sort(StringComparer.Ordinal);
            foreach (string k0 in extra) { string k = k0; StRow(p, CounterName(k), () => UiFormat.Number(ExtendedRuntime.Counter(k))); }
        }

        private void StatSession(VisualElement p)
        {
            p.Add(Hint("Counts since you started this play session. They reset every time the game starts; lifetime totals are on the Lifetime tab."));
            StRow(p, "Session length", () => UiFormat.Duration(ExtendedRuntime.SessionSeconds));
            var shown = new HashSet<string>();
            foreach (string[] c in CounterLabels) { string k = c[0]; shown.Add(k); StRow(p, c[1], () => UiFormat.Number(ExtendedRuntime.SessionCounter(k))); }
            var extra = new List<string>();
            foreach (string k in ExtendedRuntime.Session.Keys) if (!shown.Contains(k)) extra.Add(k);
            extra.Sort(StringComparer.Ordinal);
            foreach (string k0 in extra) { string k = k0; StRow(p, CounterName(k), () => UiFormat.Number(ExtendedRuntime.SessionCounter(k))); }
        }

        // ======================================================================= Milestones (internal id: endgame)
        private string egTab = "milestones"; private int egFilter;
        private static string SuggestionIcon(string page)
        {
            switch (page) { case "character": return "level"; case "talents": return "skills"; case "pets": return "pet"; case "equipment": return "chestplate"; case "bestiary": return "target"; case "collections": return "trophy"; case "arenas": return "arenas"; case "challenges": return "challenges"; case "shop": return "coin"; default: return "star"; }
        }

        private void BuildEndgamePage(VisualElement root)
        {
            ExtReset(); var eg = ExtendedRuntime.Endgame;
            Header(root, "Long-term goals that never reset anything. Milestones pay permanent bonuses; suggestions are optional pointers.");
            var th = new VisualElement(); th.style.flexShrink = 0f; root.Add(th);
            MakeTabs(th, egTab, id => egTab = id, "milestones", "Milestones", "titles", "Titles", "suggestions", "Suggestions");
            var sc = PageScroll(root);
            if (egTab == "titles") { BuildTitlePicker(sc); return; }
            if (egTab == "suggestions") { BuildSuggestionCards(sc); return; }
            var sum = UiKit.MakeCard(); sc.Add(sum); var l = UiCards.LabeledBar(out Label ll, out Label lr, out UiCards.Bar bar, 8f, UiCards.Gold); sum.Add(l);
            pageLive.Add(() => { SetText(ll, "Milestones completed"); SetText(lr, eg.DoneCount + " / " + EndgameState.Defs.Count); bar.Set(EndgameState.Defs.Count > 0 ? (double)eg.DoneCount / EndgameState.Defs.Count : 0d); });
            var tb = Toolbar(sc); CycleButton(tb, "Show: ", new[] { "All", "In progress", "Completed" }, () => egFilter, v => egFilter = v, () => Rebuild());
            foreach (EndgameDef d0 in EndgameState.Defs)
            {
                EndgameDef d = d0; bool doneNow = eg.IsDone(d.id);
                if (egFilter == 1 && doneNow || egFilter == 2 && !doneNow) continue;
                var card = new VisualElement(); card.AddToClassList("uc-card"); card.style.flexShrink = 0f; card.style.marginBottom = 6; sc.Add(card);
                var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; card.Add(head);
                var tile = UiCards.IconTile("trophy", 40f); tile.style.marginRight = 10; head.Add(tile);
                var col = new VisualElement(); col.style.flexGrow = 1f; col.style.flexShrink = 1f; head.Add(col);
                Label t = L("", "uc-card__title"); col.Add(t); var desc = L(d.description, "ind-l2"); desc.style.whiteSpace = WhiteSpace.Normal; col.Add(desc);
                var rw = new VisualElement(); rw.AddToClassList("uc-row"); card.Add(rw); rw.Add(UiCards.RewardChip("star", d.statText + " (permanent)", doneNow)); if (d.title != null) rw.Add(UiCards.RewardChip("trophy", "Title: " + ExtendedRuntime.Titles.NameOf(d.title), doneNow));
                var bars = new List<UiCards.Bar>(); var lefts = new List<Label>(); var rights = new List<Label>();
                foreach (EndgameReq r in d.reqs) { var lb = UiCards.LabeledBar(out Label a1, out Label b1, out UiCards.Bar br, 6f); lb.style.marginTop = 4; card.Add(lb); lefts.Add(a1); rights.Add(b1); bars.Add(br); }
                pageLive.Add(() =>
                {
                    bool done = eg.IsDone(d.id); SetText(t, d.name + (done ? "  \u2713 Complete" : "")); t.style.color = done ? UiCards.Gold : Color.white; UiCards.SetBorder(card, done ? new Color(0.59f, 0.47f, 0.16f) : new Color(0.24f, 0.30f, 0.39f));
                    for (int i = 0; i < d.reqs.Length; i++) { double cur = ExtendedRuntime.Metric(d.reqs[i].metric), tg = Math.Max(1d, d.reqs[i].target); SetText(lefts[i], d.reqs[i].text); SetText(rights[i], UiFormat.Number(Math.Min(cur, tg)) + " / " + UiFormat.Number(tg)); bars[i].Set(Math.Min(1d, cur / tg)); }
                });
            }
        }

        private void BuildSuggestionCards(VisualElement sc)
        {
            sc.Add(Hint("Not quests: these are just things the game can see are available to you right now."));
            var box = new VisualElement(); sc.Add(box); string shown = null; var lines = new List<string>(); var go = new List<string>();
            pageLive.Add(() =>
            {
                lines.Clear(); go.Clear(); BuildSuggestions(lines, go); string key = string.Join("|", lines); if (key == shown) return; shown = key; box.Clear();
                if (lines.Count == 0) box.Add(UiKit.MakeEmptyState("check", "Nothing pending", "Pick a long-term goal from the milestones."));
                for (int i = 0; i < lines.Count; i++)
                {
                    string target = go[i]; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.minHeight = 48; row.style.flexShrink = 0f; row.style.alignItems = Align.Center;
                    var ic = UiCards.IconTile(SuggestionIcon(target), 32f); ic.style.marginRight = 8; row.Add(ic);
                    var tl = L(lines[i], "ind-l1"); tl.style.whiteSpace = WhiteSpace.Normal; tl.style.flexGrow = 1f; tl.style.flexShrink = 1f; row.Add(tl); row.Add(Btn("Go", () => NavigateTo(target), ButtonKind.Secondary)); box.Add(row);
                }
            });
        }

        private void BuildTitlePicker(VisualElement sc)
        {
            sc.Add(Hint("Titles are cosmetic and show next to your name. Locked titles show how to earn them."));
            var ts = ExtendedRuntime.Titles; var cur = UiKit.MakeCard(); sc.Add(cur); Label curL = L("", "ind-l1"); cur.Add(curL);
            var rm = Btn("Remove title", () => { ts.Select(null); Rebuild(); }, ButtonKind.Secondary); cur.Add(rm);
            SetText(curL, "Current title: " + (ts.Selected != null ? ts.NameOf(ts.Selected) : "none")); rm.style.display = ts.Selected != null ? DisplayStyle.Flex : DisplayStyle.None;
            var list = new List<TitleDef>(ts.All); list.Sort((x, y) => { bool ux = ts.IsUnlocked(x.id), uy = ts.IsUnlocked(y.id); if (ux != uy) return ux ? -1 : 1; return string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase); });
            sc.Add(Section("Unlocked " + ts.UnlockedCount + " / " + list.Count));
            foreach (TitleDef td0 in list)
            {
                TitleDef td = td0; bool unl = ts.IsUnlocked(td.id), sel = ts.Selected == td.id;
                var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.flexShrink = 0f; row.style.minHeight = 48; row.style.alignItems = Align.Center; if (!unl) row.AddToClassList("ind-row--locked");
                var ic = UiCards.IconTile(unl ? "trophy" : "lock", 32f); ic.style.marginRight = 8; row.Add(ic);
                Stack(row, td.name, out Label a, out Label b); b.text = unl ? (sel ? "Equipped" : "Unlocked") : "Locked \u2014 " + td.source; if (sel) a.style.color = UiCards.Gold;
                if (unl) row.Add(Btn(sel ? "Remove" : "Equip", () => { ts.Select(sel ? null : td.id); Rebuild(); }, sel ? ButtonKind.Secondary : ButtonKind.Primary));
                sc.Add(row);
            }
        }

        private void BuildSuggestions(List<string> lines, List<string> go)
        {
            if (ProgressionRuntime.Attributes.Unspent > 0) { lines.Add(ProgressionRuntime.Attributes.Unspent + " unspent attribute point(s)."); go.Add("character"); }
            if (ProgressionRuntime.Talents.Available > 0) { lines.Add(ProgressionRuntime.Talents.Available + " unspent talent point(s)."); go.Add("talents"); }
            var ps = ExtendedRuntime.Pets; if (ps.Pets.Count > ps.ActiveIds.Count && ps.ActiveIds.Count < ps.UnlockedSlots) { lines.Add("You have an empty pet slot and pets in storage."); go.Add("pets"); }
            int empty = 10 - ExtendedRuntime.EquippedSlotCount(); if (empty > 0 && ExtendedRuntime.Gear.Count > 0) { lines.Add(empty + " equipment slot(s) are empty and you carry gear."); go.Add("equipment"); }
            if (ExtendedRuntime.Equipment != null && ExtendedRuntime.Equipment.Slots.SecondaryWeapon == null) { lines.Add("No secondary weapon equipped."); go.Add("equipment"); }
            BestiaryEntry near = null; double bestFrac = 0d; var ms = ExtendedRuntime.Mastery;
            foreach (BestiaryEntry e in ms.Entries) { long n = ms.NextThreshold(e); if (n <= 0) continue; double f = (double)ms.Kills(e) / n; if (f > bestFrac && f < 1d) { bestFrac = f; near = e; } }
            if (near != null && bestFrac >= 0.5d) { lines.Add(near.name + ": " + UiFormat.Percent(bestFrac) + " of the way to the next mastery milestone."); go.Add("bestiary"); }
            foreach (CollectionCategory c in ExtendedRuntime.Collections.Categories) { ExtendedRuntime.Collections.Progress(c.id, out int h, out int t); if (t > 0 && h < t && (double)h / t >= 0.2d) { double next = 0d; foreach (double m in CollectionState.Milestones) if ((double)h / t < m) { next = m; break; } if (next > 0d && next * t - h <= 3d) { lines.Add(c.name + " collection is " + (int)Math.Ceiling(next * t - h) + " entries from its next milestone."); go.Add("collections"); break; } } }
            foreach (ArenaData a in WorldCatalog.Arenas) if (!WorldRuntime.IsUnlocked(a.id)) { lines.Add("Next arena to unlock: " + a.name + "."); go.Add("arenas"); break; }
            int avail = 0; foreach (ChallengeDef d in ChallengeCatalog.All) if (ChallengeRuntime.Unlocked(d, out _) && !ChallengeRuntime.TierCleared(d.id, 0)) avail++;
            if (avail > 0) { lines.Add(avail + " challenge(s) available with an uncleared first tier."); go.Add("challenges"); }
            if (ExtendedRuntime.Gear.Used >= ExtendedRuntime.Gear.Capacity - 3 && ExtendedRuntime.Shop.Expansions < ShopState.MaxExpansions) { lines.Add("Inventory is nearly full. Sell, salvage or buy an expansion."); go.Add("shop"); }
        }
    }
}
