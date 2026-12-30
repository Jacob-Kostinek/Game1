using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string manuTab = "machines"; private string manuSel; private string chainMaterial, chainRecipe;
        private Action chainRedraw;

        private static string StatusText(Machine m)
        {
            switch (m.status)
            {
                case MachineStatus.Producing: return "Producing";
                case MachineStatus.Idle: return "Idle";
                case MachineStatus.Disabled: return "Disabled";
                case MachineStatus.MissingInputs: return "Missing inputs";
                case MachineStatus.RecipeNotSelected: return "No recipe";
                default: return "Locked recipe";
            }
        }
        private static bool StatusGood(Machine m) { return m.status == MachineStatus.Producing; }
        private static bool StatusBad(Machine m) { return m.status == MachineStatus.MissingInputs || m.status == MachineStatus.WaitingForUnlock; }

        private static string MachineLabel(Machine m)
        {
            MachineTypeDef t = FacilityCatalog.MachineType(m.type); return (t != null ? t.name : m.type) + " " + m.id.TrimStart('m', 'M');
        }
        private static RecipeDef RecipeOf(Machine m) { return !string.IsNullOrEmpty(m.recipeId) && RecipeCatalog.TryGet(m.recipeId, out RecipeDef r) ? r : null; }

        /// <summary>Theoretical items per second of the first output with every input available (what the engine does when never starved).</summary>
        private static double TheoreticalRate(Machine m, RecipeDef r, ProductionContext c)
        {
            if (r == null || r.outputs.Length == 0) return 0d; return r.outputs[0].amount / ProductionEngine.MachineCycleSeconds(m, r, c);
        }
        /// <summary>What the machine does right now: the theoretical rate while it is working, 0 while it is blocked or switched off.</summary>
        private static double ActualRate(Machine m, RecipeDef r, ProductionContext c)
        {
            return m.status == MachineStatus.Producing ? TheoreticalRate(m, r, c) : 0d;
        }
        private static string LimitingInput(RecipeDef r)
        {
            if (r == null) return null;
            foreach (Cost i in r.inputs)
            {
                long av = IndustryRuntime.Materials.Get(i.id) - (IndustryRuntime.Manufacturing.reserves.TryGetValue(i.id, out long res) ? res : 0L);
                if (av < i.amount) return i.id;
            }
            return null;
        }

        private void BuildManufacturing(VisualElement root)
        {
            if (!IndustryRuntime.Manufacturing.unlocked) { BuildLockedFacility(root, "manufacturing", "Machines turn raw materials into refined goods, online and offline."); return; }
            Header(root, "Machines run recipes continuously. Rates shown are measured from the real production engine.");
            var fs = IndustryRuntime.Manufacturing;
            var stats = new VisualElement(); stats.AddToClassList("ind-stats"); root.Add(stats);
            AddStat(stats, "Machines", () => fs.machines.Count + " / " + IndustryRuntime.MachineSlots + " slots");
            AddStat(stats, "Producing", () => { int a = 0; foreach (Machine m in fs.machines) if (m.status == MachineStatus.Producing) a++; return a + " / " + fs.machines.Count; });
            AddStat(stats, "Blocked", () => { int a = 0; foreach (Machine m in fs.machines) if (StatusBad(m)) a++; return a.ToString(); });
            AddStat(stats, "Lifetime cycles", () => { double t = 0d; foreach (Machine m in fs.machines) t += m.lifetimeCycles; return N(t); });
            MakeTabs(root, manuTab, id => manuTab = id, "machines", "Machines", "chains", "Production chains", "upgrades", "Upgrades", "reserves", "Reserves", "view", "Facility view");

            switch (manuTab)
            {
                case "chains": BuildChains(root); break;
                case "upgrades": { var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("ind-list"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; root.Add(sc); UpgradeList(sc.contentContainer, FacilityCatalog.ManufacturingUpgrades, pageLive); break; }
                case "reserves": BuildReserves(root); break;
                case "view":
                    {
                        var wrap = new VisualElement(); wrap.AddToClassList("ind-right"); wrap.style.flexGrow = 1f; root.Add(wrap);
                        var view = new FacilityPreview("manufacturing", () =>
                        {
                            var l = new List<FacilityPreview.Unit>();
                            foreach (Machine m in fs.machines) { RecipeDef r = RecipeOf(m); Color c = r != null && r.outputs.Length > 0 && MaterialCatalog.TryGet(r.outputs[0].id, out MaterialDef md) ? md.color : new Color(0.55f, 0.62f, 0.72f); l.Add(new FacilityPreview.Unit { tier = m.tier, active = m.status == MachineStatus.Producing, blocked = StatusBad(m), accent = c }); }
                            return l;
                        });
                        view.AddToClassList("ind-hero"); view.style.flexGrow = 1f; wrap.Add(view);
                        wrap.Add(L("Each block is one of your machines (tinted by its product). Green light = producing, red = missing inputs, grey = idle. The picture only shows your operation.", "ind-muted")); break;
                    }
                default: BuildMachines(root); break;
            }
        }

        // ================================================================== machines

        private void BuildMachines(VisualElement root)
        {
            var fs = IndustryRuntime.Manufacturing; Split(root, 0.42f, out VisualElement left, out VisualElement right);
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll);
            if (fs.machines.Count == 0) scroll.Add(L("No machines yet. Buy one below.", "ind-muted"));
            else if (manuSel == null || FacilityService.FindMachine(manuSel) == null) manuSel = fs.machines[0].id;
            var rows = new Dictionary<string, VisualElement>();
            foreach (Machine mm in fs.machines)
            {
                Machine m = mm; var row = new VisualElement(); row.AddToClassList("ind-row"); row.AddToClassList("ind-row--tall"); if (m.id == manuSel) row.AddToClassList("ind-row--selected"); rows[m.id] = row;
                var icon = new VisualElement(); icon.style.width = 30; icon.style.height = 30; icon.style.flexShrink = 0f; row.Add(icon);
                Stack(row, MachineLabel(m), out Label name, out Label sub);
                Label st = L("", "ind-row__right"); st.style.minWidth = 110; row.Add(st);
                string shownIcon = null;
                listLive.Add(() =>
                {
                    RecipeDef r = RecipeOf(m); string oid = r != null && r.outputs.Length > 0 ? r.outputs[0].id : null;
                    if (oid != shownIcon) { shownIcon = oid; icon.Clear(); if (oid != null) icon.Add(MaterialIconCatalog.Create(oid, 30f)); }
                    SetText(sub, r != null ? r.name : "Choose a recipe"); SetText(st, StatusText(m)); SetClass(st, "ind-good", StatusGood(m)); SetClass(st, "ind-bad", StatusBad(m));
                });
                row.RegisterCallback<ClickEvent>(e => { manuSel = m.id; foreach (var kv in rows) SetClass(kv.Value, "ind-row--selected", kv.Key == m.id); BuildMachineDetail(right); });
                scroll.Add(row);
            }
            // expansion
            left.Add(Section("Expansion"));
            var box = new VisualElement(); box.style.flexShrink = 0f; left.Add(box);
            var bar = Toolbar(box);
            foreach (MachineTypeDef t in FacilityCatalog.MachineTypes)
            {
                MachineTypeDef td = t; var costs = new List<Cost>(); FacilityCatalog.MachineBuyCost(fs.machines.Count, costs, out double money);
                Button b = LiveBtn(pageLive, () => "+ " + td.name, () => { if (!FacilityService.TryBuyMachine(td.id, out string msg)) UiOverlay.Error(msg); else manuSel = fs.machines[fs.machines.Count - 1].id; Rebuild(); }, ButtonKind.Secondary,
                    () => FacilityService.CanBuyMachine(td.id, out string why, new List<Cost>(), out _) ? null : why);
                bar.Add(b);
            }
            { var costs = new List<Cost>(); FacilityCatalog.MachineBuyCost(fs.machines.Count, costs, out double money); box.Add(L("Next machine costs", "ind-muted")); CostBlock(pageLive, box, costs, money, 1L, true); }
            if (IndustryRuntime.MachineSlots < IndustryRuntime.MaxMachines)
            {
                var sc = new List<Cost>(); FacilityCatalog.MachineSlotCost(fs.extraSlots, sc, out double sm); box.Add(L("Next floor slot costs", "ind-muted")); CostBlock(pageLive, box, sc, sm, 1L, true);
                box.Add(LiveBtn(pageLive, () => "Expand floor (" + IndustryRuntime.MachineSlots + " \u2192 " + (IndustryRuntime.MachineSlots + 1) + ")", () => { if (!FacilityService.TryBuyMachineSlot(out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary, () => IndustryContext.CanPay(sm, sc) ? null : "Not enough money or materials."));
            }
            BuildMachineDetail(right);
        }

        private void BuildMachineDetail(VisualElement host)
        {
            detailLive.Clear(); Machine m = manuSel != null ? FacilityService.FindMachine(manuSel) : null;
            if (m == null) { host.Clear(); host.Add(L("Select a machine.", "ind-muted")); return; }
            string mid = m.id; DetailFrame(host, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            head.Add(UiIcons.Create("manufacturing", 44f, new Color(0.97f, 0.98f, 0.99f), new Color(0.38f, 0.65f, 0.98f)));
            head.Add(L(MachineLabel(m), "ind-head2__name")); head.Add(LiveLabel(detailLive, () => "Tier " + m.tier, "ind-pill")); head.Add(LiveLabel(detailLive, () => StatusText(m), "ind-pill"));
            detailLive.Add(() => { });

            body.Add(Section("Recipe"));
            var chips = Toolbar(body);
            foreach (RecipeDef r0 in RecipeCatalog.Of(RecipeKind.Machine, m.type))
            {
                RecipeDef r = r0; bool ok = IndustryRuntime.AllMet(r.requirements, out string miss);
                Button c = Chip(chips, r.name, m.recipeId == r.id, () => { if (!FacilityService.TrySetRecipe(mid, r.id, out string msg)) UiOverlay.Error(msg); BuildMachineDetail(host); });
                if (!ok) { c.AddToClassList("ind-link"); UiKit.Tip(c, () => "Locked: " + miss); } else UiKit.Tip(c, () => r.description);
            }
            RecipeDef cur = RecipeOf(m);
            if (cur == null) body.Add(L("Pick a recipe to start production. Changing recipe refunds the cycle in progress.", "ind-muted"));
            else
            {
                body.Add(Section("Inputs  \u2192  Outputs"));
                var flow = new VisualElement(); flow.AddToClassList("ind-flow"); body.Add(flow);
                var ins = new VisualElement(); flow.Add(ins); foreach (Cost c in cur.inputs) ins.Add(CostLine(detailLive, c.id, c.amount));
                flow.Add(L("\u2192", "ind-big"));
                var outs = new VisualElement(); flow.Add(outs);
                foreach (Cost c in cur.outputs) { var row = new VisualElement(); row.AddToClassList("ind-cost"); row.Add(MaterialIconCatalog.Create(c.id, 24f)); row.Add(L(MaterialCatalog.NameOf(c.id), "ind-cost__name")); row.Add(L("\u00D7" + c.amount, "ind-cost__qty", "ind-good")); outs.Add(row); }
                body.Add(ProgressRow(detailLive, () => { double T = ProductionEngine.MachineCycleSeconds(m, cur, ProductionContext.Capture()); return m.active ? (float)(m.progress / T) : 0f; },
                    () => "Cycle progress", () => { double T = ProductionEngine.MachineCycleSeconds(m, cur, ProductionContext.Capture()); return m.active ? UiFormat.Duration(Math.Max(0d, T - m.progress)) + " left" : StatusText(m); }));
                body.Add(Section("Production"));
                body.Add(Kv(detailLive, "Cycle time", () => UiFormat.Duration(ProductionEngine.MachineCycleSeconds(m, cur, ProductionContext.Capture()))));
                body.Add(Kv(detailLive, "Theoretical max", () => Rate(TheoreticalRate(m, cur, ProductionContext.Capture())) + " " + MaterialCatalog.NameOf(cur.outputs[0].id)));
                body.Add(Kv(detailLive, "Sustained right now", () => Rate(ActualRate(m, cur, ProductionContext.Capture())), () => ActualRate(m, cur, ProductionContext.Capture())));
                body.Add(Kv(detailLive, "Status", () => { string lim = m.status == MachineStatus.MissingInputs ? LimitingInput(cur) : null; return StatusText(m) + (lim != null ? "  (needs " + MaterialCatalog.NameOf(lim) + ")" : ""); }, () => StatusGood(m) ? 1d : StatusBad(m) ? -1d : 0d));
                body.Add(Kv(detailLive, "Lifetime cycles", () => N(m.lifetimeCycles)));
                body.Add(Kv(detailLive, "Input saving", () => (ProductionContext.Capture().ManufacturingSaving * 100d).ToString("0.#", Inv) + "%"));
            }
            body.Add(Section("Priority"));
            body.Add(L("Machines with a lower number get materials first when inputs are scarce.", "ind-muted"));
            var pr = Toolbar(body);
            pr.Add(Btn("\u25B2 Earlier", () => { FacilityService.TrySetPriority(mid, m.priority - 1); }, ButtonKind.Secondary, "Run before machines with a higher number."));
            pr.Add(Btn("\u25BC Later", () => { FacilityService.TrySetPriority(mid, m.priority + 1); }, ButtonKind.Secondary, "Run after machines with a lower number."));
            pr.Add(LiveLabel(detailLive, () => "Priority " + (m.priority + 1), "ind-muted"));

            if (m.tier < 3)
            {
                var tc = new List<Cost>(); FacilityCatalog.MachineTierCost(m.tier + 1, tc, out double tm);
                body.Add(Section("Upgrade to tier " + (m.tier + 1) + "  (speed \u00D7" + FacilityCatalog.MachineTierSpeed[m.tier].ToString("0.0#", Inv) + " vs \u00D7" + FacilityCatalog.MachineTierSpeed[m.tier - 1].ToString("0.0#", Inv) + ")"));
                CostBlock(detailLive, body, tc, tm, 1L, true);
                if (m.tier == 2) body.Add(ReqLine(detailLive, new Req(ReqKind.Research, "ie_manufacturing_flow")));
                actions.Add(LiveBtn(detailLive, () => "Upgrade to tier " + (m.tier + 1), () => { if (!FacilityService.TryUpgradeMachineTier(mid, out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary,
                    () => m.tier >= 3 ? "Maximum tier." : (m.tier == 2 && !IndustryRuntime.Research.Has("ie_manufacturing_flow")) ? "Requires research: Manufacturing Flow." : IndustryContext.CanPay(tm, tc) ? null : "Not enough money or materials."));
            }
            actions.Add(LiveBtn(detailLive, () => m.enabled ? "Disable machine" : "Enable machine", () => { FacilityService.TrySetEnabled(mid, !m.enabled); }, ButtonKind.Secondary, null));
        }

        // ================================================================== reserves

        private void BuildReserves(VisualElement root)
        {
            var fs = IndustryRuntime.Manufacturing; var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("ind-list"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; root.Add(sc);
            sc.Add(L("A reserve keeps that many units out of reach of machines, so crafting and upgrades can still use them. Set reserves from a material's detail page.", "ind-muted"));
            if (fs.reserves.Count == 0) sc.Add(L("No reserves set.", "ind-muted"));
            foreach (var kv in new List<KeyValuePair<string, long>>(fs.reserves))
            {
                string id = kv.Key; var row = new VisualElement(); row.AddToClassList("ind-row"); row.Add(MaterialIconCatalog.Create(id, 26f)); row.Add(L(MaterialCatalog.NameOf(id), "ind-row__name"));
                row.Add(LiveLabel(listLive, () => "Reserve " + N(fs.reserves.TryGetValue(id, out long v) ? v : 0L) + "  (owned " + N(IndustryRuntime.Materials.Get(id)) + ")", "ind-row__sub"));
                var clear = Btn("Clear", () => { FacilityService.TrySetReserve(id, 0L); Rebuild(); }); clear.style.marginLeft = 8; row.Add(clear);
                var open = Link("Open", () => { matSelected = id; NavigateTo("materials"); }); open.style.marginLeft = 8; row.Add(open); sc.Add(row);
            }
        }

        // ================================================================== production chains

        private const float NodeW = 270f, NodeH = 104f, ColGap = 96f, RowGap = 20f, Pad = 14f;

        private sealed class ChainNode { public string id; public int depth; public int row; public RecipeDef producer; public VisualElement view; }
        private sealed class ChainEdge { public ChainNode from, to; }

        private static RecipeDef ProducerOf(string id)
        {
            RecipeDef best = null;
            foreach (RecipeDef r in RecipeCatalog.Of(RecipeKind.Machine)) foreach (Cost o in r.outputs) if (o.id == id) { if (best == null) best = r; else { foreach (Machine m in IndustryRuntime.Manufacturing.machines) if (m.recipeId == r.id) best = r; } }
            return best;
        }

        private void BuildChains(VisualElement root)
        {
            // products = every material a machine recipe makes
            var products = new List<string>(); foreach (RecipeDef r in RecipeCatalog.Of(RecipeKind.Machine)) foreach (Cost o in r.outputs) if (!products.Contains(o.id)) products.Add(o.id);
            products.Sort((a, b) => { MaterialDef x = MaterialCatalog.Get(a), y = MaterialCatalog.Get(b); int t = (x != null ? x.tier : 0).CompareTo(y != null ? y.tier : 0); return t != 0 ? t : string.CompareOrdinal(a, b); });
            if (chainMaterial == null || !products.Contains(chainMaterial)) chainMaterial = products.Count > 0 ? products[0] : null;
            if (chainMaterial == null) { root.Add(L("No recipes available.", "ind-muted")); return; }

            Split(root, 0.28f, out VisualElement left, out VisualElement right);
            left.Add(Section("Product"));
            var list = new ScrollView(ScrollViewMode.Vertical); list.AddToClassList("ind-list"); list.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(list);
            foreach (string pid in products)
            {
                string id = pid; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 36; if (id == chainMaterial) row.AddToClassList("ind-row--selected");
                row.Add(MaterialIconCatalog.Create(id, 24f)); row.Add(L(MaterialCatalog.NameOf(id), "ind-row__name"));
                Label dot = new Label(); dot.AddToClassList("ind-dot"); row.Add(dot);
                listLive.Add(() => { bool sh = Shortage(id); SetClass(dot, "ind-dot--bad", sh); SetClass(dot, "ind-dot--good", !sh && IndustryRates.Net(id) > 0.005); });
                row.RegisterCallback<ClickEvent>(e => { chainMaterial = id; chainRecipe = null; Rebuild(); }); list.Add(row);
            }

            // ---- build the graph (acyclic by design; guard anyway)
            var nodes = new Dictionary<string, ChainNode>(); var edges = new List<ChainEdge>();
            void Visit(string id, int depth, HashSet<string> path)
            {
                if (!nodes.TryGetValue(id, out ChainNode n)) { n = new ChainNode { id = id, depth = depth, producer = ProducerOf(id) }; nodes[id] = n; }
                else if (depth > n.depth) n.depth = depth;
                if (n.producer == null || !path.Add(id)) return;
                foreach (Cost inp in n.producer.inputs) { Visit(inp.id, depth + 1, path); edges.Add(new ChainEdge { from = nodes[inp.id], to = n }); }
                path.Remove(id);
            }
            Visit(chainMaterial, 0, new HashSet<string>());
            int maxDepth = 0; foreach (var kv in nodes) maxDepth = Math.Max(maxDepth, kv.Value.depth);
            var perCol = new int[maxDepth + 1];
            var ordered = new List<ChainNode>(nodes.Values); ordered.Sort((a, b) => a.depth != b.depth ? a.depth.CompareTo(b.depth) : string.CompareOrdinal(a.id, b.id));
            foreach (ChainNode n in ordered) n.row = perCol[n.depth]++;
            int maxRows = 1; foreach (int c in perCol) maxRows = Math.Max(maxRows, c);
            float width = Pad * 2 + (maxDepth + 1) * NodeW + maxDepth * ColGap, height = Pad * 2 + maxRows * NodeH + (maxRows - 1) * RowGap;
            Func<ChainNode, float> X = n => Pad + (maxDepth - n.depth) * (NodeW + ColGap);
            Func<ChainNode, float> Y = n => Pad + n.row * (NodeH + RowGap) + (maxRows - perCol[n.depth]) * (NodeH + RowGap) * 0.5f;     // centre short columns

            right.Add(Section("Chain for " + MaterialCatalog.NameOf(chainMaterial)));
            right.Add(L("Left to right: raw materials \u2192 intermediate goods \u2192 product. Green outline = produced faster than consumed. Red = running short. Click a box for details.", "ind-muted"));
            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal); scroll.AddToClassList("ind-list"); scroll.style.flexShrink = 1f; scroll.style.flexGrow = 1f; right.Add(scroll);
            var canvas = new VisualElement(); canvas.style.width = width; canvas.style.height = height; canvas.style.flexShrink = 0f; scroll.Add(canvas);
            var lines = new VisualElement { pickingMode = PickingMode.Ignore }; lines.style.position = Position.Absolute; lines.style.left = 0; lines.style.top = 0; lines.style.width = width; lines.style.height = height; canvas.Add(lines);
            lines.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D; p.lineWidth = 2f;
                foreach (ChainEdge e in edges)
                {
                    bool bad = Shortage(e.from.id); p.strokeColor = bad ? new Color(0.98f, 0.48f, 0.48f, 0.85f) : new Color(0.38f, 0.55f, 0.78f, 0.75f);
                    Vector2 a = new Vector2(X(e.from) + NodeW, Y(e.from) + NodeH * 0.5f), b = new Vector2(X(e.to), Y(e.to) + NodeH * 0.5f); float mx = b.x - ColGap * 0.5f;
                    p.BeginPath(); p.MoveTo(a); p.LineTo(new Vector2(mx, a.y)); p.LineTo(new Vector2(mx, b.y)); p.LineTo(b); p.Stroke();      // the vertical run is always inside the gutter
                }
            };
            chainRedraw = () => lines.MarkDirtyRepaint();
            var detail = new VisualElement(); detail.style.flexShrink = 0f; right.Add(detail);
            string selected = chainRecipe != null && RecipeCatalog.TryGet(chainRecipe, out RecipeDef sr) && sr.outputs.Length > 0 ? sr.outputs[0].id : chainMaterial;
            foreach (ChainNode n in ordered)
            {
                ChainNode node = n; var box = new VisualElement(); box.AddToClassList("ind-node"); box.style.position = Position.Absolute; box.style.left = X(n); box.style.top = Y(n); box.style.width = NodeW; box.style.height = NodeH;
                box.style.flexDirection = FlexDirection.Row; box.style.alignItems = Align.Center; var ic = MaterialIconCatalog.Create(n.id, 44f); ic.style.flexShrink = 0f; box.Add(ic);
                Stack(box, MaterialCatalog.NameOf(n.id), out Label nm, out Label owned, true); nm.style.maxHeight = 46; nm.style.fontSize = 17;
                Label sub = new Label(""); sub.AddToClassList("text"); sub.AddToClassList("ind-l2"); sub.pickingMode = PickingMode.Ignore; owned.parent.Add(sub);
                listLive.Add(() =>
                {
                    double net = IndustryRates.Net(node.id); bool sh = Shortage(node.id); bool miss = false;
                    if (node.producer != null) foreach (Machine m in IndustryRuntime.Manufacturing.machines) if (m.recipeId == node.producer.id && m.status == MachineStatus.MissingInputs) miss = true;
                    SetText(owned, "Owned " + N(IndustryRuntime.Materials.Get(node.id)));
                    SetText(sub, "Net " + (Math.Abs(net) > 0.005 ? Signed(net) : "0/s") + (miss ? "  \u00B7 missing input" : sh ? "  \u00B7 short" : ""));
                    SetClass(box, "ind-node--bad", sh || miss); SetClass(box, "ind-node--good", !sh && !miss && net > 0.005); SetClass(box, "ind-node--selected", node.id == selected);
                    SetClass(sub, "ind-bad", sh || miss);
                });
                UiKit.Tip(box, () => node.producer == null ? MaterialCatalog.NameOf(node.id) + ": raw material (mined, dropped or salvaged)." : node.producer.name + " in a " + node.producer.machineType + " (" + node.producer.seconds.ToString("0.#", Inv) + " s base)");
                box.RegisterCallback<ClickEvent>(e => { selected = node.id; foreach (ChainNode o in ordered) { }; BuildChainDetail(detail, node); listLive.Run(); });
                canvas.Add(box);
            }
            listLive.Add(() => chainRedraw?.Invoke());
            BuildChainDetail(detail, nodes[chainMaterial]);
        }

        private void BuildChainDetail(VisualElement host, ChainNode n)
        {
            host.Clear(); detailLive.Clear(); var pan = new VisualElement(); pan.AddToClassList("ind-card"); host.Add(pan);
            var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; pan.Add(head);
            head.Add(MaterialIconCatalog.Create(n.id, 32f)); Label t = L(MaterialCatalog.NameOf(n.id), "ind-card__title"); t.style.marginLeft = 8; t.style.flexGrow = 1f; head.Add(t);
            head.Add(Link("Material details", () => { matSelected = n.id; NavigateTo("materials"); }));
            string id = n.id; double prod = 0d, cons = 0d;
            pan.Add(Kv(detailLive, "Owned", () => N(IndustryRuntime.Materials.Get(id))));
            pan.Add(Kv(detailLive, "Produced", () => Rate(IndustryRates.Produced.TryGetValue(id, out double p) ? p : 0d)));
            pan.Add(Kv(detailLive, "Consumed", () => Rate(IndustryRates.Consumed.TryGetValue(id, out double c) ? c : 0d)));
            pan.Add(Kv(detailLive, "Net", () => Signed(IndustryRates.Net(id)) + (Shortage(id) ? "  (running short)" : ""), () => Shortage(id) ? -1d : IndustryRates.Net(id)));
            if (n.producer == null) { pan.Add(L("Raw material: produced by mining, drops or salvaging rather than a machine.", "ind-muted")); return; }
            pan.Add(Kv(detailLive, "Recipe", () => n.producer.name + " in " + (FacilityCatalog.MachineType(n.producer.machineType)?.name ?? n.producer.machineType)));
            pan.Add(Kv(detailLive, "Machines on it", () => { int a = 0, w = 0; foreach (Machine m in IndustryRuntime.Manufacturing.machines) if (m.recipeId == n.producer.id) { a++; if (m.status == MachineStatus.Producing) w++; } return a == 0 ? "none assigned" : w + " working of " + a; }, () => 0d));
            var go = Btn("Open machines", () => { manuTab = "machines"; Rebuild(); }); go.style.alignSelf = Align.FlexStart; pan.Add(go);
            _ = prod; _ = cons;
        }

        private void TickManufacturing() { }
    }
}
