using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string autoTab = "features"; private string autoSel = "loot_magnet"; private int ruleSel;
        private VisualElement autoDetailHost, ruleEditorHost, activityList; private int lastLogCount = -1;
        private readonly Dictionary<string, VisualElement> autoCards = new Dictionary<string, VisualElement>();

        private static string AutoIcon(string id)
        {
            switch (id) { case "loot_magnet": return "magnet"; case "auto_fire": return "weapon"; case "auto_collect": return "collect"; case "auto_target": return "target"; case "auto_sell": return "coin"; case "auto_salvage": return "salvaging"; case "auto_move": return "footsteps"; default: return "automation"; }
        }
        private static string FirstSentence(string s) { int i = s.IndexOf('.'); return i > 0 ? s.Substring(0, i + 1) : s; }

        /// <summary>Hidden from normal play: there is no reload mechanic. The definition stays in FacilityService as the extension point.</summary>
        private static bool Hidden(FacilityService.AutoDef d) { return d.id == "auto_reload"; }

        private void BuildAutomation(VisualElement root)
        {
            var au = IndustryRuntime.Automation;
            Header(root, "Automation never does more than you could do by hand. Locked, equipped and robot-assigned items are never touched.");
            var master = new VisualElement(); master.AddToClassList("ind-toolbar"); master.style.alignItems = Align.Center; root.Add(master);
            var g = new Toggle("Automation master switch") { value = au.globalEnabled }; g.RegisterValueChangedCallback(e => { au.globalEnabled = e.newValue; IndustryRuntime.RaiseChanged(); }); master.Add(g);
            master.Add(LiveLabel(pageLive, () => au.globalEnabled ? "Enabled features run." : "Everything is paused.", "ind-muted"));
            MakeTabs(root, autoTab, id => autoTab = id, "features", "Features", "rules", "Rules", "log", "Activity");
            lastLogCount = -1;
            if (autoTab == "rules") { BuildRules(root); return; }
            if (autoTab == "log") { BuildActivity(root); return; }

            Split(root, 0.56f, out VisualElement left, out VisualElement right);
            var grid = new ScrollView(ScrollViewMode.Vertical); grid.AddToClassList("ind-list"); grid.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(grid);
            var flow = new VisualElement(); flow.style.flexDirection = FlexDirection.Row; flow.style.flexWrap = Wrap.Wrap; flow.style.flexShrink = 0f; grid.Add(flow);
            autoCards.Clear(); autoDetailHost = right;
            foreach (FacilityService.AutoDef d0 in FacilityService.AutoDefs)
            {
                if (Hidden(d0)) continue; FacilityService.AutoDef d = d0; AutoFeature f = au.Feature(d.id);
                var card = new VisualElement(); card.AddToClassList("ind-card"); card.style.width = Length.Percent(31f); card.style.flexGrow = 1f; card.style.minHeight = 118; card.style.marginRight = 6; card.style.marginBottom = 6; flow.Add(card); autoCards[d.id] = card;
                var head = new VisualElement(); head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; card.Add(head);
                head.Add(UiIcons.Create(AutoIcon(d.id), 30f, new Color(0.97f, 0.98f, 0.99f), new Color(0.38f, 0.65f, 0.98f)));
                Label nm = L(d.name, "ind-card__title"); nm.style.marginLeft = 6; nm.style.flexGrow = 1f; nm.style.flexShrink = 1f; nm.style.whiteSpace = WhiteSpace.Normal; head.Add(nm);
                Label st = L("", "ind-pill"); st.style.alignSelf = Align.FlexStart; card.Add(st);
                Label line = L("", "ind-card__line"); line.style.whiteSpace = WhiteSpace.Normal; line.style.fontSize = 14; card.Add(line);
                listLive.Add(() =>
                {
                    bool can = FacilityService.CanUnlockAuto(d, out string why); string text;
                    if (f.unlocked) { text = f.enabled && au.globalEnabled ? "Enabled" : f.enabled ? "Paused" : "Disabled"; SetText(line, d.id == "loot_magnet" ? "Radius " + FacilityService.MagnetRadius.ToString("0.#", Inv) + " m  \u00B7  rank " + f.rank + " / " + (int)IndustryConfig.MagnetMaxRank : FirstSentence(d.description)); }
                    else { text = can || why == "Not enough money or materials" ? "Available" : "Locked"; SetText(line, !d.available ? d.unavailableText : can || why == "Not enough money or materials" ? FirstSentence(d.description) : why); }
                    SetText(st, text); SetClass(st, "ind-good", f.unlocked && f.enabled && au.globalEnabled); SetClass(st, "ind-warn", !f.unlocked && text == "Available"); SetClass(st, "ind-muted", !f.unlocked && text == "Locked");
                    SetClass(card, "ind-row--selected", d.id == autoSel);
                });
                card.RegisterCallback<ClickEvent>(e => { autoSel = d.id; BuildAutoDetail(right, d); listLive.Run(); });
            }
            FacilityService.AutoDef sel = FacilityService.AutoDefOf(autoSel); if (sel == null || Hidden(sel)) { sel = FacilityService.AutoDefOf("loot_magnet"); autoSel = sel.id; }
            BuildAutoDetail(right, sel);
        }

        private void BuildAutoDetail(VisualElement host, FacilityService.AutoDef d)
        {
            detailLive.Clear(); var au = IndustryRuntime.Automation; AutoFeature f = au.Feature(d.id); string id = d.id; DetailFrame(host, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            head.Add(UiIcons.Create(AutoIcon(id), 44f, new Color(0.97f, 0.98f, 0.99f), new Color(0.38f, 0.65f, 0.98f))); head.Add(L(d.name, "ind-head2__name"));
            head.Add(LiveLabel(detailLive, () => f.unlocked ? (f.enabled ? "Enabled" : "Disabled") : "Locked", "ind-pill"));
            body.Add(L(d.description, "ind-muted"));
            if (id == "loot_magnet")
            {
                body.Add(Section("Effect"));
                body.Add(Kv(detailLive, "Radius now", () => f.unlocked ? FacilityService.MagnetRadius.ToString("0.#", Inv) + " m" : "Locked"));
                body.Add(Kv(detailLive, "Next rank", () => f.unlocked && f.rank < (int)IndustryConfig.MagnetMaxRank ? FacilityService.MagnetRadiusFor(f.rank + 1).ToString("0.#", Inv) + " m" : f.unlocked ? "Maximum rank" : "-"));
            }
            if (!f.unlocked)
            {
                if (!d.available) body.Add(L(d.unavailableText, "ind-bad"));
                else
                {
                    body.Add(Section("Requirements")); foreach (Req q in d.reqs) body.Add(ReqLine(detailLive, q));
                    body.Add(Section("Cost")); CostBlock(detailLive, body, d.mats, d.money, 1L, true);
                }
                actions.Add(LiveBtn(detailLive, () => "Unlock " + d.name, () => { if (!FacilityService.TryUnlockAuto(id, out string m)) UiOverlay.Error(m); Rebuild(); }, ButtonKind.Primary, () => FacilityService.CanUnlockAuto(d, out string why) ? null : why));
                return;
            }
            body.Add(Section("Settings"));
            if (id == "loot_magnet")
            {
                var m = new Toggle("Pull materials") { value = (au.magnetCategories & 1) != 0 }; m.RegisterValueChangedCallback(e => { au.magnetCategories = e.newValue ? au.magnetCategories | 1 : au.magnetCategories & ~1; IndustryRuntime.RaiseChanged(); }); body.Add(m);
                var w = new Toggle("Pull equipment") { value = (au.magnetCategories & 2) != 0 }; w.RegisterValueChangedCallback(e => { au.magnetCategories = e.newValue ? au.magnetCategories | 2 : au.magnetCategories & ~2; IndustryRuntime.RaiseChanged(); }); body.Add(w);
                if (f.rank < (int)IndustryConfig.MagnetMaxRank)
                {
                    FacilityService.CanUpgradeMagnet(out _, out double money, out Cost[] mats); body.Add(Section("Next rank cost")); CostBlock(detailLive, body, mats, money, 1L, true);
                    actions.Add(LiveBtn(detailLive, () => "Upgrade magnet to rank " + (f.rank + 1), () => { if (!FacilityService.TryUpgradeMagnet(out string msg)) UiOverlay.Error(msg); Rebuild(); }, ButtonKind.Primary, () => FacilityService.CanUpgradeMagnet(out string why, out _, out _) ? null : why));
                }
            }
            else if (id == "auto_target")
            {
                body.Add(L("Target priority", "ind-muted")); var chips = Toolbar(body); var all = new List<KeyValuePair<Button, AutoTargetPriority>>();
                foreach (AutoTargetPriority p0 in Enum.GetValues(typeof(AutoTargetPriority))) { AutoTargetPriority p = p0; Button b = Chip(chips, p.ToString(), au.targetPriority == p, () => { au.targetPriority = p; IndustryRuntime.RaiseChanged(); foreach (var kv in all) SetClass(kv.Key, "chip--active", kv.Value == p); }); all.Add(new KeyValuePair<Button, AutoTargetPriority>(b, p)); }
            }
            else if (id == "auto_collect")
            {
                var m = new Toggle("Collect materials") { value = au.collectMaterials }; m.RegisterValueChangedCallback(e => { au.collectMaterials = e.newValue; }); body.Add(m);
                var w = new Toggle("Collect equipment (needs a free inventory slot)") { value = au.collectWeapons }; w.RegisterValueChangedCallback(e => { au.collectWeapons = e.newValue; }); body.Add(w);
                body.Add(L("Minimum equipment rarity", "ind-muted")); var chips = Toolbar(body); var all = new List<KeyValuePair<Button, int>>();
                for (int r = 0; r <= 6; r++) { int rr = r; Button b = Chip(chips, RarityName((Rarity)r), au.collectMinRarity == r, () => { au.collectMinRarity = rr; foreach (var kv in all) SetClass(kv.Key, "chip--active", kv.Value == rr); }); all.Add(new KeyValuePair<Button, int>(b, r)); }
                body.Add(LiveLabel(detailLive, () => { var inv = IndustryContext.Inventory; return inv != null && inv.Inventory.IsFull ? "Equipment inventory is full: equipment is skipped, materials are still collected." : ""; }, "ind-warn"));
            }
            else if (id == "auto_sell" || id == "auto_salvage") body.Add(L("What is sold or salvaged is decided by your rules (Rules tab). It is switched off until you enable it here.", "ind-muted"));
            else body.Add(L("No further settings.", "ind-muted"));
            actions.Add(LiveBtn(detailLive, () => f.enabled ? "Disable " + d.name : "Enable " + d.name, () => { f.enabled = !f.enabled; IndustryRuntime.RaiseChanged(); listLive.Run(); }, ButtonKind.Secondary, null));
        }

        // ================================================================== rules

        private static string RuleName(AutoRule r)
        {
            string cat = r.category < 0 ? "any type" : ((WeaponCategory)r.category).ToString();
            return r.action.ToUpper() + ": " + (Rarity)r.minRarity + (r.maxRarity != r.minRarity ? " to " + (Rarity)r.maxRarity : "") + ", " + cat + (r.maxLevel < 9999 ? ", level \u2264 " + r.maxLevel : "") + (r.maxRoll < 1d ? ", roll \u2264 " + (int)(r.maxRoll * 100) + "%" : "");
        }

        private void BuildRules(VisualElement root)
        {
            var au = IndustryRuntime.Automation;
            root.Add(L("Rules run top to bottom on NEW equipment only. A Keep rule always wins. Legendary and better is never sold or salvaged automatically. Equipped, locked and robot-assigned items are always protected. Selling and salvaging stay off until enabled on the Features tab.", "ind-muted"));
            Split(root, 0.46f, out VisualElement left, out VisualElement right); ruleEditorHost = right;
            var bar = Toolbar(left);
            bar.Add(Btn("Add rule", () => { au.rules.Add(new AutoRule { id = "r" + DateTime.UtcNow.Ticks, action = "keep" }); ruleSel = au.rules.Count - 1; IndustryRuntime.RaiseChanged(); Rebuild(); }, ButtonKind.Primary));
            bar.Add(Btn("Apply to current inventory", ApplyRulesToInventory, ButtonKind.Danger, "Previews and confirms before anything is sold or salvaged."));
            var list = new ScrollView(ScrollViewMode.Vertical); list.AddToClassList("ind-list"); list.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(list);
            if (au.rules.Count == 0) list.Add(L("No rules yet. Without rules nothing is sold or salvaged automatically.", "ind-muted"));
            if (ruleSel >= au.rules.Count) ruleSel = Math.Max(0, au.rules.Count - 1);
            var rows = new List<VisualElement>();
            for (int i = 0; i < au.rules.Count; i++)
            {
                int idx = i; AutoRule r = au.rules[i]; var row = new VisualElement(); row.AddToClassList("ind-row"); rows.Add(row); row.AddToClassList("ind-row--tall");
                row.Add(L((i + 1).ToString(), "ind-row__right")); var nm = L("", "ind-row__name"); nm.style.flexGrow = 1f; nm.style.flexShrink = 1f; nm.style.whiteSpace = WhiteSpace.Normal; row.Add(nm);
                var tg = new Toggle { value = r.enabled }; tg.RegisterValueChangedCallback(e => { r.enabled = e.newValue; IndustryRuntime.RaiseChanged(); }); row.Add(tg);
                Label cnt = L("", "ind-row__right"); row.Add(cnt);
                listLive.Add(() => { SetText(nm, RuleName(r)); int n = 0; var inv = IndustryContext.Inventory; if (inv != null) foreach (WeaponInstance w in inv.Inventory.Items) if (r.Matches(w, IndustryContext.CategoryOf(w))) n++; SetText(cnt, n + " match"); SetClass(row, "ind-row--selected", idx == ruleSel); SetClass(nm, "ind-muted", !r.enabled); });
                row.RegisterCallback<ClickEvent>(e => { if (e.target is Toggle || (e.target as VisualElement)?.GetFirstAncestorOfType<Toggle>() != null) return; ruleSel = idx; BuildRuleEditor(right); listLive.Run(); });
                list.Add(row);
            }
            BuildRuleEditor(right);
        }

        private void BuildRuleEditor(VisualElement host)
        {
            detailLive.Clear(); var au = IndustryRuntime.Automation; DetailFrame(host, out VisualElement body, out VisualElement actions);
            if (ruleSel < 0 || ruleSel >= au.rules.Count) { body.Add(L("Select or add a rule.", "ind-muted")); return; }
            AutoRule r = au.rules[ruleSel]; int idx = ruleSel;
            body.Add(LiveLabel(detailLive, () => "Rule " + (idx + 1) + ": " + RuleName(r), "ind-head2__name"));
            ChipGroup(body, "Action", new[] { "keep", "sell", "salvage" }, new[] { "Keep", "Sell", "Salvage" }, () => r.action, v => r.action = v);
            var rar = new string[7]; var rarN = new string[7]; for (int i = 0; i < 7; i++) { rar[i] = i.ToString(); rarN[i] = RarityName((Rarity)i); }
            ChipGroup(body, "Lowest rarity", rar, rarN, () => r.minRarity.ToString(), v => { r.minRarity = int.Parse(v); if (r.maxRarity < r.minRarity) r.maxRarity = r.minRarity; });
            ChipGroup(body, "Highest rarity", rar, rarN, () => r.maxRarity.ToString(), v => { r.maxRarity = int.Parse(v); if (r.minRarity > r.maxRarity) r.minRarity = r.maxRarity; });
            ChipGroup(body, "Highest item level", new[] { "10", "25", "50", "9999" }, new[] { "10", "25", "50", "Any" }, () => r.maxLevel.ToString(), v => r.maxLevel = int.Parse(v));
            ChipGroup(body, "Highest roll quality", new[] { "0.25", "0.5", "0.75", "1" }, new[] { "25%", "50%", "75%", "Any" }, () => r.maxRoll.ToString("0.##", Inv), v => r.maxRoll = double.Parse(v, Inv));
            var catIds = new List<string> { "-1" }; var catNames = new List<string> { "Any" }; foreach (WeaponCategory c in Enum.GetValues(typeof(WeaponCategory))) { catIds.Add(((int)c).ToString()); catNames.Add(c.ToString()); }
            ChipGroup(body, "Weapon type", catIds.ToArray(), catNames.ToArray(), () => r.category.ToString(), v => r.category = int.Parse(v));
            body.Add(Section("Items this rule matches now"));
            var previewHost = new VisualElement(); previewHost.style.flexShrink = 0f; body.Add(previewHost);
            int shown = -1;
            detailLive.Add(() =>
            {
                var inv = IndustryContext.Inventory; if (inv == null) return; int n = 0; foreach (WeaponInstance w in inv.Inventory.Items) if (r.Matches(w, IndustryContext.CategoryOf(w))) n++;
                if (n == shown) return; shown = n; previewHost.Clear();
                if (n == 0) { previewHost.Add(L("Nothing in your inventory matches (preview only, nothing is changed).", "ind-muted")); return; }
                int c = 0; foreach (WeaponInstance w in inv.Inventory.Items)
                {
                    if (!r.Matches(w, IndustryContext.CategoryOf(w))) continue; if (++c > 6) break; string why = IndustryContext.ProtectionReason(w);
                    var row = new VisualElement(); row.AddToClassList("ind-cost"); Label nm = L(RarityName(w.Rarity) + " " + WeaponTypeName(w) + "  level " + w.ItemLevel, "ind-cost__name"); nm.style.color = RarityColor(w.Rarity); row.Add(nm);
                    row.Add(L(why != null ? "protected: " + why : "would be affected", "ind-cost__qty", why != null ? "ind-warn" : "ind-bad")); previewHost.Add(row);
                }
                if (n > 6) previewHost.Add(L("and " + (n - 6) + " more", "ind-muted"));
            });
            actions.Add(Btn("Move up", () => { if (idx > 0) { au.rules.RemoveAt(idx); au.rules.Insert(idx - 1, r); ruleSel = idx - 1; } Rebuild(); }));
            actions.Add(Btn("Move down", () => { if (idx < au.rules.Count - 1) { au.rules.RemoveAt(idx); au.rules.Insert(idx + 1, r); ruleSel = idx + 1; } Rebuild(); }));
            actions.Add(Btn("Delete rule", () => { au.rules.RemoveAt(idx); IndustryRuntime.RaiseChanged(); Rebuild(); }, ButtonKind.Danger));
        }

        private void ChipGroup(VisualElement parent, string title, string[] ids, string[] names, Func<string> get, Action<string> set)
        {
            parent.Add(L(title, "ind-muted")); var bar = Toolbar(parent); bar.style.marginBottom = 2; var all = new List<KeyValuePair<Button, string>>();
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i]; Button b = Chip(bar, names[i], get() == id, () => { set(id); IndustryRuntime.RaiseChanged(); foreach (var kv in all) SetClass(kv.Key, "chip--active", get() == kv.Value); listLive.Run(); detailLive.Run(); }); all.Add(new KeyValuePair<Button, string>(b, id));
            }
        }

        private void ApplyRulesToInventory()
        {
            var au = IndustryRuntime.Automation; var inv = IndustryContext.Inventory; if (inv == null) return;
            bool sellOn = au.Active("auto_sell"), salvOn = au.Active("auto_salvage"); int sell = 0, salv = 0;
            foreach (WeaponInstance w in inv.Inventory.Items) { if (IndustryContext.ProtectionReason(w) != null) continue; var dec = AutoRulesEngine.Evaluate(au.rules, w, IndustryContext.CategoryOf(w), sellOn, salvOn); if (dec == AutoRulesEngine.Decision.Sell) sell++; else if (dec == AutoRulesEngine.Decision.Salvage) salv++; }
            if (sell + salv == 0) { UiOverlay.Error(!sellOn && !salvOn ? "Automatic Selling and Salvaging are not enabled (Features tab)." : "No unprotected item matches a Sell or Salvage rule."); return; }
            UiOverlay.Confirm("Run rules on existing items?", sell + " item(s) will be sold and " + salv + " salvaged. Locked, equipped and robot-assigned items are skipped. This cannot be undone.", "Run now", true, () => { AutomationController.RunRulesNow(true); Rebuild(); });
        }

        // ================================================================== activity

        private void BuildActivity(VisualElement root)
        {
            root.Add(L("Recent automatic actions. Repeats are combined.", "ind-muted"));
            var sc = new ScrollView(ScrollViewMode.Vertical); sc.AddToClassList("ind-list"); sc.horizontalScrollerVisibility = ScrollerVisibility.Hidden; root.Add(sc); activityList = sc.contentContainer; FillActivity();
        }

        private void FillActivity()
        {
            if (activityList == null) return; var log = IndustryRuntime.Log; lastLogCount = log.Count; activityList.Clear();
            if (log.Count == 0) { activityList.Add(L("Nothing automated yet.", "ind-muted")); return; }
            double now = Time.realtimeSinceStartupAsDouble; int i = log.Count - 1;
            while (i >= 0)
            {
                string text = log[i].text; int n = 1, j = i - 1; while (j >= 0 && log[j].text == text) { n++; j--; }
                var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 30; row.Add(L(text + (n > 1 ? "  \u00D7" + n : ""), "ind-row__name"));
                double ago = Math.Max(0d, now - log[i].time); row.Add(L(ago < 60d ? "just now" : UiFormat.Duration(ago) + " ago", "ind-row__right")); activityList.Add(row); i = j;
            }
        }

        private void TickAutomation() { if (autoTab == "log" && IndustryRuntime.Log.Count != lastLogCount) FillActivity(); }
    }
}
