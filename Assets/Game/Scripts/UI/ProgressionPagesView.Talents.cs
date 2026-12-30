using System;
using System.Collections.Generic;
using System.Text;
using InfinityForge.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class ProgressionPagesView
    {
        // Talent tree layout. One node size is used for the whole branch. It is computed from the space the tree area really has
        // (LayoutTalentTree), clamped between a readable minimum and a maximum, and the tree is centred. If even the minimum does not fit,
        // the canvas is larger than the area and the scroll view scrolls (fallback for small windows, big UI scale, future bigger trees).
        private const float MinNodeW = 132f, MaxNodeW = 184f, MinNodeH = 88f, MaxNodeH = 112f, MinGapX = 14f, MaxGapX = 34f, MinGapY = 20f, MaxGapY = 40f, Pad = 16f;
        private float nodeW = 150f, nodeH = 96f, gapX = 20f, gapY = 28f, offsetX = Pad, offsetY = Pad;
        private int treeCols = 1, treeTiers = 1;
        private Vector2 lastTreeViewport;
        private ScrollView talentScroll;
        private readonly Dictionary<string, List<VisualElement>> talentSegments = new Dictionary<string, List<VisualElement>>();

        private VisualElement talentsContent, talentCanvas, talentDetailHost, talentBranchChips;
        private bool talentsSetup;
        private Label talentSummary;
        private Button talentConfirm, talentCancel, talentRespec;
        private TalentBranch branch = TalentBranch.Combat;
        private string selectedTalent;
        private readonly Dictionary<string, VisualElement> talentNodes = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, Label> talentRankLabels = new Dictionary<string, Label>();
        private readonly Dictionary<TalentBranch, Button> branchChipButtons = new Dictionary<TalentBranch, Button>();

        private void SetupTalents(VisualElement content)
        {
            if (talentsSetup && talentsContent == content) { RebuildTalentTree(); return; }
            talentsContent = content; talentsSetup = true;
            content.Clear();
            content.style.flexGrow = 1f;

            var root = new VisualElement(); root.AddToClassList("pg-root");
            var head = UiKit.MakeCard();
            head.AddToClassList("pg-headcard");
            var headLine = new VisualElement(); headLine.AddToClassList("pg-headline");
            talentSummary = RichLabel("", "text", "pg-headline__text");
            UiKit.Tip(talentSummary, () => "Spend talent points on permanent specialisations. Click a talent to read what it does. Double-click it (or press Add rank) to add a pending rank; right-click removes one. Nothing changes until you confirm.");
            headLine.Add(talentSummary);
            var row = new VisualElement(); row.AddToClassList("button-row"); row.AddToClassList("pg-headline__buttons");
            talentConfirm = UiKit.MakeButton("Confirm", ConfirmTalents, ButtonKind.Primary);
            talentCancel = UiKit.MakeButton("Cancel", () => ProgressionRuntime.Talents.CancelPending());
            talentRespec = UiKit.MakeButton("Respec", () =>
            {
                ConfirmRespec("talent", ProgressionRuntime.TalentRespecCost, () =>
                {
                    if (!ProgressionRuntime.TryRespecTalents()) UiOverlay.InsufficientFunds();
                    else UiOverlay.Notify("talent-respec", "Talents reset", "All talent points are available again.", NotificationKind.Info, NotificationPriority.Normal, "check");
                });
            }, ButtonKind.Danger);
            row.Add(talentConfirm); row.Add(talentCancel); row.Add(talentRespec);
            headLine.Add(row);
            head.Add(headLine);
            root.Add(head);

            talentBranchChips = new VisualElement(); talentBranchChips.AddToClassList("pg-chips");
            branchChipButtons.Clear();
            foreach (TalentBranch b in Enum.GetValues(typeof(TalentBranch)))
            {
                TalentBranch captured = b;
                Button chip = UiKit.MakeChip(TalentCatalog.BranchName(b), () => { branch = captured; selectedTalent = null; RebuildTalentTree(); });
                branchChipButtons[b] = chip;
                talentBranchChips.Add(chip);
            }
            root.Add(talentBranchChips);

            var split = new VisualElement(); split.AddToClassList("talent-split");
            var scroll = new ScrollView(ScrollViewMode.VerticalAndHorizontal); scroll.AddToClassList("talent-tree");
            talentScroll = scroll;
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(e =>
            {
                var size = new Vector2(e.newRect.width, e.newRect.height);
                if (size.x < 1f || size.y < 1f || (size - lastTreeViewport).sqrMagnitude < 1f) return;
                lastTreeViewport = size;
                LayoutTalentTree();
            });
            talentCanvas = new VisualElement(); talentCanvas.AddToClassList("talent-canvas");
            talentCanvas.generateVisualContent += DrawTalentLinks;
            scroll.contentContainer.Add(talentCanvas);
            split.Add(scroll);
            var detailScroll = new ScrollView(ScrollViewMode.Vertical); detailScroll.AddToClassList("talent-detail");
            talentDetailHost = detailScroll.contentContainer;
            split.Add(detailScroll);
            root.Add(split);
            content.Add(root);

            RebuildTalentTree();
        }

        private void ConfirmTalents()
        {
            int n = ProgressionRuntime.Talents.ConfirmPending();
            if (n > 0) UiOverlay.Notify("talent-confirm", "Talents updated", n + " rank" + (n == 1 ? "" : "s") + " purchased.", NotificationKind.Good, NotificationPriority.Normal, "check");
        }

        private void RebuildTalentTree()
        {
            if (!talentsSetup) return;
            talentCanvas.Clear(); talentNodes.Clear(); talentRankLabels.Clear(); talentSegments.Clear();
            int maxCol = 0, maxTier = 0;
            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (d.Branch != branch) continue;
                maxCol = Math.Max(maxCol, d.Column); maxTier = Math.Max(maxTier, d.Tier);
                talentCanvas.Add(BuildTalentNode(d));
            }
            treeCols = maxCol + 1; treeTiers = maxTier + 1;
            LayoutTalentTree();
            RefreshTalents();
        }

        /// <summary>
        /// Sizes and positions every node from the space available. The same node size is used for all nodes of the branch;
        /// the spacing grows into spare room (up to a maximum) and the finished tree is centred in the canvas.
        /// </summary>
        private void LayoutTalentTree()
        {
            if (talentCanvas == null) return;
            float vw = lastTreeViewport.x > 1f ? lastTreeViewport.x : 900f, vh = lastTreeViewport.y > 1f ? lastTreeViewport.y : 560f;
            float availW = vw - Pad * 2f, availH = vh - Pad * 2f;

            // width: share the space, keep the nodes between the minimum and maximum, then spend what is left on the gaps
            float w = Mathf.Clamp((availW - (treeCols - 1) * MinGapX) / treeCols, MinNodeW, MaxNodeW);
            float gx = treeCols > 1 ? Mathf.Clamp((availW - treeCols * w) / (treeCols - 1), MinGapX, MaxGapX) : 0f;
            // height: same idea
            float h = Mathf.Clamp((availH - (treeTiers - 1) * MinGapY) / treeTiers, MinNodeH, MaxNodeH);
            float gy = treeTiers > 1 ? Mathf.Clamp((availH - treeTiers * h) / (treeTiers - 1), MinGapY, MaxGapY) : 0f;
            nodeW = w; nodeH = h; gapX = gx; gapY = gy;

            float contentW = treeCols * nodeW + (treeCols - 1) * gapX, contentH = treeTiers * nodeH + (treeTiers - 1) * gapY;
            float canvasW = Mathf.Max(vw - 1f, contentW + Pad * 2f), canvasH = Mathf.Max(vh - 1f, contentH + Pad * 2f);   // 1 px less than the viewport: no scrollbars when it fits exactly
            offsetX = (canvasW - contentW) * 0.5f; offsetY = Mathf.Max(Pad, (canvasH - contentH) * 0.5f);
            talentCanvas.style.width = canvasW; talentCanvas.style.height = canvasH;

            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (d.Branch != branch || !talentNodes.TryGetValue(d.Id, out VisualElement node)) continue;
                node.style.left = offsetX + d.Column * (nodeW + gapX);
                node.style.top = offsetY + d.Tier * (nodeH + gapY);
                node.style.width = nodeW; node.style.height = nodeH;
            }
            talentCanvas.MarkDirtyRepaint();
        }

        private VisualElement BuildTalentNode(TalentDefinition d)
        {
            var node = new VisualElement(); node.AddToClassList("talent-node");
            if (d.Major) node.AddToClassList("talent-node--major");

            // optional small line: MAJOR marker and the cost per rank when it is more than one point
            if (d.Major || d.CostPerRank > 1)
            {
                var meta = new VisualElement(); meta.AddToClassList("talent-node__meta");
                if (d.Major) meta.Add(UiKit.MakeLabel("MAJOR", "talent-node__tag"));
                if (d.CostPerRank > 1) meta.Add(UiKit.MakeLabel(d.CostPerRank + " pts / rank", "talent-node__cost"));
                node.Add(meta);
            }
            var name = UiKit.MakeLabel(d.Name, "talent-node__name");
            var rank = RichLabel("", "talent-node__rank");
            node.Add(name); node.Add(rank);
            talentRankLabels[d.Id] = rank;

            // rank progress segments (one per rank; hidden for very large rank counts so the node never overflows)
            if (d.MaxRank >= 1 && d.MaxRank <= 10)
            {
                var segs = new VisualElement(); segs.AddToClassList("talent-node__segs");
                var list = new List<VisualElement>();
                for (int i = 0; i < d.MaxRank; i++) { var seg = new VisualElement(); seg.AddToClassList("talent-seg"); segs.Add(seg); list.Add(seg); }
                node.Add(segs);
                talentSegments[d.Id] = list;
            }

            node.RegisterCallback<PointerDownEvent>(e =>
            {
                selectedTalent = d.Id;
                var talents = ProgressionRuntime.Talents;
                // A single click only SELECTS the talent so you can read what it does. Double-click (or the Add rank button) adds a pending rank.
                if (e.button == 0) { if (e.clickCount >= 2 && !talents.AddPending(d.Id)) { /* the detail panel explains why */ } }
                else if (e.button == 1) talents.RemovePending(d.Id);
                RefreshTalents();
                e.StopPropagation();
            });
            talentNodes[d.Id] = node;
            return node;
        }

        /// <summary>Connections run from the bottom edge of the prerequisite to the top edge of the dependent talent (never through a node's text).</summary>
        private void DrawTalentLinks(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineWidth = 3f;
            p.lineJoin = LineJoin.Round;
            var talents = ProgressionRuntime.Talents;
            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (d.Branch != branch) continue;
                foreach (TalentPrereq pr in d.Prereqs)
                {
                    if (!TalentCatalog.TryGet(pr.id, out TalentDefinition parent)) continue;
                    bool met = talents.TotalRank(parent.Id) >= pr.rank;
                    p.strokeColor = met ? new Color(0.29f, 0.87f, 0.5f, 0.9f) : new Color(0.42f, 0.5f, 0.6f, 0.7f);
                    float ax = offsetX + parent.Column * (nodeW + gapX) + nodeW * 0.5f, ay = offsetY + parent.Tier * (nodeH + gapY) + nodeH;
                    float bx = offsetX + d.Column * (nodeW + gapX) + nodeW * 0.5f, by = offsetY + d.Tier * (nodeH + gapY);
                    float midY = by - gapY * 0.5f;            // the horizontal run sits in the gap directly above the dependent talent
                    if (midY < ay) midY = (ay + by) * 0.5f;
                    p.BeginPath(); p.MoveTo(new Vector2(ax, ay)); p.LineTo(new Vector2(ax, midY)); p.LineTo(new Vector2(bx, midY)); p.LineTo(new Vector2(bx, by)); p.Stroke();
                }
            }
        }

        private void RefreshTalents()
        {
            if (!talentsSetup) return;
            var talents = ProgressionRuntime.Talents;
            bool hasPending = talents.SpentPending > 0;
            talentSummary.text = "Available: <b>" + talents.Available + "</b>    Spent: " + talents.SpentConfirmed + "    Earned in total: " + talents.Earned +
                                 (hasPending ? "    <color=#4ADE80>Pending: " + talents.SpentPending + "</color>" : "") +
                                 "    (" + Bal.talentPointsPerLevel + " per level; the trees hold more ranks than you can ever buy, so choose)";
            talentConfirm.SetEnabled(hasPending);
            talentCancel.SetEnabled(hasPending);
            double cost = ProgressionRuntime.TalentRespecCost;
            talentRespec.text = cost > 0d ? "Respec (" + N(cost) + ")" : "Respec (free)";
            talentRespec.SetEnabled(talents.SpentConfirmed > 0);

            foreach (var kv in branchChipButtons)
            {
                kv.Value.text = TalentCatalog.BranchName(kv.Key) + " (" + talents.BranchPoints(kv.Key, true) + ")";
                kv.Value.EnableInClassList("chip--active", kv.Key == branch);
            }

            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (!talentNodes.TryGetValue(d.Id, out VisualElement node)) continue;
                TalentNodeState state = talents.NodeState(d);
                node.EnableInClassList("talent-node--locked", state == TalentNodeState.Locked);
                node.EnableInClassList("talent-node--available", state == TalentNodeState.Available);
                node.EnableInClassList("talent-node--purchased", state == TalentNodeState.Purchased);
                node.EnableInClassList("talent-node--maxed", state == TalentNodeState.Maxed);
                node.EnableInClassList("talent-node--selected", d.Id == selectedTalent);
                int rank = talents.Rank(d.Id), pend = talents.PendingRank(d.Id);
                talentRankLabels[d.Id].text = "Rank " + (rank + pend) + " / " + d.MaxRank + (pend > 0 ? " <color=#4ADE80>(+" + pend + ")</color>" : "");
                if (talentSegments.TryGetValue(d.Id, out List<VisualElement> segs))
                    for (int i = 0; i < segs.Count; i++)
                    {
                        segs[i].EnableInClassList("talent-seg--on", i < rank);
                        segs[i].EnableInClassList("talent-seg--pending", i >= rank && i < rank + pend);
                    }
            }
            talentCanvas.MarkDirtyRepaint();
            RebuildTalentDetail();
        }

        private void RebuildTalentDetail()
        {
            talentDetailHost.Clear();
            if (selectedTalent == null || !TalentCatalog.TryGet(selectedTalent, out TalentDefinition d))
            {
                VisualElement hint = UiKit.MakeCard("Select a talent");
                hint.Add(UiKit.MakeLabel("Click a talent to see what it does, what it needs and how it changes your stats.", "text", "text--small", "text--muted"));
                talentDetailHost.Add(hint);
                return;
            }

            var talents = ProgressionRuntime.Talents;
            VisualElement card = UiKit.MakeCard(d.Name + (d.Major ? "  (major)" : ""));
            card.Add(UiKit.MakeLabel(TalentCatalog.BranchName(d.Branch) + " branch, tier " + (d.Tier + 1), "text", "text--small", "text--muted"));
            card.Add(UiKit.MakeLabel("Rank " + talents.Rank(d.Id) + (talents.PendingRank(d.Id) > 0 ? " (+" + talents.PendingRank(d.Id) + " pending)" : "") + " of " + d.MaxRank + ".  Cost: " + d.CostPerRank + " point" + (d.CostPerRank == 1 ? "" : "s") + " per rank.", "text"));
            card.Add(UiKit.MakeLabel("Each rank: " + TalentCatalog.DescribeEffects(d.Effects).Replace(" per rank", ""), "text", "text--small"));
            if (talents.TotalRank(d.Id) > 0)
            {
                var cur = new List<StatBonus>(); TalentState.BonusesForRank(d, talents.TotalRank(d.Id), cur);
                card.Add(UiKit.MakeLabel("Current total: " + DescribeList(cur), "text", "text--small"));
            }
            card.Add(UiKit.MakeLabel("Requirements", "text", "text--small", "text--muted"));
            card.Add(RequirementLine("Character level " + d.RequiredLevel, ProgressionRuntime.CharacterLevelValue >= d.RequiredLevel));
            if (d.RequiredBranchPoints > 0) card.Add(RequirementLine(d.RequiredBranchPoints + " points in " + TalentCatalog.BranchName(d.Branch), talents.BranchPoints(d.Branch, true) >= d.RequiredBranchPoints));
            foreach (TalentPrereq pr in d.Prereqs)
            {
                string pn = TalentCatalog.TryGet(pr.id, out TalentDefinition pd) ? pd.Name : pr.id;
                card.Add(RequirementLine(pn + " rank " + pr.rank, talents.TotalRank(pr.id) >= pr.rank));
            }
            string why = talents.WhyNotAdd(d);
            card.Add(UiKit.MakeLabel(why == null ? "You can add a rank." : why, "text", "text--small", why == null ? "pg-better" : "pg-worse"));

            // what one more rank would change (includes your other pending ranks)
            if (talents.TotalRank(d.Id) < d.MaxRank)
            {
                var pending = new List<StatBonus>(); talents.CollectPending(pending);
                var withNext = new List<StatBonus>(pending); TalentState.BonusesForRank(d, 1, withNext);
                int cat = EquippedCategory;
                card.Add(UiKit.MakeLabel("One more rank", "text", "text--small", "text--muted"));
                var seen = new HashSet<StatId>();
                foreach (BonusSpec e in d.Effects)
                {
                    if (!seen.Add(e.stat)) continue;
                    if (e.category >= 0 && e.category != cat) { card.Add(UiKit.MakeLabel(StatInfo.Name(e.stat) + ": only for " + CategoryName(e.category) + " (not your equipped weapon)", "text", "text--small", "text--muted")); continue; }
                    double now = Engine.GetWith(e.stat, pending, cat), next = Engine.GetWith(e.stat, withNext, cat);
                    bool noGain = Math.Abs(next - now) < 1e-12;
                    var row = new VisualElement(); row.AddToClassList("stat-line");
                    row.Add(UiKit.MakeLabel(StatInfo.Name(e.stat), "stat-line__label"));
                    row.Add(RichLabel(noGain ? StatInfo.Format(e.stat, now) + "  (no effect: at a cap)" : Change(StatInfo.Format(e.stat, now), StatInfo.Format(e.stat, next), true, true, now, next), "stat-line__value"));
                    card.Add(row);
                }
                if (IsAutomationTalent(d) && shootingRange != null && shootingRange.Facility != null && shootingRange.Facility.IsUnlocked)
                {
                    double a = RangeIncomeWith(pending), b = RangeIncomeWith(withNext);
                    var row = new VisualElement(); row.AddToClassList("stat-line");
                    row.Add(UiKit.MakeLabel("Shooting Range income", "stat-line__label"));
                    row.Add(RichLabel(Change(N(a) + "/s", N(b) + "/s", true, true, a, b), "stat-line__value"));
                    card.Add(row);
                }
            }
            var buttons = new VisualElement(); buttons.AddToClassList("button-row");
            Button add = UiKit.MakeButton("Add rank", () => { talents.AddPending(d.Id); RefreshTalents(); }, ButtonKind.Primary);
            add.SetEnabled(why == null);
            Button remove = UiKit.MakeButton("Remove pending", () => { talents.RemovePending(d.Id); RefreshTalents(); });
            remove.SetEnabled(talents.PendingRank(d.Id) > 0);
            buttons.Add(add); buttons.Add(remove);
            card.Add(buttons);
            talentDetailHost.Add(card);
        }

        private static bool IsAutomationTalent(TalentDefinition d)
        {
            foreach (BonusSpec e in d.Effects)
                if (e.stat == StatId.AutomationProduction || e.stat == StatId.RobotAccuracy || e.stat == StatId.RobotFireRate || e.stat == StatId.TargetRewards) return true;
            return false;
        }

        private static string CategoryName(int category) => category == 0 ? "pistols" : category == 1 ? "SMGs" : category == 2 ? "assault rifles" : "that weapon type";

        private static Label RequirementLine(string text, bool met)
        {
            return UiKit.MakeLabel((met ? "\u2713 " : "\u2717 ") + text, "text", "text--small", met ? "pg-better" : "pg-worse");
        }

        private static string DescribeList(List<StatBonus> bonuses)
        {
            var parts = new List<string>();
            foreach (StatBonus b in bonuses) parts.Add(TalentCatalog.DescribeBonus(new BonusSpec(b.stat, b.kind, b.value, b.category)));
            return string.Join(", ", parts);
        }

        /// <summary>Keyboard use: Enter confirms pending attribute points or talent ranks, Backspace cancels them (only while those pages are open).</summary>
        private void HandleKeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            bool confirm = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            bool cancel = kb.backspaceKey.wasPressedThisFrame;
            if (!confirm && !cancel) return;
            if (openPage == "talents") { if (confirm) ConfirmTalents(); else ProgressionRuntime.Talents.CancelPending(); }
            else if (openPage == "character" && charTabs != null && charTabs.Selected == "attributes")
            {
                if (confirm) ProgressionRuntime.Attributes.ConfirmPending(); else ProgressionRuntime.Attributes.CancelPending();
            }
        }
    }
}
