using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string resBranch = "0"; private string resSelected = "";
        private float resZoom = 1f; private Vector2 resScroll;
        private const float ResW = 250f, ResH = 96f, ResCol = 330f, ResRow = 120f, ResPad = 20f;
        private readonly Dictionary<string, VisualElement> resNodeViews = new Dictionary<string, VisualElement>();

        private static string BranchTabName(ResearchBranch b)
        {
            int done = 0, total = 0; var rs = IndustryRuntime.Research;
            foreach (ResearchNode n in ResearchCatalog.Of(b)) { total += n.maxRank; done += Math.Min(rs.Rank(n.id), n.maxRank); }
            return ResearchCatalog.BranchName(b) + "  " + done + "/" + total;
        }

        private void BuildResearch(VisualElement root)
        {
            if (!IndustryRuntime.Research.unlocked) { BuildLockedFacility(root, "research", "Permanent technologies. Costs are paid when a project starts; cancelling refunds everything."); return; }
            Header(root, "Permanent technologies. Costs are paid when a project starts; cancelling refunds everything.");
            var rs = IndustryRuntime.Research;

            var stats = new VisualElement(); stats.AddToClassList("ind-stats"); root.Add(stats);
            AddStat(stats, "Active projects", () => rs.active.Count + " / " + IndustryRuntime.ResearchStations + " stations");
            AddStat(stats, "Queue", () => rs.queue.Count + " / " + FacilityService.MaxQueue);
            AddStat(stats, "Research speed", () => "\u00D7" + ProductionContext.Capture().ResearchSpeed.ToString("0.00", Inv));
            AddStat(stats, "Technologies maxed", () => { int d = 0; foreach (ResearchNode n in ResearchCatalog.All) if (rs.Rank(n.id) >= n.maxRank) d++; return d + " / " + ResearchCatalog.All.Count; });

            // active + queue (compact strip)
            var strip = new VisualElement(); strip.style.flexDirection = FlexDirection.Row; strip.style.flexShrink = 0f; strip.style.marginBottom = 6; root.Add(strip);
            if (rs.active.Count == 0) { var idle = new VisualElement(); idle.AddToClassList("ind-card"); idle.style.flexGrow = 1f; idle.Add(L("No research running. Pick a technology below and press Research.", "ind-muted")); strip.Add(idle); }
            for (int i = 0; i < rs.active.Count; i++)
            {
                ActiveResearch a = rs.active[i]; int idx = i; ResearchNode n = ResearchCatalog.Get(a.nodeId); if (n == null) continue;
                var card = new VisualElement(); card.AddToClassList("ind-card"); card.style.flexGrow = 1f; card.style.flexBasis = 0; card.style.marginRight = 6; strip.Add(card);
                var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; card.Add(head);
                Label t = L(n.name + "  rank " + a.rank, "ind-card__title"); t.style.flexGrow = 1f; head.Add(t);
                head.Add(Btn("Cancel", () => UiOverlay.Confirm("Cancel research?", "Progress is lost; everything paid is refunded in full.", "Cancel research", false, () => { FacilityService.TryCancelActive(idx); Rebuild(); }), ButtonKind.Ghost, "Stops this project and refunds everything that was paid."));
                card.Add(ProgressRow(pageLive, () => a.duration > 0d ? (float)(a.elapsed / a.duration) : 0f, () => "Progress", () => { double sp = Math.Max(0.01d, ProductionContext.Capture().ResearchSpeed); return UiFormat.Duration(Math.Max(0d, (a.duration - a.elapsed) / sp)) + " left"; }));
            }
            if (rs.queue.Count > 0)
            {
                var q = new VisualElement(); q.AddToClassList("ind-card"); q.style.flexShrink = 0f; q.style.maxWidth = 340; strip.Add(q);
                q.Add(L("Queue", "ind-card__title"));
                var chips = new VisualElement(); chips.style.flexDirection = FlexDirection.Row; chips.style.flexWrap = Wrap.Wrap; q.Add(chips);
                for (int i = 0; i < rs.queue.Count; i++) { int qi = i; ResearchNode qn = ResearchCatalog.Get(rs.queue[i]); Button c = UiKit.MakeChip((i + 1) + ". " + (qn != null ? qn.name : "?") + "  \u2715", () => { FacilityService.TryDequeue(qi); Rebuild(); }); c.focusable = false; UiKit.Tip(c, () => "Remove from the queue (nothing was paid yet)."); chips.Add(c); }
            }

            // branch tabs
            var tabs = new UiTabs(); tabs.AddToClassList("wp-tabs");
            foreach (ResearchBranch b in Enum.GetValues(typeof(ResearchBranch))) tabs.Add(((int)b).ToString(), BranchTabName(b));
            tabs.Add("lab", "Laboratory upgrades");
            tabs.Select(resBranch, false); tabs.Changed += id => { resBranch = id; Rebuild(); }; root.Add(tabs);
            if (resBranch == "lab") { var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("ind-list"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; root.Add(sc); UpgradeList(sc.contentContainer, FacilityCatalog.LabUpgrades, pageLive); return; }

            Split(root, 0.62f, out VisualElement left, out VisualElement right);
            BuildResearchTree(left, (ResearchBranch)int.Parse(resBranch), right);
        }

        private void BuildResearchTree(VisualElement host, ResearchBranch branch, VisualElement detailHost)
        {
            var rs = IndustryRuntime.Research; List<ResearchNode> nodes = ResearchCatalog.Of(branch); resNodeViews.Clear();
            var tools = Toolbar(host); tools.style.marginBottom = 2;
            tools.Add(L("Mouse wheel zooms, drag the background to pan.", "ind-muted"));
            int maxCol = 0, maxRow = 0; foreach (ResearchNode n in nodes) { maxCol = Math.Max(maxCol, n.column); maxRow = Math.Max(maxRow, n.row); }
            float bw = ResPad * 2 + maxCol * ResCol + ResW, bh = ResPad * 2 + maxRow * ResRow + ResH;

            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal); scroll.AddToClassList("ind-list"); scroll.style.flexGrow = 1f; scroll.style.flexShrink = 1f; host.Add(scroll);
            var wrapper = new VisualElement(); wrapper.style.flexShrink = 0f; scroll.Add(wrapper);
            var canvas = new VisualElement(); canvas.style.position = Position.Absolute; canvas.style.left = 0; canvas.style.top = 0; canvas.style.width = bw; canvas.style.height = bh; canvas.style.transformOrigin = new TransformOrigin(0f, 0f, 0f); wrapper.Add(canvas);
            Action applyZoom = () => { wrapper.style.width = bw * resZoom; wrapper.style.height = bh * resZoom; canvas.style.scale = new Scale(new Vector3(resZoom, resZoom, 1f)); };
            tools.Add(Btn("\u2212", () => { resZoom = Mathf.Max(0.6f, resZoom - 0.15f); applyZoom(); }, ButtonKind.Ghost, "Zoom out"));
            tools.Add(Btn("+", () => { resZoom = Mathf.Min(1.6f, resZoom + 0.15f); applyZoom(); }, ButtonKind.Ghost, "Zoom in"));
            tools.Add(Btn("Reset", () => { resZoom = 1f; applyZoom(); }, ButtonKind.Ghost, "Zoom 100 %"));
            applyZoom();
            scroll.RegisterCallback<WheelEvent>(e => { resZoom = Mathf.Clamp(resZoom - Mathf.Sign(e.delta.y) * 0.1f, 0.6f, 1.6f); applyZoom(); e.StopPropagation(); }, TrickleDown.TrickleDown);
            bool dragging = false; Vector2 dragStart = Vector2.zero, offStart = Vector2.zero;
            scroll.RegisterCallback<PointerDownEvent>(e => { if (e.target == scroll.contentViewport || e.target == wrapper || e.target == canvas) { dragging = true; dragStart = e.position; offStart = scroll.scrollOffset; scroll.CapturePointer(e.pointerId); } });
            scroll.RegisterCallback<PointerMoveEvent>(e => { if (dragging) scroll.scrollOffset = offStart - ((Vector2)e.position - dragStart); });
            scroll.RegisterCallback<PointerUpEvent>(e => { if (dragging) { dragging = false; scroll.ReleasePointer(e.pointerId); } });
            scroll.schedule.Execute(() => scroll.scrollOffset = resScroll).StartingIn(1);
            scroll.verticalScroller.valueChanged += v => resScroll.y = v; scroll.horizontalScroller.valueChanged += v => resScroll.x = v;

            var byId = new Dictionary<string, ResearchNode>(); foreach (ResearchNode n in nodes) byId[n.id] = n;
            var lines = new VisualElement { pickingMode = PickingMode.Ignore }; lines.style.position = Position.Absolute; lines.style.left = 0; lines.style.top = 0; lines.style.width = bw; lines.style.height = bh; canvas.Add(lines);
            lines.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D; p.lineWidth = 2.5f;
                foreach (ResearchNode n in nodes) foreach (ResearchPrereq pr in n.prereqs)
                {
                    if (!byId.TryGetValue(pr.id, out ResearchNode from)) continue;
                    bool done = rs.Rank(from.id) >= pr.rank; p.strokeColor = done ? new Color(0.38f, 0.65f, 0.98f, 0.95f) : new Color(0.45f, 0.52f, 0.62f, 0.55f);
                    Vector2 a = new Vector2(ResPad + from.column * ResCol + ResW, ResPad + from.row * ResRow + ResH * 0.5f), b = new Vector2(ResPad + n.column * ResCol, ResPad + n.row * ResRow + ResH * 0.5f);
                    float mx = b.x - (ResCol - ResW) * 0.5f;                                           // the vertical run is in the gutter, never across a node
                    p.BeginPath(); p.MoveTo(a); p.LineTo(new Vector2(mx, a.y)); p.LineTo(new Vector2(mx, b.y)); p.LineTo(b); p.Stroke();
                }
            };
            foreach (ResearchNode n in nodes)
            {
                ResearchNode node = n; var el = new VisualElement(); el.AddToClassList("ind-node"); el.style.left = ResPad + n.column * ResCol; el.style.top = ResPad + n.row * ResRow; el.style.width = ResW; el.style.height = ResH;
                el.style.flexDirection = FlexDirection.Row; el.style.alignItems = Align.Center;
                string icon = UiIcons.Has(n.icon) ? n.icon : "research"; el.Add(UiIcons.Create(icon, 36f, new Color(0.97f, 0.98f, 0.99f), new Color(0.38f, 0.65f, 0.98f)));
                Stack(el, n.name, out Label nm, out Label sub, true); nm.style.maxHeight = 46; nm.style.fontSize = 17;
                listLive.Add(() =>
                {
                    NodeStatus st = FacilityService.StatusOf(node); int rank = rs.Rank(node.id);
                    SetText(sub, rank + " / " + node.maxRank + "  " + (st == NodeStatus.Maxed ? "Maxed" : st == NodeStatus.InProgress ? "In progress" : st == NodeStatus.Queued ? "Queued" : st == NodeStatus.Available ? "Available" : st == NodeStatus.Unavailable ? "Unavailable" : "Locked"));
                    SetClass(el, "ind-node--available", st == NodeStatus.Available); SetClass(el, "ind-node--progress", st == NodeStatus.InProgress || st == NodeStatus.Queued); SetClass(el, "ind-node--maxed", st == NodeStatus.Maxed);
                    SetClass(el, "ind-node--locked", st == NodeStatus.Locked || st == NodeStatus.Unavailable); SetClass(el, "ind-node--selected", node.id == resSelected);
                });
                UiKit.Tip(el, () => node.name + "\n" + node.description);
                el.RegisterCallback<ClickEvent>(e => { resSelected = node.id; BuildResearchDetail(detailHost, node); listLive.Run(); });
                canvas.Add(el); resNodeViews[n.id] = el;
            }
            ResearchNode sel = ResearchCatalog.Get(resSelected); if (sel == null || sel.branch != branch) { sel = nodes.Count > 0 ? nodes[0] : null; resSelected = sel != null ? sel.id : ""; }
            if (sel != null) BuildResearchDetail(detailHost, sel);
        }

        private void BuildResearchDetail(VisualElement host, ResearchNode n)
        {
            detailLive.Clear(); var rs = IndustryRuntime.Research; DetailFrame(host, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            head.Add(UiIcons.Create(UiIcons.Has(n.icon) ? n.icon : "research", 44f, new Color(0.97f, 0.98f, 0.99f), new Color(0.38f, 0.65f, 0.98f)));
            head.Add(L(n.name, "ind-head2__name")); head.Add(LiveLabel(detailLive, () => rs.Rank(n.id) + " / " + n.maxRank, "ind-pill"));
            body.Add(LiveLabel(detailLive, () => { NodeStatus s = FacilityService.StatusOf(n); string b = FacilityService.BlockerOf(n); return ResearchCatalog.BranchName(n.branch) + "  \u00B7  " + (s == NodeStatus.Locked || s == NodeStatus.Unavailable ? (b ?? "Locked") : s.ToString()); }, "ind-muted"));
            body.Add(L(n.description, "ind-muted"));
            body.Add(Section("Effects"));
            body.Add(Kv(detailLive, "Current", () => rs.Rank(n.id) > 0 ? n.EffectText(rs.Rank(n.id)) : "None yet"));
            body.Add(Kv(detailLive, "Next rank", () => rs.Rank(n.id) >= n.maxRank ? "Maximum rank" : n.EffectText(rs.Rank(n.id) + 1)));
            if (n.prereqs.Count > 0)
            {
                body.Add(Section("Prerequisites"));
                foreach (ResearchPrereq pr in n.prereqs)
                {
                    ResearchPrereq p = pr; ResearchNode pn = ResearchCatalog.Get(p.id); var row = new VisualElement(); row.AddToClassList("ind-cost"); Label mark = L("", "ind-cost__mark"); row.Add(mark);
                    row.Add(L((pn != null ? pn.name : p.id) + " rank " + p.rank, "ind-cost__name")); row.Add(Link("Show", () => { if (pn != null && resNodeViews.ContainsKey(pn.id)) { resSelected = pn.id; BuildResearchDetail(host, pn); listLive.Run(); } }));
                    detailLive.Add(() => { bool ok = rs.Rank(p.id) >= p.rank; SetText(mark, ok ? "\u2713" : "\u2717"); SetClass(mark, "ind-good", ok); SetClass(mark, "ind-bad", !ok); }); body.Add(row);
                }
            }
            foreach (Req r in n.requirements) body.Add(ReqLine(detailLive, r));
            int next = Math.Min(n.maxRank, rs.Rank(n.id) + 1);
            var costs = new List<Cost>(); ResearchCatalog.CostFor(n, next, costs, out double money);
            body.Add(Section("Cost of rank " + next)); CostBlock(detailLive, body, costs, money, 1L, true);
            body.Add(Kv(detailLive, "Duration", () => UiFormat.Duration(ResearchCatalog.DurationFor(n, next) / Math.Max(0.01d, ProductionContext.Capture().ResearchSpeed)) + "  (at your research speed)"));
            actions.Add(LiveBtn(detailLive, () => FacilityService.StatusOf(n) == NodeStatus.Maxed ? "Maxed" : "Research rank " + FacilityService.NextRank(n), () => { if (!FacilityService.TryQueue(n.id, out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary,
                () => { if (FacilityService.NextRank(n) > n.maxRank) return "Already at maximum rank."; string b = FacilityService.BlockerOf(n); if (b != null) return b; return rs.queue.Count >= FacilityService.MaxQueue ? "The queue is full." : null; }));
            actions.Add(L("Starts at once when a station is free and you can pay; otherwise it waits in the queue.", "ind-actions__note"));
        }

        private void TickResearch() { }
    }
}
