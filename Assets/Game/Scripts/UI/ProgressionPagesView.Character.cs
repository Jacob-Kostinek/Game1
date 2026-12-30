using System;
using System.Collections.Generic;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class ProgressionPagesView
    {
        private VisualElement charContent;
        private bool charSetup;
        private UiTabs charTabs;
        private Button attributesTab;
        private readonly Dictionary<string, VisualElement> charBodies = new Dictionary<string, VisualElement>();
        private Label bannerText;
        private VisualElement banner;

        // attributes tab
        private Label attrSummary;
        private Button confirmButton, cancelButton, respecButton;
        private readonly Label[] attrValue = new Label[ProgressionBalance.AttributeCount];
        private readonly Label[] attrNote = new Label[ProgressionBalance.AttributeCount];
        private readonly Button[][] attrButtons = new Button[ProgressionBalance.AttributeCount][];
        private VisualElement projectedHost;

        // statistics tab
        private VisualElement statsHost;

        private void SetupCharacter(VisualElement content)
        {
            if (charSetup && charContent == content) return;
            charContent = content;
            charSetup = true;
            charBodies.Clear();

            ScrollView scroll = content.Q<ScrollView>("character-scroll");
            VisualElement page = content.Q(className: "character-page");
            VisualElement left = content.Q(className: "character-left");
            VisualElement right = content.Q(className: "character-right");
            if (scroll == null || page == null || left == null || right == null)
            {
                Debug.LogWarning("ProgressionPagesView: the Character page layout was not recognised; the new tabs are not shown.");
                charSetup = false;
                return;
            }

            // Move the existing blocks into tab bodies (their element references stay valid, so the existing page code keeps working).
            left.RemoveFromHierarchy(); right.RemoveFromHierarchy(); page.RemoveFromHierarchy();
            left.style.width = StyleKeyword.Auto; left.style.flexGrow = 0f; left.style.flexShrink = 0f; left.style.flexBasis = StyleKeyword.Auto; left.style.marginRight = 0f;
            right.style.width = StyleKeyword.Auto; right.style.flexGrow = 0f; right.style.flexShrink = 0f; right.style.flexBasis = StyleKeyword.Auto; // the page was a ROW (basis 0 = width); inside a column basis 0 would mean zero HEIGHT

            var root = new VisualElement(); root.AddToClassList("pg-root");
            banner = new VisualElement(); banner.AddToClassList("pg-banner");
            bannerText = RichLabel("", "pg-banner__text");
            banner.Add(bannerText);
            root.Add(banner);

            charTabs = new UiTabs();
            charTabs.Add("overview", "Overview");
            attributesTab = charTabs.Add("attributes", "Attributes");
            charTabs.Add("training", "Training");
            charTabs.Add("stats", "Detailed Statistics");
            charTabs.Changed += ShowCharTab;
            root.Add(charTabs);

            var body = new VisualElement(); body.AddToClassList("pg-body");
            root.Add(body);

            var overview = new VisualElement(); overview.Add(left); charBodies["overview"] = overview;
            var attributes = BuildAttributesTab(); charBodies["attributes"] = attributes;
            var training = new VisualElement(); training.Add(right); charBodies["training"] = training;
            statsHost = new VisualElement(); statsHost.AddToClassList("pg-fill"); charBodies["stats"] = statsHost;
            foreach (var kv in charBodies) { body.Add(kv.Value); kv.Value.style.display = DisplayStyle.None; }
            charBodies["overview"].style.display = DisplayStyle.Flex;

            scroll.contentContainer.Clear();
            scroll.contentContainer.Add(root);
        }

        private void ShowCharTab(string id)
        {
            foreach (var kv in charBodies) kv.Value.style.display = kv.Key == id ? DisplayStyle.Flex : DisplayStyle.None;
            dirty = true;
        }

        private void RefreshCharacter()
        {
            if (!charSetup) return;
            var attrs = ProgressionRuntime.Attributes;
            var talents = ProgressionRuntime.Talents;
            int a = attrs.UnspentConfirmed, t = talents.AvailableConfirmed;
            banner.style.display = (a > 0 || t > 0) ? DisplayStyle.Flex : DisplayStyle.None;
            bannerText.text = (a > 0 ? "<b>" + a + "</b> attribute point" + (a == 1 ? "" : "s") : "") + (a > 0 && t > 0 ? " and " : "") +
                              (t > 0 ? "<b>" + t + "</b> talent point" + (t == 1 ? "" : "s") : "") + " available to spend.";
            banner.EnableInClassList("pg-banner--warn", false);
            if (attributesTab != null) attributesTab.text = a > 0 ? "Attributes (" + a + ")" : "Attributes";

            if (charTabs.Selected == "attributes") RefreshAttributes();
            else if (charTabs.Selected == "stats") RefreshStatistics();
        }

        // ------------------------------------------------------------------ attributes tab

        private VisualElement BuildAttributesTab()
        {
            var root = new VisualElement();
            root.AddToClassList("pg-fill");

            var head = UiKit.MakeCard("Attribute points");
            attrSummary = RichLabel("", "text");
            var headLine = new VisualElement(); headLine.AddToClassList("pg-headline");
            headLine.Add(attrSummary);
            attrSummary.AddToClassList("pg-headline__text");
            UiKit.Tip(attrSummary, () => "Choose points, then confirm. Pending points do nothing until you confirm, and you can remove them for free. Respec returns every confirmed point for money.");
            var row = new VisualElement(); row.AddToClassList("button-row"); row.AddToClassList("pg-headline__buttons");
            confirmButton = UiKit.MakeButton("Confirm", () => { int n = ProgressionRuntime.Attributes.ConfirmPending(); if (n > 0) UiOverlay.Notify("attr-confirm", "Attributes updated", n + " point" + (n == 1 ? "" : "s") + " spent.", NotificationKind.Good, NotificationPriority.Normal, "check"); }, ButtonKind.Primary);
            cancelButton = UiKit.MakeButton("Cancel", () => ProgressionRuntime.Attributes.CancelPending());
            respecButton = UiKit.MakeButton("Respec", () =>
            {
                double cost = ProgressionRuntime.AttributeRespecCost;
                ConfirmRespec("attribute", cost, () =>
                {
                    if (!ProgressionRuntime.TryRespecAttributes()) UiOverlay.InsufficientFunds();
                    else UiOverlay.Notify("attr-respec", "Attributes reset", "All attribute points are available again.", NotificationKind.Info, NotificationPriority.Normal, "check");
                });
            }, ButtonKind.Danger);
            row.Add(confirmButton); row.Add(cancelButton); row.Add(respecButton);
            headLine.Add(row);
            head.Add(headLine);
            head.AddToClassList("pg-headcard");
            root.Add(head);

            var cols = new VisualElement(); cols.AddToClassList("pg-cols");
            var listCol = new VisualElement(); listCol.AddToClassList("pg-col");
            var list = UiKit.MakeCard("Attributes");
            for (int i = 0; i < ProgressionBalance.AttributeCount; i++) list.Add(BuildAttributeRow((AttributeId)i));
            listCol.Add(list);
            cols.Add(listCol);

            var projCol = new VisualElement(); projCol.AddToClassList("pg-col");
            projectedHost = UiKit.MakeCard("Current and projected stats");
            projCol.Add(projectedHost);
            cols.Add(projCol);
            root.Add(cols);
            return root;
        }

        private VisualElement BuildAttributeRow(AttributeId id)
        {
            int idx = (int)id;
            var wrap = new VisualElement(); wrap.AddToClassList("pg-attr");
            var row = new VisualElement(); row.AddToClassList("pg-row");
            row.Add(UiKit.MakeLabel(id.ToString(), "pg-row__name"));
            var desc = UiKit.MakeLabel(AttributeAllocation.Describe(id, Bal), "pg-row__desc");
            row.Add(desc);
            attrValue[idx] = RichLabel("0", "pg-row__value");
            row.Add(attrValue[idx]);

            var buttons = new VisualElement(); buttons.AddToClassList("pg-btn-row");
            var minus = UiKit.MakeButton("-", () => ProgressionRuntime.Attributes.RemovePending(id, 1));
            var plus1 = UiKit.MakeButton("+1", () => ProgressionRuntime.Attributes.AddPending(id, 1));
            var plus5 = UiKit.MakeButton("+5", () => ProgressionRuntime.Attributes.AddPending(id, 5));
            var plus10 = UiKit.MakeButton("+10", () => ProgressionRuntime.Attributes.AddPending(id, 10));
            var max = UiKit.MakeButton("Max", () => ProgressionRuntime.Attributes.AddPending(id, int.MaxValue));
            var clear = UiKit.MakeButton("x", () => ProgressionRuntime.Attributes.RemovePending(id, int.MaxValue));
            UiKit.Tip(minus, () => "Remove one pending point.");
            UiKit.Tip(clear, () => "Remove all pending points from this attribute.");
            UiKit.Tip(max, () => "Put every unspent point here (check the notes on caps first).");
            buttons.Add(minus); buttons.Add(plus1); buttons.Add(plus5); buttons.Add(plus10); buttons.Add(max); buttons.Add(clear);
            row.Add(buttons);
            attrButtons[idx] = new[] { minus, plus1, plus5, plus10, max, clear };
            wrap.Add(row);
            attrNote[idx] = UiKit.MakeLabel("", "pg-row__note");
            attrNote[idx].style.display = DisplayStyle.None;
            wrap.Add(attrNote[idx]);
            return wrap;
        }

        /// <summary>The stat a caps note refers to for an attribute (null = no cap involved).</summary>
        private static StatId? CappedStatOf(AttributeId id)
        {
            switch (id)
            {
                case AttributeId.Precision: return StatId.CritChance;
                case AttributeId.Agility: return StatId.MoveSpeed;
                case AttributeId.Dexterity: return StatId.AttackSpeed;
                case AttributeId.Recovery: return StatId.HealthRegen;
                case AttributeId.Luck: return StatId.RarityWeighting;
                default: return null;
            }
        }

        private string CapNote(AttributeId id, List<StatBonus> pendingBonuses, int category)
        {
            ProgressionBalance b = Bal;
            var attrs = ProgressionRuntime.Attributes;
            switch (id)
            {
                case AttributeId.Precision:
                    {
                        double now = Engine.Get(StatId.CritChance, category), proj = Engine.GetWith(StatId.CritChance, pendingBonuses, category);
                        double per = b.AttributePerPoint(id);
                        if (per > 0d && now >= b.critChanceCap - 1e-9) return "Critical chance is at its cap (" + Pct(b.critChanceCap, 0) + "). More Precision gives nothing.";
                        if (per > 0d && attrs.Pending(id) > 0 && proj >= b.critChanceCap - 1e-9)
                        {
                            int useful = (int)Math.Ceiling((b.critChanceCap - now) / per);
                            if (attrs.Pending(id) > useful) return "Only " + useful + " more Precision points are useful: critical chance reaches its cap.";
                        }
                        return null;
                    }
                case AttributeId.Defense:
                    {
                        double def = Engine.GetWith(StatId.Defense, pendingBonuses, category);
                        double reduction = StatMath.DamageReduction(def, b.defenseConstant, b.maxDamageReduction);
                        if (reduction >= b.maxDamageReduction - 1e-6) return "Damage reduction is at its cap (" + Pct(b.maxDamageReduction, 0) + "). More Defense gives nothing.";
                        return null;
                    }
                case AttributeId.Agility:
                    if (Engine.Get(StatId.MoveSpeed) >= b.moveSpeedSoftStart) return "Movement speed is in its diminishing range: each point now gives less.";
                    return null;
                case AttributeId.Dexterity:
                    if (Engine.Get(StatId.AttackSpeed) >= b.attackSpeedSoftStart) return "Attack speed is in its diminishing range: each point now gives less.";
                    return null;
                case AttributeId.Recovery:
                    if (Engine.IsCapped(StatId.HealthRegen)) return "Regeneration is at its limit (" + Pct(b.regenMaxFractionPerSecond, 0) + " of maximum health per second).";
                    return null;
                case AttributeId.Luck:
                    return "Rarity weighting has diminishing returns. It changes which rarity drops, not how often gear drops.";
                default: return null;
            }
        }

        private void RefreshAttributes()
        {
            var attrs = ProgressionRuntime.Attributes;
            int category = EquippedCategory;
            var pendingBonuses = new List<StatBonus>();
            attrs.CollectPending(pendingBonuses);
            bool hasPending = attrs.TotalPending > 0;

            attrSummary.text = "<size=22><b>" + attrs.Unspent + "</b></size> <color=#9FB0C6>available</color>      " +
                               "<b>" + attrs.TotalAllocated + "</b> <color=#9FB0C6>allocated</color>      " +
                               "<b>" + attrs.Earned + "</b> <color=#9FB0C6>earned in total</color>" +
                               (hasPending ? "      <color=#4ADE80><b>" + attrs.TotalPending + "</b> pending</color>" : "") +
                               "      <color=#9FB0C6>(" + Bal.attributePointsPerLevel + " per level, up to level " + Bal.levelCap + ")</color>";
            confirmButton.SetEnabled(hasPending);
            cancelButton.SetEnabled(hasPending);
            double cost = ProgressionRuntime.AttributeRespecCost;
            respecButton.text = cost > 0d ? "Respec (" + N(cost) + ")" : "Respec (free)";
            respecButton.SetEnabled(attrs.TotalAllocated > 0);

            for (int i = 0; i < ProgressionBalance.AttributeCount; i++)
            {
                var id = (AttributeId)i;
                int pend = attrs.Pending(id);
                attrValue[i].text = attrs.Allocated(id) + (pend > 0 ? " <color=#4ADE80>+" + pend + "</color>" : "");
                attrButtons[i][0].SetEnabled(pend > 0);
                attrButtons[i][5].SetEnabled(pend > 0);
                bool canAdd = attrs.Unspent > 0;
                for (int b = 1; b <= 4; b++) attrButtons[i][b].SetEnabled(canAdd);
                string note = CapNote(id, pendingBonuses, category);
                attrNote[i].text = note ?? "";
                attrNote[i].style.display = note == null ? DisplayStyle.None : DisplayStyle.Flex;
            }
            BuildProjection(projectedHost, pendingBonuses, hasPending, category, null);
        }

        // ------------------------------------------------------------------ projected stats (also used by the talent page)

        private void BuildProjection(VisualElement host, List<StatBonus> extras, bool changed, int category, string title)
        {
            host.Clear();
            host.Add(UiKit.MakeLabel(title ?? "Current and projected stats", "card-title", "card-title--small"));
            if (!changed) host.Add(UiKit.MakeLabel("Add points to see what they would change. Numbers update before you confirm.", "text", "text--small", "text--muted"));

            double Get(StatId s) => Engine.Get(s, category);
            double Proj(StatId s) => changed ? Engine.GetWith(s, extras, category) : Get(s);

            // equipped weapon block
            if (TryEquippedBase(out WeaponStats w))
            {
                double crit = Get(StatId.CritChance), critP = Proj(StatId.CritChance);
                double cdm = Get(StatId.CritDamage), cdmP = Proj(StatId.CritDamage);
                double dmg = w.Damage * Get(StatId.WeaponDamage), dmgP = w.Damage * Proj(StatId.WeaponDamage);
                double rate = Math.Min(w.ShotsPerSecond * Get(StatId.AttackSpeed), Bal.maxShotsPerSecond), rateP = Math.Min(w.ShotsPerSecond * Proj(StatId.AttackSpeed), Bal.maxShotsPerSecond);
                double dps = dmg * rate, dpsP = dmgP * rateP;
                double exp = dps * StatMath.ExpectedCritFactor(crit, cdm), expP = dpsP * StatMath.ExpectedCritFactor(critP, cdmP);
                AddProjectionLine(host, "Damage per hit", N(dmg), N(dmgP), changed, true, dmg, dmgP);
                AddProjectionLine(host, "Attack speed (shots/s)", N(rate), N(rateP), changed, true, rate, rateP);
                AddProjectionLine(host, "DPS (no crits)", N(dps), N(dpsP), changed, true, dps, dpsP);
                AddProjectionLine(host, "Expected DPS with crits", N(exp), N(expP), changed, true, exp, expP);
                const double reference = 30d;   // the Grunt's health (a reference enemy for "shots to kill"; arenas bring their own enemies later)
                double shots = Math.Ceiling(reference / Math.Max(1e-9, dmg)), shotsP = Math.Ceiling(reference / Math.Max(1e-9, dmgP));
                AddProjectionLine(host, "Shots to kill a 30-health enemy", N(shots), N(shotsP), changed, false, shots, shotsP);
            }
            else host.Add(UiKit.MakeLabel("No weapon equipped: weapon numbers are not shown.", "text", "text--small", "text--muted"));

            AddProjectionLine(host, "Critical chance", Pct(Get(StatId.CritChance)), Pct(Proj(StatId.CritChance)), changed, true, Get(StatId.CritChance), Proj(StatId.CritChance));
            AddProjectionLine(host, "Critical damage", "x" + Get(StatId.CritDamage).ToString("0.###", Inv), "x" + Proj(StatId.CritDamage).ToString("0.###", Inv), changed, true, Get(StatId.CritDamage), Proj(StatId.CritDamage));
            AddProjectionLine(host, "Maximum health", N(Get(StatId.MaxHealth)), N(Proj(StatId.MaxHealth)), changed, true, Get(StatId.MaxHealth), Proj(StatId.MaxHealth));
            double red = StatMath.DamageReduction(Get(StatId.Defense), Bal.defenseConstant, Bal.maxDamageReduction);
            double redP = StatMath.DamageReduction(Proj(StatId.Defense), Bal.defenseConstant, Bal.maxDamageReduction);
            AddProjectionLine(host, "Damage reduction", Pct(red), Pct(redP), changed, true, red, redP);
            AddProjectionLine(host, "Health regeneration", Get(StatId.HealthRegen).ToString("0.##", Inv) + "/s", Proj(StatId.HealthRegen).ToString("0.##", Inv) + "/s", changed, true, Get(StatId.HealthRegen), Proj(StatId.HealthRegen));
            AddProjectionLine(host, "Movement speed", "x" + Get(StatId.MoveSpeed).ToString("0.###", Inv), "x" + Proj(StatId.MoveSpeed).ToString("0.###", Inv), changed, true, Get(StatId.MoveSpeed), Proj(StatId.MoveSpeed));
            AddProjectionLine(host, "Money per enemy (10 base)", N(10d * Get(StatId.CombatMoney)), N(10d * Proj(StatId.CombatMoney)), changed, true, Get(StatId.CombatMoney), Proj(StatId.CombatMoney));
            AddProjectionLine(host, "Character XP", Pct(Get(StatId.CharacterXp) - 1d), Pct(Proj(StatId.CharacterXp) - 1d), changed, true, Get(StatId.CharacterXp), Proj(StatId.CharacterXp));
            AddProjectionLine(host, "Rarity weighting", Pct(Get(StatId.RarityWeighting)), Pct(Proj(StatId.RarityWeighting)), changed, true, Get(StatId.RarityWeighting), Proj(StatId.RarityWeighting));
            AddProjectionLine(host, "Automation production", Pct(Get(StatId.AutomationProduction) - 1d), Pct(Proj(StatId.AutomationProduction) - 1d), changed, true, Get(StatId.AutomationProduction), Proj(StatId.AutomationProduction));

            // Shooting Range income through the SAME production calculation the facility uses
            if (shootingRange != null && shootingRange.Facility != null && shootingRange.Facility.IsUnlocked)
            {
                double cur = RangeIncomeWith(extras: null), proj = changed ? RangeIncomeWith(extras) : cur;
                AddProjectionLine(host, "Shooting Range income (/s)", N(cur), N(proj), changed, true, cur, proj);
                host.Add(UiKit.MakeLabel("Range income is an estimate from your robots' current weapons and targets, not a guarantee.", "text", "text--small", "text--muted"));
            }
        }

        private double RangeIncomeWith(List<StatBonus> extras)
        {
            var facility = shootingRange.Facility;
            var engine = Engine;
            double Get(StatId s) => extras == null ? engine.Get(s) : engine.GetWith(s, extras);
            var bonus = new InfinityForge.Automation.ExternalProductionBonus(Get(StatId.RobotFireRate), Get(StatId.RobotAccuracy), Get(StatId.TargetRewards), Get(StatId.AutomationProduction) - 1d);
            return InfinityForge.Automation.RangeProjection.TotalIncome(facility, shootingRange.FindTarget, facility.ModifiersWithBonus(bonus));
        }

        private static void AddProjectionLine(VisualElement host, string label, string current, string projected, bool changed, bool higherBetter, double cur, double proj)
        {
            var row = new VisualElement(); row.AddToClassList("stat-line");
            row.Add(UiKit.MakeLabel(label, "stat-line__label"));
            Label value = RichLabel(Change(current, projected, changed, higherBetter, cur, proj), "stat-line__value");
            row.Add(value);
            host.Add(row);
        }
    }
}
