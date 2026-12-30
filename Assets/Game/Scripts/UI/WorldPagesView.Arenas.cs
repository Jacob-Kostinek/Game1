using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class WorldPagesView
    {
        private string selectedArena;
        private string arenaTab = "overview";
        private string arenaMode = "arenas";
        private bool sliderDragging;

        private void BuildArenas(VisualElement root)
        {
            // one slim top bar instead of a heading and a paragraph: view switch on the left, money on the right
            var bar = new VisualElement(); bar.AddToClassList("wp-topbar");
            var modes = new UiTabs(); modes.AddToClassList("wp-topbar__tabs");
            modes.Add("arenas", "Arenas"); modes.Add("compare", "Compare");
            modes.Select(arenaMode, false);
            modes.Changed += id => { arenaMode = id; Build(); };
            bar.Add(modes);
            var hint = UiKit.MakeLabel("Fixed enemy strength per arena: it never scales to you.", "wp-topbar__hint");
            UiKit.Tip(hint, () => "Each arena has fixed enemy strength and never scales to you. The newest arena is not always the best place to farm.");
            bar.Add(hint);
            bar.Add(UiKit.MakeLabel("Money " + N(Money), "wp-topbar__money"));
            root.Add(bar);

            if (arenaMode == "compare") { BuildCompare(root); return; }

            var split = new VisualElement(); split.AddToClassList("wp-split");

            // ---- left panel: dimension, arena list
            var side = new VisualElement(); side.AddToClassList("wp-side");
            side.Add(UiKit.MakeLabel("DIMENSION", "wp-side__label"));
            WorldCatalog.TryArena(selectedArena, out ArenaData selArena);
            string dimId = selArena != null ? selArena.dimensionId : WorldCatalog.GrasslandsId;
            WorldCatalog.TryDimension(dimId, out DimensionData dim);
            var chips = new VisualElement(); chips.style.flexDirection = FlexDirection.Row; chips.style.flexWrap = UnityEngine.UIElements.Wrap.Wrap; chips.style.flexShrink = 0f; chips.style.marginBottom = 4f;
            foreach (DimensionData dd in WorldCatalog.Dimensions)
            {
                string did = dd.id; bool entered = DimensionEntered(dd);
                Button chip = UiKit.MakeButton(dd.name, () => { List<ArenaData> list = WorldCatalog.ArenasOf(did); if (list.Count > 0) { selectedArena = list[0].id; Build(); } }, did == dimId ? ButtonKind.Primary : ButtonKind.Ghost);
                chip.style.marginRight = 3f; chip.style.marginBottom = 3f; chip.style.opacity = entered ? 1f : 0.55f; chips.Add(chip);
            }
            side.Add(chips);
            var dimRow = new VisualElement(); dimRow.AddToClassList("wp-dim");
            dimRow.Add(UiKit.MakeLabel(dim != null ? dim.name : "Grasslands", "wp-dim__name"));
            dimRow.Add(UiKit.MakeLabel(WorldRuntime.UnlockedArenaCount(dimId) + "/" + WorldCatalog.ArenasOf(dimId).Count + " arenas", "wp-dim__count"));
            side.Add(dimRow);
            side.Add(UiKit.MakeLabel("ARENAS", "wp-side__label"));
            foreach (ArenaData a in WorldCatalog.ArenasOf(dimId)) side.Add(BuildArenaRow(a));
            split.Add(side);

            // ---- right panel
            var main = new VisualElement(); main.AddToClassList("wp-main");
            if (WorldCatalog.TryArena(selectedArena, out ArenaData sel)) BuildArenaDetail(main, sel);
            split.Add(main);
            root.Add(split);
        }

        private VisualElement BuildArenaRow(ArenaData a)
        {
            bool unlocked = WorldRuntime.IsUnlocked(a.id), current = a.id == WorldRuntime.CurrentArenaId;
            var row = new VisualElement(); row.AddToClassList("wp-arena");
            if (a.id == selectedArena) row.AddToClassList("wp-arena--selected");
            if (!unlocked) row.AddToClassList("wp-arena--locked");
            row.Add(UiKit.MakeLabel((WorldCatalog.ArenasOf(a.dimensionId).IndexOf(a) + 1).ToString(), "wp-arena__idx"));
            row.Add(UiKit.MakeLabel(a.name, "wp-arena__name"));
            bool bossDone = a.bossId != null && WorldRuntime.IsBossDefeated(a.bossId);
            if (bossDone) row.Add(UiKit.MakeLabel("Boss \u2713", "wp-arena__boss"));
            row.Add(UiKit.MakeLabel(current ? "Current" : unlocked ? "M" + WorldRuntime.MasteryLevel(a.id) : "Locked", "wp-arena__tag", current ? "wp-arena__tag--current" : "wp-arena__tag--plain"));
            string id = a.id;
            row.RegisterCallback<ClickEvent>(e => { selectedArena = id; Build(); });
            string tip = a.name + "\nEnemies: " + N(a.enemyHealth) + " health, " + N(a.enemyDamage) + " damage, " + N(a.moneyPerKill) + " money per kill" + (unlocked ? "\nMastery level " + WorldRuntime.MasteryLevel(a.id) : "\nUnlock cost " + N(a.unlockCost));
            UiKit.Tip(row, () => tip);
            return row;
        }

        // ------------------------------------------------------------------ detail

        private static VisualElement Tile(string label, string value, string tooltip = null)
        {
            var t = new VisualElement(); t.AddToClassList("wp-tile");
            t.Add(UiKit.MakeLabel(label, "wp-tile__label"));
            t.Add(UiKit.MakeLabel(value, "wp-tile__value"));
            if (!string.IsNullOrEmpty(tooltip)) UiKit.Tip(t, () => tooltip);
            return t;
        }

        private void BuildArenaDetail(VisualElement main, ArenaData a)
        {
            bool unlocked = WorldRuntime.IsUnlocked(a.id), current = a.id == WorldRuntime.CurrentArenaId;
            string id = a.id;

            // ---- landscape strip: the dimension's theme, varied per arena (procedural illustration, not painted art)
            if (WorldCatalog.TryDimension(a.dimensionId, out DimensionData artDim)) main.Add(new DimensionArt(artDim, 64f, a.index));

            // ---- header: name, state, the one action
            var head = new VisualElement(); head.AddToClassList("wp-head");
            head.Add(UiKit.MakeLabel(a.name, "wp-head__name"));
            head.Add(UiKit.MakeLabel(current ? "Current arena" : unlocked ? "Unlocked" : "Locked", "wp-chip", current ? "wp-chip--good" : unlocked ? "wp-chip--plain" : "wp-chip--warn"));
            head.Add(UiKit.MakeLabel((a.halfSize * 2f).ToString("0") + " x " + (a.halfSize * 2f).ToString("0") + " m", "wp-head__size"));
            var spacer = new VisualElement(); spacer.style.flexGrow = 1f; head.Add(spacer);
            if (unlocked)
            {
                var travel = UiKit.MakeButton(current ? "You are here" : "Travel here", () => TryTravel(id), ButtonKind.Primary);
                travel.SetEnabled(!current && WorldRuntime.IsDimensionPlayable(a.dimensionId));
                head.Add(travel);
            }
            else
            {
                List<RequirementStatus> reqs = WorldRuntime.Evaluate(a);
                bool allMet = true; foreach (RequirementStatus r in reqs) if (!r.met) allMet = false;
                bool afford = Money >= a.unlockCost;
                var buy = UiKit.MakeButton("Unlock \u2022 " + N(a.unlockCost), () =>
                {
                    if (WorldRuntime.TryUnlock(id, out string why)) { InfinityForge.Audio.AudioService.Instance?.Play(InfinityForge.Audio.SoundId.WorldUnlock); UiOverlay.Notify("unlock:" + id, a.name + " unlocked", "You can travel there now.", NotificationKind.Major, NotificationPriority.High, "arenas"); }
                    else UiOverlay.Error(why);
                }, ButtonKind.Primary);
                buy.SetEnabled(allMet && afford && WorldRuntime.IsDimensionPlayable(a.dimensionId));
                string why2 = !allMet ? "Meet every requirement below first." : !afford ? "You need more money (" + N(Money) + " of " + N(a.unlockCost) + ")." : null;
                if (why2 != null) UiKit.Tip(buy, () => why2);
                head.Add(buy);
            }
            main.Add(head);

            // ---- compact summary grid
            WorldRuntime.ArenaMultipliers(a, out double mm, out double mx, out double ml);
            var tiles = new VisualElement(); tiles.AddToClassList("wp-tiles");
            int cap = unlocked ? WorldRuntime.Capacity(a) : a.startPopulation, selPop = unlocked ? WorldRuntime.SelectedPopulation(a) : a.startPopulation;
            tiles.Add(Tile("Population", selPop + " / " + cap, "Selected / purchased capacity"));
            tiles.Add(Tile("Respawn", WorldRuntime.RespawnSeconds(a).ToString("0.0#") + " s", "Delay before a defeated enemy is replaced (after upgrades)"));
            tiles.Add(Tile("Enemy HP", N(a.enemyHealth), "Swarmer health; other species scale from it"));
            tiles.Add(Tile("Damage / hit", N(a.enemyDamage)));
            tiles.Add(Tile("Money / kill", N(a.moneyPerKill), "Base combat money per Swarmer before your bonuses"));
            tiles.Add(Tile("XP / kill", N(a.xpPerKill)));
            tiles.Add(Tile("Mastery", unlocked ? "Lv. " + WorldRuntime.MasteryLevel(a.id) : "-", "Arena mastery level (cap " + WorldTuning.MasteryCap + ")"));
            tiles.Add(Tile("Lifetime kills", N(WorldRuntime.TotalKills(a.id))));
            main.Add(tiles);

            if (!unlocked)
            {
                // locked: requirements instead of management tabs
                var scroll = MakeContentScroll(main);
                VisualElement req = Card("Unlock requirements");
                foreach (RequirementStatus r in WorldRuntime.Evaluate(a)) req.Add(RequirementRow(r));
                req.Add(Row("Cost (once, permanent)", N(a.unlockCost) + " money" + (Money >= a.unlockCost ? "" : "  (you have " + N(Money) + ")")));
                scroll.Add(req);
                BuildEnemiesAndLoot(scroll, a, true);
                return;
            }

            var tabs = new UiTabs(); tabs.AddToClassList("wp-tabs");
            string[] ids = { "overview", "population", "upgrades", "mastery", "statistics", "enemies" };
            string[] names = { "Overview", "Population", "Upgrades", "Mastery", "Statistics", "Enemies and Loot" };
            for (int i = 0; i < ids.Length; i++) tabs.Add(ids[i], names[i]);
            tabs.Select(arenaTab, false);
            tabs.Changed += t => { arenaTab = t; Build(); };
            main.Add(tabs);

            VisualElement body = MakeContentScroll(main);
            switch (arenaTab)
            {
                case "population": BuildPopulation(body, a); break;
                case "upgrades": BuildUpgrades(body, a); break;
                case "mastery": BuildMastery(body, a); break;
                case "statistics": BuildStatistics(body, a); break;
                case "enemies": BuildEnemiesAndLoot(body, a, false); break;
                default: BuildOverview(body, a); break;
            }
        }

        /// <summary>The ONE scroll area of the right panel: the header, summary and tabs above it stay visible.</summary>
        private VisualElement MakeContentScroll(VisualElement main)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("wp-content");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            activeScroll = scroll;
            main.Add(scroll);
            return scroll.contentContainer;
        }

        private void TryTravel(string arenaId)
        {
            ArenaDirector d = ArenaDirector.Instance;
            if (d == null) { UiOverlay.Error("The arena is not ready."); return; }
            TravelResult r = d.RequestTravel(arenaId, false, out string message);
            switch (r)
            {
                case TravelResult.Ok: ClosePages(); break;
                case TravelResult.NeedsConfirmation:
                    UiOverlay.Confirm("Items on the ground", message, "Travel anyway", false, () =>
                    {
                        TravelResult r2 = d.RequestTravel(arenaId, true, out string m2);
                        if (r2 == TravelResult.Ok) ClosePages(); else UiOverlay.Error(m2);
                    });
                    break;
                default: UiOverlay.Error(message); break;
            }
        }

        // ------------------------------------------------------------------ tabs

        private void BuildOverview(VisualElement body, ArenaData a)
        {
            var intro = new VisualElement(); intro.AddToClassList("wp-intro");
            intro.Add(Wrap(a.description + (a.theme != null && !string.IsNullOrEmpty(a.theme.flavour) ? "  " + a.theme.flavour : ""), "text", "text--small", "text--muted"));
            intro.Add(Wrap("Recommended (advisory): about " + N(a.RecommendedDps) + " damage per second and " + N(a.RecommendedEffectiveHealth) + " effective health. You can enter earlier; enemies never change.", "text", "text--small", "text--muted"));
            body.Add(intro);

            var cols = new VisualElement(); cols.AddToClassList("wp-cols");
            VisualElement c = Card("Enemies and rewards (fixed)"); c.AddToClassList("wp-col");
            c.Add(Row("Enemy health (Swarmer)", N(a.enemyHealth)));
            c.Add(Row("Enemy damage per hit", N(a.enemyDamage)));
            c.Add(Row("Combat money per kill", N(a.moneyPerKill)));
            c.Add(Row("Character XP per kill", N(a.xpPerKill)));
            c.Add(Row("Equipment drop chance", Pct(a.dropChance)));
            c.Add(Row("Item level range", a.itemLevelMin + " to " + a.itemLevelMax));
            c.Add(Row("Base respawn delay", a.respawnSeconds.ToString("0.##") + " s"));
            WorldRuntime.ArenaMultipliers(a, out double mm, out double mx, out double ml);
            c.Add(Row("Your bonuses", "money +" + Pct(mm - 1d) + ", XP +" + Pct(mx - 1d) + ", loot +" + Pct(ml - 1d)));
            cols.Add(c);

            VisualElement p = Card("Progress here"); p.AddToClassList("wp-col");
            p.Add(Row("Mastery level", WorldRuntime.MasteryLevel(a.id) + " / " + WorldTuning.MasteryCap));
            p.Add(Row("Enemies defeated", N(WorldRuntime.TotalKills(a.id))));
            if (a.bossId != null && BossCatalog.TryGet(a.bossId, out BossData b))
                p.Add(Row("Boss", b.name + (WorldRuntime.IsBossDefeated(b.id) ? " (defeated)" : " (not defeated)")));
            ArenaDirector d = ArenaDirector.Instance;
            if (d != null && d.ActiveArena != null && d.ActiveArena.id == a.id)
            {
                p.Add(Row("Alive now", d.AliveNormalBudget + " (selected " + d.SelectedPopulation + ")"));
                if (d.AliveElites + d.AliveRares + d.AliveMinibosses > 0) p.Add(Row("Special enemies", d.AliveElites + " elite, " + d.AliveRares + " rare, " + d.AliveMinibosses + " miniboss"));
            }
            cols.Add(p);
            body.Add(cols);
        }

        private void BuildPopulation(VisualElement body, ArenaData a)
        {
            int ranks = WorldRuntime.UpgradeRank(a.id, UpgradeIds.Population);
            UpgradeDef def; ArenaRules.TryUpgrade(UpgradeIds.Population, out def);
            int capacity = WorldRuntime.Capacity(a), selected = WorldRuntime.SelectedPopulation(a), maxRanks = ArenaRules.MaxRanks(def, a);
            VisualElement c = Card("How many enemies at once");
            var help = Wrap("Choose how many enemies fight you at once, up to your purchased capacity. Lowering it lets living enemies die naturally (no free kills); raising it spawns more gradually. Raise the capacity in the Upgrades tab.", "text", "text--small", "text--muted");
            c.Add(help);

            var slider = new SliderInt(1, Mathf.Max(1, capacity)) { value = selected, showInputField = true };
            slider.AddToClassList("wp-slider");
            slider.RegisterCallback<PointerDownEvent>(_ => sliderDragging = true, TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerUpEvent>(_ => { sliderDragging = false; dirty = true; }, TrickleDown.TrickleDown);
            slider.RegisterCallback<PointerCaptureOutEvent>(_ => { sliderDragging = false; dirty = true; });
            slider.RegisterValueChangedCallback(e => WorldRuntime.SetSelectedPopulation(a, e.newValue));
            c.Add(slider);
            body.Add(c);

            var cols = new VisualElement(); cols.AddToClassList("wp-cols");
            VisualElement left = Card("Capacity"); left.AddToClassList("wp-col");
            left.Add(Row("Starting population", a.startPopulation.ToString()));
            left.Add(Row("Purchased capacity", capacity + "  (" + ranks + " / " + maxRanks + " upgrades)"));
            left.Add(Row("Selected", selected.ToString()));
            left.Add(Row("Technical safety limit", WorldTuning.TechnicalPopulationLimit + " (design limit, not measured)"));
            cols.Add(left);
            VisualElement right = Card("Right now"); right.AddToClassList("wp-col");
            ArenaDirector d = ArenaDirector.Instance;
            bool here = d != null && d.ActiveArena != null && d.ActiveArena.id == a.id;
            if (here) { right.Add(Row("Alive now", d.AliveNormalBudget.ToString())); right.Add(Row("Waiting to respawn", d.PendingRespawns.ToString())); }
            else right.Add(Row("Alive now", "travel here to see"));
            double perMinute = selected * 60d / Math.Max(0.01f, WorldRuntime.RespawnSeconds(a));
            right.Add(Row("Replacement ceiling (estimate)", N(perMinute) + " per minute at most"));
            cols.Add(right);
            body.Add(cols);
        }

        private void BuildUpgrades(VisualElement body, ArenaData a)
        {
            // all seven upgrades as compact rows, with the real before-and-after values; descriptions are in the hover tooltip
            var list = new VisualElement(); list.AddToClassList("upg-list");
            var head = new VisualElement(); head.AddToClassList("upg-head");
            head.Add(UiKit.MakeLabel("Upgrade", "upg-head__id")); head.Add(UiKit.MakeLabel("Now \u2192 next rank", "upg-head__effect")); head.Add(UiKit.MakeLabel("Cost", "upg-head__buy"));
            list.Add(head);
            foreach (UpgradeDef def in ArenaRules.Upgrades) list.Add(UiUpgradeRow.Create(BuildUpgradeRowData(def, a)));
            body.Add(list);
            body.Add(Wrap("Permanent for this arena, paid with money only. Hover a row for details.", "text", "text--small", "text--muted"));
        }

        private UpgradeRowData BuildUpgradeRowData(UpgradeDef def, ArenaData a)
        {
            int rank = WorldRuntime.UpgradeRank(a.id, def.id), max = ArenaRules.MaxRanks(def, a);
            var d = new UpgradeRowData { icon = def.icon, name = def.name, rankText = "Rank " + rank + " / " + max, maxed = rank >= max, tooltip = def.description + "\nNow: " + ArenaRules.EffectText(def, a, rank) };
            d.currentText = ShortEffect(def, a, rank);
            if (d.maxed) return d;
            double cost = ArenaRules.Cost(def, a, rank);
            d.nextText = ShortEffect(def, a, rank + 1);
            d.deltaText = EffectDelta(def, a, rank);
            d.costText = N(cost);
            d.affordable = Money >= cost;
            d.tooltip += "\nAfter rank " + (rank + 1) + ": " + ArenaRules.EffectText(def, a, rank + 1) + "\nCost: " + N(cost) + " money";
            if (!d.affordable) d.blockedReason = "You need " + N(cost - Money) + " more money.";
            string arenaId = a.id, upId = def.id;
            d.onBuy = () => { if (!WorldRuntime.TryBuyUpgrade(arenaId, upId, out string why)) { if (why == "Not enough money.") UiOverlay.InsufficientFunds(); else UiOverlay.Error(why); } };
            return d;
        }

        /// <summary>The effect value without its unit, for the compact "now -> next" cell.</summary>
        private static string ShortEffect(UpgradeDef def, ArenaData a, int ranks)
        {
            double v = ArenaRules.EffectValue(def, a, ranks);
            switch (def.id)
            {
                case UpgradeIds.Population: return ((int)v).ToString();
                case UpgradeIds.Respawn: return v.ToString("0.00") + " s";
                case UpgradeIds.Elite: case UpgradeIds.Rare: return (v * 100d).ToString("0.##") + "%";
                default: return "+" + (v * 100d).ToString("0.#") + "%";
            }
        }

        /// <summary>The effective improvement of the next rank, from the same rule functions the game uses.</summary>
        private static string EffectDelta(UpgradeDef def, ArenaData a, int rank)
        {
            double d = ArenaRules.EffectValue(def, a, rank + 1) - ArenaRules.EffectValue(def, a, rank);
            switch (def.id)
            {
                case UpgradeIds.Population: return "+" + ((int)Math.Round(d)) + " enemies";
                case UpgradeIds.Respawn: return d.ToString("0.00;-0.00") + " s delay";
                case UpgradeIds.Elite: case UpgradeIds.Rare: return "+" + (d * 100d).ToString("0.##") + " pts of spawns";
                case UpgradeIds.Loot: return "+" + (d * 100d).ToString("0.#") + "% drop chance";
                default: return "+" + (d * 100d).ToString("0.#") + "% " + def.unit.Replace("combat money", "money");
            }
        }

        private void BuildMastery(VisualElement body, ArenaData a)
        {
            ArenaProgress p = WorldRuntime.Progress(a.id);
            int level = ArenaRules.MasteryLevel(p.masteryXp);
            double floor = ArenaRules.MasteryCumulative(level), need = ArenaRules.MasteryXpToNext(level), into = p.masteryXp - floor;
            VisualElement c = Card("Arena mastery");
            c.Add(Wrap("Mastery grows from kills here (elites, rares, minibosses and bosses give much more). It is separate from the global Arena Mastery skill and from purchased upgrades.", "text", "text--small", "text--muted"));
            c.Add(Row("Level", level + " / " + WorldTuning.MasteryCap));
            c.Add(level >= WorldTuning.MasteryCap ? Bar(1f, "Maximum level") : Bar((float)(into / Math.Max(1d, need)), N(into) + " / " + N(need) + " mastery XP"));
            ArenaRules.MasteryBonuses(level, out double m, out double x, out double l);
            c.Add(Row("Combat money", "+" + Pct(m)));
            c.Add(Row("Character XP", "+" + Pct(x)));
            c.Add(Row("Equipment drop chance", "+" + Pct(l)));
            body.Add(c);

            VisualElement ms = Card("Milestones");
            for (int lv = WorldTuning.MasteryMilestoneEvery, i = 0; lv <= WorldTuning.MasteryCap; lv += WorldTuning.MasteryMilestoneEvery, i++)
            {
                Label l2 = Wrap((level >= lv ? "\u2713 " : "   ") + "Level " + lv + ": " + ArenaRules.MasteryMilestoneText(i), "milestone");
                if (level >= lv) l2.AddToClassList("milestone--done");
                ms.Add(l2);
            }
            body.Add(ms);
        }

        private void BuildStatistics(VisualElement body, ArenaData a)
        {
            SavedArenaStats s = WorldRuntime.Progress(a.id).stats;
            VisualElement life = Card("Lifetime (this arena)");
            string[] names = { "Normal", "Elite", "Rare", "Miniboss", "Arena boss", "Dimension boss" };
            for (int i = 0; i < 6; i++) if (s.kills[i] > 0 || i == 0) life.Add(Row("Defeated: " + names[i], N(s.kills[i])));
            life.Add(Row("Combat money earned", N(s.money)));
            life.Add(Row("Character XP earned", N(s.xp)));
            life.Add(Row("Equipment drops", N(s.drops)));
            life.Add(Row("Active time", (s.activeSeconds / 3600d).ToString("0.##") + " h"));
            life.Add(Row("Deaths", N(s.deaths)));
            life.Add(Row("Damage dealt", N(s.damageDealt)));
            life.Add(Row("Damage taken", N(s.damageTaken)));
            life.Add(Row("Highest hit", N(s.highestHit)));
            if (a.bossId != null) { BossProgress b = WorldRuntime.BossState(a.bossId); life.Add(Row("Best boss time", b.bestSeconds > 0d ? b.bestSeconds.ToString("0.0") + " s" : "-")); }
            body.Add(life);

            VisualElement rates = Card("Rates");
            ArenaDirector d = ArenaDirector.Instance;
            bool here = d != null && d.ActiveArena != null && d.ActiveArena.id == a.id;
            if (here && d.Window.HasEnoughData)
            {
                StatsWindow w = d.Window;
                rates.Add(Wrap("This session, last five minutes of active combat here (paused time and menus are not counted). Combat income only: Shooting Range and sales are separate.", "text", "text--small", "text--muted"));
                rates.Add(Row("Kills per minute", w.KillsPerMinute.ToString("0.#")));
                rates.Add(Row("Combat money per minute", N(w.MoneyPerMinute)));
                rates.Add(Row("Character XP per minute", N(w.XpPerMinute)));
                rates.Add(Row("Equipment drops per hour", w.DropsPerHour.ToString("0.#")));
                rates.Add(Row("Average time to kill", w.AverageKillSeconds.ToString("0.0") + " s"));
                rates.Add(Row("Deaths per hour", w.DeathsPerHour.ToString("0.#")));
            }
            else
            {
                rates.Add(Wrap(here ? "Insufficient data. Fight here for about a minute." : "Travel here and fight for about a minute to see session rates.", "text", "text--small"));
                if (s.recSampleSeconds > 0d) rates.Add(Row("Last recorded", N(s.recKillsPerMinute) + " kills/min, " + N(s.recMoneyPerMinute) + " money/min, " + N(s.recXpPerMinute) + " XP/min (" + (s.recSampleSeconds / 60d).ToString("0.#") + " min sample)"));
            }
            body.Add(rates);
        }

        private void BuildEnemiesAndLoot(VisualElement body, ArenaData a, bool locked)
        {
            VisualElement sp = Card("Enemy types in this arena");
            double total = 0d; for (int i = 0; i < 6; i++) total += a.speciesWeights[i];
            for (int i = 0; i < 6; i++)
            {
                if (a.speciesWeights[i] <= 0d) continue;
                SpeciesDef s = Species.All[i];
                sp.Add(Row(s.name + "  (" + Pct(a.speciesWeights[i] / Math.Max(1d, total)) + ")", N(a.enemyHealth * s.hp) + " health, " + N(a.enemyDamage * s.damage) + " damage. " + s.description));
            }
            body.Add(sp);

            int er = WorldRuntime.UpgradeRank(a.id, UpgradeIds.Elite), rr = WorldRuntime.UpgradeRank(a.id, UpgradeIds.Rare);
            ArenaRules.ClassificationProbabilities(er, rr, out double pn, out double pe, out double pr);
            VisualElement cl = Card("Special enemies");
            cl.Add(Wrap("Chosen when an enemy is replaced after a kill (never when you enter or change the population).", "text", "text--small", "text--muted"));
            cl.Add(Row("Elite", Pct(pe) + " of replacements: 5x health, 4x money and XP, 3x loot"));
            cl.Add(Row("Rare", Pct(pr) + " of replacements: 15x health, 12x money and XP, 8x loot"));
            cl.Add(Row("Miniboss", "Rarely, one at a time, separate from the population: 50x health, 40x money and XP, 20x loot"));
            body.Add(cl);

            VisualElement loot = Card("Loot");
            loot.Add(Row("Equipment drop chance", Pct(a.dropChance) + " per normal enemy (before bonuses)"));
            loot.Add(Row("Item level range", a.itemLevelMin + " to " + a.itemLevelMax + "  (item level and rarity are separate)"));
            loot.Add(Row("Rarity", "Same seven rarities and base chances in every arena; elites, rares and bosses improve the odds."));
            {
                double[] baseP = InfinityForge.Progression.ProgressionRuntime.RarityProbabilities(0d);
                double[] yourP = InfinityForge.Progression.ProgressionRuntime.RarityProbabilities(InfinityForge.Progression.ProgressionRuntime.RarityBonus);
                bool differs = InfinityForge.Progression.ProgressionRuntime.RarityBonus > 0.0001d;
                string[] names = System.Enum.GetNames(typeof(InfinityForge.Weapons.Rarity));
                for (int i = 0; i < baseP.Length && i < names.Length; i++)
                    loot.Add(Row("   " + names[i], RarityPct(baseP[i]) + (differs ? "   (" + RarityPct(yourP[i]) + " with your rarity bonus)" : "")));
            }
            if (a.bossId != null && BossCatalog.TryGet(a.bossId, out BossData b)) loot.Add(Row("Boss drops", b.firstClearDrops + " guaranteed on the first clear, " + b.repeatDrops + " on repeats"));
            body.Add(loot);
        }

        /// <summary>Rarity chance as a percentage with enough digits for the very rare tiers (0.001% Divine).</summary>
        private static string RarityPct(double p)
        {
            double v = p * 100d;
            if (v >= 10d) return v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
            if (v >= 1d) return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";
            return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        // ------------------------------------------------------------------ compare

        private void BuildCompare(VisualElement root)
        {
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("pg-scroll"); root.Add(scroll); activeScroll = scroll;
            VisualElement body = scroll.contentContainer; body.AddToClassList("pg-body");
            body.Add(Wrap("Recorded values come from your own play (the last time you farmed there for at least a minute). Nothing is invented: a dash means no recording yet. The last column is an estimate, labelled as such.", "text", "text--small", "text--muted"));

            string[] heads = { "Arena", "Enemy HP", "Damage", "$ / kill", "XP / kill", "Pop. sel/cap", "Rec. DPS", "Mastery", "Rec. $ / min", "Rec. kills / min", "Ceiling $ / min (est.)" };
            var head = new VisualElement(); head.AddToClassList("pg-table-head"); head.style.flexShrink = 0f;
            for (int i = 0; i < heads.Length; i++) { Label h = UiKit.MakeLabel(heads[i], "pg-cell"); if (i == 0) h.AddToClassList("pg-cell--name"); head.Add(h); }
            body.Add(head);

            WorldCatalog.TryArena(selectedArena, out ArenaData cmpSel);
            foreach (ArenaData a in WorldCatalog.ArenasOf(cmpSel != null ? cmpSel.dimensionId : WorldCatalog.GrasslandsId))
            {
                bool unlocked = WorldRuntime.IsUnlocked(a.id);
                SavedArenaStats s = WorldRuntime.Progress(a.id).stats;
                WorldRuntime.ArenaMultipliers(a, out double mm, out double mx, out double ml);
                double ceiling = WorldRuntime.SelectedPopulation(a) * 60d / Math.Max(0.01f, WorldRuntime.RespawnSeconds(a)) * a.moneyPerKill * mm;
                string[] cells =
                {
                    a.name + (unlocked ? "" : " (locked)"), N(a.enemyHealth), N(a.enemyDamage), N(a.moneyPerKill), N(a.xpPerKill),
                    unlocked ? WorldRuntime.SelectedPopulation(a) + "/" + WorldRuntime.Capacity(a) : a.startPopulation + "/-",
                    N(a.RecommendedDps), unlocked ? WorldRuntime.MasteryLevel(a.id).ToString() : "-",
                    s.recSampleSeconds > 0d ? N(s.recMoneyPerMinute) : "\u2014", s.recSampleSeconds > 0d ? s.recKillsPerMinute.ToString("0.#") : "\u2014",
                    unlocked ? N(ceiling) : "\u2014"
                };
                var row = new VisualElement(); row.AddToClassList("pg-row"); row.style.flexShrink = 0f;
                if (!unlocked) row.style.opacity = 0.6f;
                for (int i = 0; i < cells.Length; i++) { Label c = UiKit.MakeLabel(cells[i], "pg-cell"); if (i == 0) c.AddToClassList("pg-cell--name"); row.Add(c); }
                body.Add(row);
            }
        }
    }
}
