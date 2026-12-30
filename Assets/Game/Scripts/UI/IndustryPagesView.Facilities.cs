using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using InfinityForge.Progression;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string miningTab = "operations"; private int miningSel; private int upgradeQty = 1;

        // ================================================================== locked facility screen

        private sealed class FacilityInfo { public string name, headline, description, kind; public string[] unlocks; public string why; }
        private static FacilityInfo InfoOf(string f)
        {
            switch (f)
            {
                case "mining": return new FacilityInfo { name = "Mining Facility", kind = "mining", headline = "Build your first mining operation", description = "Extract raw materials continuously and supply your future manufacturing facilities, even while you are away.", unlocks = new[] { "Your first drill and renewable resource deposits", "Offline resource production", "Better drill tiers, upgrades and extra slots", "Mining skill experience" }, why = "Mined ore, coal, wood and stone feed every production chain, so this is the foundation of all industry." };
                case "manufacturing": return new FacilityInfo { name = "Manufacturing Facility", kind = "manufacturing", headline = "Turn raw materials into goods", description = "Machines smelt, press, draw and assemble materials into refined goods and components, around the clock.", unlocks = new[] { "Smelters, presses, wire mills and assemblers", "Recipe-driven production chains", "Machine priorities and material reserves", "Machine tier upgrades and expansion" }, why = "Refined goods and components are needed for advanced crafting, enhancement, research and automation." };
                default: return new FacilityInfo { name = "Research Laboratory", kind = "research", headline = "Invest in permanent technologies", description = "Spend Research Data and materials on permanent technologies that improve combat, industry, robots, the economy and automation.", unlocks = new[] { "62 technologies in six branches", "Research stations and a queue that also runs offline", "Longer offline production limits", "Support for automation upgrades" }, why = "Research is how production, combat and automation keep improving over hundreds of hours." };
            }
        }

        private void BuildLockedFacility(VisualElement root, string facility, string pageHint)
        {
            FacilityInfo info = InfoOf(facility); FacilityService.Info(facility, out Req[] reqs, out double money, out Cost[] mats);
            Header(root, pageHint);
            var wrap = new VisualElement(); wrap.AddToClassList("ind-right"); wrap.style.flexGrow = 1f; root.Add(wrap);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); head.style.marginBottom = 6; wrap.Add(head);
            Label title = L(info.name, "ind-head2__name"); title.style.marginLeft = 0; head.Add(title); head.Add(Pill("Locked", "ind-pill--warn"));
            var hero = new FacilityPreview(info.kind); hero.AddToClassList("ind-hero"); hero.style.flexGrow = 1f; hero.style.flexShrink = 1f; hero.style.minHeight = 160; hero.style.maxHeight = 380; wrap.Add(hero);
            wrap.Add(L(info.headline, "ind-head2__name")); ((Label)wrap[wrap.childCount - 1]).style.marginLeft = 0;
            wrap.Add(L(info.description, "ind-muted"));
            var cols = new VisualElement(); cols.AddToClassList("ind-two"); cols.style.marginTop = 6; wrap.Add(cols);
            var a = new VisualElement(); cols.Add(a); a.Add(Section("Unlock requirements"));
            foreach (Req q in reqs)
            {
                Req rq = q; var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.flexShrink = 0f; a.Add(row);
                VisualElement line = ReqLine(pageLive, q); line.style.flexGrow = 1f; row.Add(line);
                string page = q.kind == ReqKind.Arena ? "arenas" : q.kind == ReqKind.Facility ? q.id : q.kind == ReqKind.CharacterLevel ? "character" : q.kind == ReqKind.Skill ? "skills" : null;
                if (page != null) { VisualElement lk = Link("Open", () => NavigateTo(page)); lk.style.marginRight = 0; row.Add(lk); pageLive.Add(() => { bool ok = IndustryRuntime.Check(rq, out _); lk.style.display = ok ? DisplayStyle.None : DisplayStyle.Flex; }); }
            }
            if (money > 0d) a.Add(MoneyLine(pageLive, money)); foreach (Cost c in mats) a.Add(CostLine(pageLive, c.id, c.amount, true));
            var b = new VisualElement(); cols.Add(b); b.Add(Section("What you will unlock"));
            foreach (string u in info.unlocks) b.Add(L("\u2022  " + u, "ind-kv__value", "ind-muted")); foreach (VisualElement ch in b.Children()) ch.style.unityTextAlign = TextAnchor.MiddleLeft;
            b.Add(Section("Why it matters")); b.Add(L(info.why, "ind-muted"));
            var actions = new VisualElement(); actions.AddToClassList("ind-actions"); wrap.Add(actions);
            actions.Add(LiveBtn(pageLive, () => "Unlock " + info.name, () => { if (!FacilityService.TryUnlock(facility, out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary,
                () => FacilityService.CanUnlock(facility, out string why) ? null : why));
            actions.Add(LiveLabel(pageLive, () => FacilityService.CanUnlock(facility, out string why) ? "Everything is ready." : why, "ind-actions__note"));
            actions.Add(L("The picture is only a preview.", "ind-muted"));
        }

        // ================================================================== shared upgrade list (Mining / Manufacturing / Laboratory)

        private void UpgradeList(VisualElement parent, FacilityUpgradeDef[] defs, LiveSet set)
        {
            var qtyRow = Toolbar(parent); qtyRow.Add(L("Buy amount", "ind-muted")); qtyRow.style.marginBottom = 4;
            foreach (int q in new[] { 1, 5, 10 }) { int qq = q; Chip(qtyRow, "\u00D7" + q, upgradeQty == q, () => { upgradeQty = qq; Rebuild(); }); }
            var grid = new VisualElement(); grid.style.flexShrink = 0f; parent.Add(grid);
            foreach (FacilityUpgradeDef d in defs)
            {
                FacilityUpgradeDef dd = d; var card = new VisualElement(); card.AddToClassList("ind-card"); grid.Add(card);
                var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; card.Add(head);
                head.Add(UiIcons.Create("upgrade", 26f, new Color(0.96f, 0.97f, 0.99f), new Color(0.38f, 0.65f, 0.98f))); Label nm = L(d.name, "ind-card__title"); nm.style.marginLeft = 8; nm.style.flexGrow = 1f; head.Add(nm);
                head.Add(LiveLabel(set, () => "Rank " + FacilityService.Rank(dd) + " / " + dd.maxRank, "ind-pill"));
                card.Add(L(d.description + "  (+" + (d.perRank * 100d).ToString("0.##", Inv) + "% per rank)", "ind-card__line"));
                int rank = FacilityService.Rank(d);
                if (rank < d.maxRank)
                {
                    int want = Math.Min(upgradeQty, d.maxRank - rank); var costs = new List<Cost>(); d.CumulativeCost(rank, want, costs, out double money);
                    CostBlock(set, card, costs, money, 1L, true);
                    var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.marginTop = 4; card.Add(row);
                    Button buy = LiveBtn(set, () => "Buy \u00D7" + want, () => { if (!FacilityService.TryBuyUpgrade(dd, want, out string m)) UiOverlay.Error(m); Rebuild(); }, ButtonKind.Primary, () => FacilityService.PreviewUpgrade(dd, want, new List<Cost>(), out _, out string why) ? null : why);
                    buy.style.marginRight = 8; row.Add(buy);
                    row.Add(LiveBtn(set, () => "Max (" + FacilityService.MaxAffordableRanks(dd) + ")", () => { int n = FacilityService.MaxAffordableRanks(dd); if (n > 0 && !FacilityService.TryBuyUpgrade(dd, n, out string m)) UiOverlay.Error(m); Rebuild(); }, ButtonKind.Secondary, () => FacilityService.MaxAffordableRanks(dd) > 0 ? null : "You cannot afford another rank."));
                }
                else card.Add(L("Maximum rank", "ind-good"));
            }
        }

        private int AffordableUpgrades(FacilityUpgradeDef[] defs) { int n = 0; foreach (FacilityUpgradeDef d in defs) if (FacilityService.MaxAffordableRanks(d, 1) > 0) n++; return n; }

        // ================================================================== Mining

        private void BuildMining(VisualElement root)
        {
            if (!IndustryRuntime.Mining.unlocked) { BuildLockedFacility(root, "mining", "Mining runs continuously, online and offline, on the same production engine."); return; }
            Header(root, "Drills extract raw materials continuously, online and offline.");
            var ms = IndustryRuntime.Mining; 
            var stats = new VisualElement(); stats.AddToClassList("ind-stats"); root.Add(stats);
            AddStat(stats, "Active drills", () => { int a = 0; ProductionContext c = ProductionContext.Capture(); foreach (MiningOp o in ms.ops) if (ProductionEngine.MiningRate(o, c) > 0d) a++; return a + " / " + IndustryRuntime.MiningSlots + " slots"; });
            AddStat(stats, "Total output", () => { ProductionContext c = ProductionContext.Capture(); double t = 0d; foreach (MiningOp o in ms.ops) t += ProductionEngine.MiningRate(o, c); return Rate(t) + " (items)"; });
            AddStat(stats, "Output vs base", () => { ProductionContext c = ProductionContext.Capture(); double t = 0d, b = 0d; foreach (MiningOp o in ms.ops) { DepositDef d = FacilityCatalog.Deposit(o.depositId); if (d == null) continue; t += ProductionEngine.MiningRate(o, c); b += FacilityCatalog.Drill(o.drillTier).rate * d.rateFactor; } return b > 0d ? "\u00D7" + (t / b).ToString("0.00", Inv) : "-"; });
            AddStat(stats, "Lifetime mined", () => { double t = 0d; foreach (MiningOp o in ms.ops) t += o.lifetimeUnits; return N(t); });
            MakeTabs(root, miningTab, id => miningTab = id, "operations", "Operations", "upgrades", "Upgrades", "view", "Facility view");

            if (miningTab == "upgrades")
            {
                var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("ind-list"); root.Add(sc); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                UpgradeList(sc.contentContainer, FacilityCatalog.MiningUpgrades, pageLive); return;
            }
            if (miningTab == "view")
            {
                var wrap = new VisualElement(); wrap.AddToClassList("ind-right"); wrap.style.flexGrow = 1f; root.Add(wrap);
                var view = new FacilityPreview("mining", () => { var l = new List<FacilityPreview.Unit>(); ProductionContext c = ProductionContext.Capture(); foreach (MiningOp o in ms.ops) l.Add(new FacilityPreview.Unit { tier = o.drillTier, active = ProductionEngine.MiningRate(o, c) > 0d }); return l; });
                view.AddToClassList("ind-hero"); view.style.flexGrow = 1f; wrap.Add(view);
                wrap.Add(L("Each rig is one of your mining slots. Green light = producing, grey = idle. The picture only shows your operation; it produces nothing.", "ind-muted")); return;
            }

            Split(root, 0.42f, out VisualElement left, out VisualElement right);
            // production by resource (compact table)
            left.Add(Section("Production by resource"));
            var byMat = new List<string>(); foreach (MiningOp o in ms.ops) { DepositDef d = FacilityCatalog.Deposit(o.depositId); if (d != null && !byMat.Contains(d.materialId)) byMat.Add(d.materialId); }
            foreach (string mid in byMat)
            {
                string id = mid; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 34; row.Add(MaterialIconCatalog.Create(id, 22f)); row.Add(L(MaterialCatalog.NameOf(id), "ind-row__name"));
                row.Add(LiveLabel(pageLive, () => { ProductionContext c = ProductionContext.Capture(); double t = 0d; foreach (MiningOp o in ms.ops) { DepositDef d = FacilityCatalog.Deposit(o.depositId); if (d != null && d.materialId == id) t += ProductionEngine.MiningRate(o, c); } return Rate(t); }, "ind-row__right", "ind-good"));
                row.RegisterCallback<ClickEvent>(e => { matSelected = id; NavigateTo("materials"); }); left.Add(row);
            }
            left.Add(Section("Drills"));
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll);
            if (miningSel >= ms.ops.Count) miningSel = 0;
            var rows = new List<VisualElement>();
            for (int i = 0; i < ms.ops.Count; i++)
            {
                int idx = i; MiningOp op = ms.ops[i]; var row = new VisualElement(); row.AddToClassList("ind-row"); row.AddToClassList("ind-row--tall"); if (i == miningSel) row.AddToClassList("ind-row--selected"); rows.Add(row);
                row.Add(UiIcons.Create("mining", 24f, new Color(0.97f, 0.98f, 0.99f), new Color(0.96f, 0.77f, 0.26f)));
                Stack(row, "", out Label l1, out Label l2);
                listLive.Add(() => { DepositDef dd = FacilityCatalog.Deposit(op.depositId); SetText(l1, "Slot " + (idx + 1) + "  \u00B7  " + (dd != null ? dd.name : "?")); SetText(l2, FacilityCatalog.Drill(op.drillTier).name); });
                Label rt = LiveLabel(listLive, () => Rate(ProductionEngine.MiningRate(op, ProductionContext.Capture())), "ind-row__right"); rt.style.minWidth = 90; row.Add(rt);
                row.RegisterCallback<ClickEvent>(e => { miningSel = idx; for (int k = 0; k < rows.Count; k++) SetClass(rows[k], "ind-row--selected", k == idx); BuildDrillDetail(right); });
                scroll.Add(row);
            }
            if (ms.ops.Count < IndustryRuntime.MaxMiningSlots)
            {
                var costs = new List<Cost>(); FacilityCatalog.MiningSlotCost(IndustryRuntime.MiningSlots + 1, costs, out double sm);
                left.Add(Section("Expansion  (" + IndustryRuntime.MiningSlots + " / " + IndustryRuntime.MaxMiningSlots + " slots)")); var box = new VisualElement(); box.style.flexShrink = 0f; left.Add(box);
                CostBlock(pageLive, box, costs, sm, 1L, true);
                box.Add(LiveBtn(pageLive, () => "Buy slot " + (IndustryRuntime.MiningSlots + 1), () => { if (!FacilityService.TryBuyMiningSlot(out string m)) UiOverlay.Error(m); Rebuild(); }, ButtonKind.Primary, () => IndustryContext.CanPay(sm, costs) ? null : "Not enough money or materials."));
            }
            int aff = AffordableUpgrades(FacilityCatalog.MiningUpgrades);
            if (aff > 0) { var hint = new VisualElement(); hint.style.flexDirection = FlexDirection.Row; hint.style.flexShrink = 0f; hint.Add(L(aff + " upgrade" + (aff == 1 ? "" : "s") + " affordable now.", "ind-good")); hint.Add(Link("  View upgrades", () => { miningTab = "upgrades"; Rebuild(); })); left.Add(hint); }
            BuildDrillDetail(right);
        }

        private void BuildDrillDetail(VisualElement host)
        {
            detailLive.Clear(); var ms = IndustryRuntime.Mining; if (miningSel < 0 || miningSel >= ms.ops.Count) { host.Clear(); return; }
            MiningOp op = ms.ops[miningSel]; int idx = miningSel; DetailFrame(host, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head); head.Add(UiIcons.Create("mining", 48f, new Color(0.97f, 0.98f, 0.99f), new Color(0.96f, 0.77f, 0.26f)));
            head.Add(LiveLabel(detailLive, () => FacilityCatalog.Drill(op.drillTier).name, "ind-head2__name")); head.Add(Pill("Slot " + (idx + 1), ""));
            body.Add(Section("Assigned deposit"));
            var chips = Toolbar(body);
            foreach (DepositDef d in FacilityCatalog.Deposits)
            {
                string did = d.id; bool ok = FacilityService.CanSetDeposit(idx, did, out string why);
                Button b = Chip(chips, d.name, op.depositId == did, () => { FacilityService.TrySetDeposit(idx, did); Rebuild(); }); b.SetEnabled(ok); if (!ok) UiKit.Tip(b, () => why); else UiKit.Tip(b, () => d.description + "\nProduces " + MaterialCatalog.NameOf(d.materialId));
            }
            body.Add(Section("Production"));
            DepositDef dep = FacilityCatalog.Deposit(op.depositId);
            body.Add(Kv(detailLive, "Output", () => Rate(ProductionEngine.MiningRate(op, ProductionContext.Capture())) + " " + (dep != null ? MaterialCatalog.NameOf(dep.materialId) : ""), () => 1));
            body.Add(Kv(detailLive, "Base (no bonuses)", () => dep != null ? Rate(FacilityCatalog.Drill(op.drillTier).rate * dep.rateFactor) : "-"));
            body.Add(Kv(detailLive, "Efficiency vs base", () => { double b = dep != null ? FacilityCatalog.Drill(op.drillTier).rate * dep.rateFactor : 0d; return b > 0d ? "\u00D7" + (ProductionEngine.MiningRate(op, ProductionContext.Capture()) / b).ToString("0.00", Inv) : "-"; }));
            body.Add(Kv(detailLive, "Lifetime from this drill", () => N(op.lifetimeUnits)));
            body.Add(Section("Applied bonuses"));
            foreach (FacilityUpgradeDef ud in FacilityCatalog.MiningUpgrades) { FacilityUpgradeDef u2 = ud; body.Add(Kv(detailLive, u2.name, () => "rank " + ms.Rank(u2.id) + "  (+" + (ms.Rank(u2.id) * u2.perRank * 100d).ToString("0.#", Inv) + "%)")); }
            body.Add(Kv(detailLive, "Skill and research", () => "\u00D7" + IndustryContext.Stat(StatId.MiningProduction).ToString("0.00", Inv) + "  (Mining skill level " + IndustryContext.SkillLevel("mining") + ")"));

            if (op.drillTier < 4)
            {
                int next = op.drillTier + 1; DrillDef nd = FacilityCatalog.Drill(next);
                body.Add(Section("Next drill: " + nd.name));
                body.Add(Kv(detailLive, "Projected output", () => dep != null ? Rate(ProductionEngine.MiningRate(new MiningOp { depositId = op.depositId, drillTier = next }, ProductionContext.Capture())) : "-", () => 1));
                CostBlock(detailLive, body, nd.materials, nd.money, 1L, true); foreach (Req q in nd.requirements) body.Add(ReqLine(detailLive, q));
                actions.Add(LiveBtn(detailLive, () => "Upgrade to " + nd.name, () => { if (!FacilityService.TryUpgradeDrill(idx, next, out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary, () => FacilityService.CanUpgradeDrill(idx, next, out string why, out _, out _) ? null : why));
            }
            else actions.Add(L("This drill is at the highest tier.", "ind-actions__note"));
        }

        private void TickMining() { }
    }
}
