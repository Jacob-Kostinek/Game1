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
        private const float NodeW = 132f, NodeH = 74f, ColStep = 152f, TierStep = 104f, Pad = 20f;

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
            root.Add(UiKit.MakeSectionHeader("Talents", "Spend talent points on permanent specialisations. Left-click a talent to add a pending rank, right-click to remove one. Nothing changes until you confirm."));

            var head = UiKit.MakeCard();
            talentSummary = RichLabel("", "text");
            head.Add(talentSummary);
            var row = new VisualElement(); row.AddToClassList("button-row");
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
            head.Add(row);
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
            talentCanvas.Clear(); talentNodes.Clear(); talentRankLabels.Clear();
            int maxCol = 0, maxTier = 0;
            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (d.Branch != branch) continue;
                maxCol = Math.Max(maxCol, d.Column); maxTier = Math.Max(maxTier, d.Tier);
                talentCanvas.Add(BuildTalentNode(d));
            }
            talentCanvas.style.width = Pad * 2f + maxCol * ColStep + NodeW;
            talentCanvas.style.height = Pad * 2f + maxTier * TierStep + NodeH;
            RefreshTalents();
        }

        private VisualElement BuildTalentNode(TalentDefinition d)
        {
            var node = new VisualElement(); node.AddToClassList("talent-node");
            if (d.Major) node.AddToClassList("talent-node--major");
            node.style.left = Pad + d.Column * ColStep;
            node.style.top = Pad + d.Tier * TierStep;
            var name = UiKit.MakeLabel(d.Name, "talent-node__name");
            var rank = RichLabel("", "talent-node__rank");
            node.Add(name); node.Add(rank);
            talentRankLabels[d.Id] = rank;
            node.RegisterCallback<PointerDownEvent>(e =>
            {
                selectedTalent = d.Id;
                var talents = ProgressionRuntime.Talents;
                if (e.button == 0) { if (!talents.AddPending(d.Id)) { /* the detail panel explains why */ } }
                else if (e.button == 1) talents.RemovePending(d.Id);
                RefreshTalents();
                e.StopPropagation();
            });
            talentNodes[d.Id] = node;
            return node;
        }

        private void DrawTalentLinks(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineWidth = 3f;
            var talents = ProgressionRuntime.Talents;
            foreach (TalentDefinition d in TalentCatalog.All)
            {
                if (d.Branch != branch) continue;
                foreach (TalentPrereq pr in d.Prereqs)
                {
                    if (!TalentCatalog.TryGet(pr.id, out TalentDefinition parent)) continue;
                    bool met = talents.TotalRank(parent.Id) >= pr.rank;
                    p.strokeColor = met ? new Color(0.29f, 0.87f, 0.5f, 0.9f) : new Color(0.42f, 0.5f, 0.6f, 0.7f);
                    Vector2 a = new Vector2(Pad + parent.Column * ColStep + NodeW * 0.5f, Pad + parent.Tier * TierStep + NodeH);
                    Vector2 b = new Vector2(Pad + d.Column * ColStep + NodeW * 0.5f, Pad + d.Tier * TierStep);
                    p.BeginPath(); p.MoveTo(a); p.LineTo(new Vector2(a.x, (a.y + b.y) * 0.5f)); p.LineTo(new Vector2(b.x, (a.y + b.y) * 0.5f)); p.LineTo(b); p.Stroke();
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
                talentRankLabels[d.Id].text = (rank + pend) + " / " + d.MaxRank + (pend > 0 ? " <color=#4ADE80>(+" + pend + ")</color>" : "") + (d.CostPerRank > 1 ? "   " + d.CostPerRank + " pts" : "");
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
