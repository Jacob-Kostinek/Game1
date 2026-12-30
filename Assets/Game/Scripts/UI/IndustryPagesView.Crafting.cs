using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using InfinityForge.Utilities;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string craftTab = "craft", craftSelected = "", craftSearch = "", craftCategory = "all", enhSelected = "", enhSearch = "", bpSelected = "";
        private long craftQty = 1; private int craftLevel = 1, craftWeaponType = -1, craftRarity = -1; private bool craftCraftableOnly, craftUnlockedOnly, craftBlueprintOnly;
        private sealed class RecipeRow { public RecipeDef recipe; public VisualElement el; public bool unlocked, craftable; }
        private readonly Dictionary<string, RecipeRow> recipeRows = new Dictionary<string, RecipeRow>();
        private VisualElement craftDetailHost, craftList; private readonly List<KeyValuePair<Button, Func<bool>>> craftChips = new List<KeyValuePair<Button, Func<bool>>>();

        private void BuildCrafting(VisualElement root)
        {
            Header(root, "Crafting is immediate and never fails. Weapons are rolled like drops; their level is limited by the arenas you have unlocked.");
            MakeTabs(root, craftTab, id => craftTab = id, "craft", "Craft", "enhance", "Enhance", "blueprints", "Blueprints");
            if (craftTab == "craft") BuildCraftTab(root); else if (craftTab == "enhance") BuildEnhanceTab(root); else BuildBlueprintTab(root);
        }

        // ================================================================== Craft

        private static string CraftCategoryOf(RecipeDef r)
        {
            if (r.weaponCategory.HasValue) return "weapons";
            bool frag = r.outputs.Length > 0; foreach (Cost o in r.outputs) { MaterialDef d = MaterialCatalog.Get(o.id); if (d == null || d.category != MaterialCategory.Fragment) frag = false; }
            if (frag) return "fragments";
            foreach (Cost o in r.outputs) { MaterialDef d = MaterialCatalog.Get(o.id); if (d != null && d.category == MaterialCategory.Component) return "components"; }
            return "other";
        }
        private static string CraftCategoryName(string c) { return c == "weapons" ? "Weapons" : c == "fragments" ? "Rarity fragments" : c == "components" ? "Components" : "Other"; }
        private static bool NeedsBlueprint(RecipeDef r) { foreach (Req q in r.requirements) if (q.kind == ReqKind.Blueprint) return true; return false; }
        private static bool RecipeUnlocked(RecipeDef r) { foreach (Req q in r.requirements) if (!IndustryRuntime.Check(q, out _)) return false; return true; }

        private void CraftChip(VisualElement bar, string text, Func<bool> active, Action act)
        {
            Button b = Chip(bar, text, active(), () => { act(); foreach (var c in craftChips) SetClass(c.Key, "chip--active", c.Value()); ApplyCraftFilter(); });
            craftChips.Add(new KeyValuePair<Button, Func<bool>>(b, active));
        }

        private void BuildCraftTab(VisualElement root)
        {
            craftChips.Clear(); recipeRows.Clear();
            Split(root, 0.40f, out VisualElement left, out VisualElement right);
            var search = UiKit.MakeSearchField("Search recipes", t => { craftSearch = t ?? ""; ApplyCraftFilter(); }, out TextField f); f.SetValueWithoutNotify(craftSearch); left.Add(search);
            VisualElement bar = Toolbar(left);
            var recipes = RecipeCatalog.Of(RecipeKind.Manual);
            var cats = new List<string>(); foreach (RecipeDef r in recipes) { string c = CraftCategoryOf(r); if (!cats.Contains(c)) cats.Add(c); }
            CraftChip(bar, "All", () => craftCategory == "all", () => craftCategory = "all");
            foreach (string c in cats) { string cc = c; CraftChip(bar, CraftCategoryName(c), () => craftCategory == cc, () => craftCategory = cc); }
            VisualElement bar2 = Toolbar(left);
            CraftChip(bar2, "Any weapon", () => craftWeaponType < 0, () => craftWeaponType = -1);
            foreach (WeaponCategory wc in Enum.GetValues(typeof(WeaponCategory))) { int wi = (int)wc; CraftChip(bar2, wc.ToString(), () => craftWeaponType == wi, () => craftWeaponType = wi); }
            VisualElement bar3 = Toolbar(left);
            CraftChip(bar3, "Any rarity", () => craftRarity < 0, () => craftRarity = -1);
            foreach (Rarity rr in Enum.GetValues(typeof(Rarity))) { int ri = (int)rr; CraftChip(bar3, RarityName(rr), () => craftRarity == ri, () => craftRarity = ri); }
            VisualElement bar4 = Toolbar(left);
            CraftChip(bar4, "Craftable now", () => craftCraftableOnly, () => craftCraftableOnly = !craftCraftableOnly);
            CraftChip(bar4, "Unlocked only", () => craftUnlockedOnly, () => craftUnlockedOnly = !craftUnlockedOnly);
            CraftChip(bar4, "Blueprint-gated", () => craftBlueprintOnly, () => craftBlueprintOnly = !craftBlueprintOnly);

            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll); craftList = scroll.contentContainer;
            recipes.Sort((a, b) => { int c = string.CompareOrdinal(CraftCategoryOf(a), CraftCategoryOf(b)); if (c != 0) return c; c = a.weaponCategory.GetValueOrDefault().CompareTo(b.weaponCategory.GetValueOrDefault()); return c != 0 ? c : a.weaponRarity.CompareTo(b.weaponRarity); });
            if (!RecipeCatalog.TryGet(craftSelected, out _) && recipes.Count > 0) craftSelected = recipes[0].id;
            foreach (RecipeDef r in recipes) CreateRecipeRow(r);
            ApplyCraftFilter();
            craftDetailHost = right; BuildCraftDetail();
        }

        private void CreateRecipeRow(RecipeDef r)
        {
            string id = r.id; var el = new VisualElement { focusable = false }; el.AddToClassList("ind-row"); el.AddToClassList("ind-row--tall"); var row = new RecipeRow { recipe = r, el = el }; recipeRows[id] = row;
            if (r.weaponCategory.HasValue)
            {
                var th = new VisualElement { pickingMode = PickingMode.Ignore }; th.AddToClassList("ind-thumb"); th.style.width = 62; th.style.height = 38; el.Add(th);
                var def = DefinitionOf(r.weaponCategory.Value); if (def != null) SetThumb(th, def, r.weaponRarity);
            }
            else el.Add(MaterialIconCatalog.Create(r.outputs.Length > 0 ? r.outputs[0].id : "", 30f));
            Stack(el, r.name, out Label name, out Label status, true); if (r.weaponCategory.HasValue) name.style.color = RarityColor(r.weaponRarity);
            listLive.Add(() => { row.unlocked = RecipeUnlocked(r); row.craftable = row.unlocked && CraftService.Evaluate(r, 1L).canCraft; SetText(status, !row.unlocked ? "\uD83D\uDD12 Locked" : row.craftable ? "\u2713 Craftable" : ""); SetClass(status, "ind-good", row.craftable); SetClass(el, "ind-row--locked", !row.unlocked); SetClass(el, "ind-row--selected", id == craftSelected); });
            el.RegisterCallback<ClickEvent>(e => { craftSelected = id; craftQty = 1; foreach (var kv in recipeRows) SetClass(kv.Value.el, "ind-row--selected", kv.Key == id); BuildCraftDetail(); });
            UiKit.Tip(el, () => r.description);
            craftList.Add(el);
        }

        private WeaponDefinition DefinitionOf(WeaponCategory cat)
        {
            var catalog = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : null; if (catalog == null) return null;
            foreach (WeaponDefinition d in catalog.definitions) if (d != null && d.category == cat) return d; return null;
        }

        private void ApplyCraftFilter()
        {
            foreach (var kv in recipeRows)
            {
                RecipeDef r = kv.Value.recipe; bool show = true;
                if (craftCategory != "all" && CraftCategoryOf(r) != craftCategory) show = false;
                if (craftWeaponType >= 0 && (!r.weaponCategory.HasValue || (int)r.weaponCategory.Value != craftWeaponType)) show = false;
                if (craftRarity >= 0 && (!r.weaponCategory.HasValue || (int)r.weaponRarity != craftRarity)) show = false;
                if (craftBlueprintOnly && !NeedsBlueprint(r)) show = false;
                if (craftUnlockedOnly && !RecipeUnlocked(r)) show = false;
                if (craftCraftableOnly && !(RecipeUnlocked(r) && CraftService.Evaluate(r, 1L).canCraft)) show = false;
                if (show && craftSearch.Length > 0 && r.name.IndexOf(craftSearch, StringComparison.OrdinalIgnoreCase) < 0) show = false;
                DisplayStyle want = show ? DisplayStyle.Flex : DisplayStyle.None; if (kv.Value.el.style.display != want) kv.Value.el.style.display = want;
            }
        }

        private void BuildCraftDetail()
        {
            detailLive.Clear(); RecipeDef sel = RecipeCatalog.Get(craftSelected); if (sel == null) { craftDetailHost.Clear(); craftDetailHost.Add(L("Select a recipe.", "ind-muted")); return; }
            DetailFrame(craftDetailHost, out VisualElement body, out VisualElement actions);
            bool weapon = sel.weaponCategory.HasValue; WeaponDefinition def = weapon ? DefinitionOf(sel.weaponCategory.Value) : null;
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            Label title = L(sel.name, "ind-head2__name"); title.style.marginLeft = 0; if (weapon) title.style.color = RarityColor(sel.weaponRarity); head.Add(title);
            head.Add(Pill(CraftCategoryName(CraftCategoryOf(sel)), ""));
            if (!RecipeUnlocked(sel)) head.Add(Pill("Locked", "ind-pill--warn"));
            body.Add(L(sel.description, "ind-muted"));

            if (weapon)
            {
                var hero = new VisualElement(); hero.AddToClassList("ind-preview"); hero.style.height = 120; body.Add(hero);
                var th = new VisualElement(); th.AddToClassList("ind-thumb--large"); hero.Add(th); th.style.flexGrow = 1f; th.style.alignSelf = Align.Stretch; if (def != null) SetThumb(th, def, sel.weaponRarity);
                if (def != null) AddRollRanges(body, def, sel.weaponRarity);
                int maxL = Math.Max(1, CraftService.MaxItemLevel); craftLevel = Mathf.Clamp(craftLevel, 1, maxL);
                var lv = new VisualElement(); lv.style.flexDirection = FlexDirection.Row; lv.style.alignItems = Align.Center; lv.style.flexShrink = 0f; lv.style.marginTop = 4; body.Add(lv);
                lv.Add(L("Item level", "ind-muted")); Label lvl = L(craftLevel + " / " + maxL, "ind-kv__value"); lvl.style.marginLeft = 8; lvl.style.marginRight = 8; lv.Add(lvl);
                lv.Add(Btn("-", () => { craftLevel = Mathf.Max(1, craftLevel - 1); BuildCraftDetail(); })); lv.Add(Btn("+", () => { craftLevel = Mathf.Min(maxL, craftLevel + 1); BuildCraftDetail(); })); lv.Add(Btn("Max", () => { craftLevel = maxL; BuildCraftDetail(); }));
            }
            else BuildFlow(body, sel);

            body.Add(Section("Quantity"));
            CraftCheck one = CraftService.Evaluate(sel, 1L); long cap = Math.Max(1L, one.maxAffordable); if (craftQty > cap && cap >= 1L && one.canCraft) craftQty = cap; if (craftQty < 1L) craftQty = 1L;
            body.Add(QuantityRow());
            CraftCheck c = CraftService.Evaluate(sel, craftQty);
            body.Add(Section("Requirements" + (c.discount > 0d ? "  (crafting efficiency -" + (int)Math.Round(c.discount * 100d) + "%)" : "")));
            CostBlock(detailLive, body, c.costs, c.money, craftQty);
            foreach (Req q in sel.requirements) body.Add(ReqLine(detailLive, q));
            if (sel.requirements.Count > 0) foreach (Req q in sel.requirements) if (q.kind == ReqKind.Blueprint) { Req qq = q; body.Add(Link("Where do I get this blueprint?", () => { craftTab = "blueprints"; bpSelected = qq.id; Rebuild(); })); }

            RecipeDef rec = sel; long qty = craftQty; int lvlNow = craftLevel;
            actions.Add(LiveBtn(detailLive, () => "Craft " + qty + (weapon ? " weapon" + (qty > 1 ? "s" : "") : ""), () =>
            {
                if (CraftService.TryCraft(rec, qty, lvlNow, out string msg)) Notify("craft", "Crafted", msg, true); else UiOverlay.Error(msg);
            }, ButtonKind.Primary, () => { CraftCheck cc = CraftService.Evaluate(rec, qty); return cc.canCraft ? null : cc.blocker; }));
            actions.Add(LiveLabel(detailLive, () => { CraftCheck cc = CraftService.Evaluate(rec, qty); return cc.canCraft ? "Ready to craft." : cc.blocker; }, "ind-actions__note"));
        }

        private VisualElement QuantityRow()
        {
            var box = new VisualElement(); box.style.flexDirection = FlexDirection.Row; box.style.flexWrap = Wrap.Wrap; box.style.alignItems = Align.Center; box.style.flexShrink = 0f;
            foreach (long p in new long[] { 1, 5, 10, 25 }) { long v = p; Button b = Chip(box, p.ToString(), craftQty == p, () => { craftQty = v; BuildCraftDetail(); }); }
            Chip(box, "Max", false, () => { RecipeDef r = RecipeCatalog.Get(craftSelected); craftQty = r != null ? Math.Max(1L, CraftService.Evaluate(r, 1L).maxAffordable) : 1L; BuildCraftDetail(); });
            var field = new TextField { value = craftQty.ToString() }; field.style.width = 70; UiTextFocus.Register(field);
            field.RegisterCallback<FocusOutEvent>(e => { if (long.TryParse(field.value, System.Globalization.NumberStyles.Integer, Inv, out long q)) { craftQty = Math.Max(1L, Math.Min(q, 1000000L)); BuildCraftDetail(); } });
            box.Add(field); return box;
        }

        /// <summary>Input -> output layout for fragment conversion and component recipes.</summary>
        private void BuildFlow(VisualElement body, RecipeDef r)
        {
            var hero = new VisualElement(); hero.AddToClassList("ind-hero"); body.Add(hero);
            var flow = new VisualElement(); flow.AddToClassList("ind-flow"); hero.Add(flow);
            Cost[] ins = r.inputs; for (int i = 0; i < ins.Length; i++) { if (i > 0) flow.Add(L("+", "ind-flow__arrow")); flow.Add(FlowBox(ins[i].id, ins[i].amount * craftQty)); }
            flow.Add(L("\u2192", "ind-flow__arrow"));
            for (int i = 0; i < r.outputs.Length; i++) { if (i > 0) flow.Add(L("+", "ind-flow__arrow")); flow.Add(FlowBox(r.outputs[i].id, r.outputs[i].amount * craftQty)); }
        }
        private VisualElement FlowBox(string id, long amount)
        {
            var b = new VisualElement(); b.AddToClassList("ind-flow__box"); b.Add(MaterialIconCatalog.Create(id, 52f)); b.Add(L("\u00D7" + N(amount), "ind-tile__qty")); Label n = L(MaterialCatalog.NameOf(id), "ind-tile__name"); n.style.maxWidth = 130; b.Add(n); return b;
        }

        private void AddRollRanges(VisualElement body, WeaponDefinition def, Rarity rarity)
        {
            var catalog = IndustryContext.Equipment != null ? IndustryContext.Equipment.Catalog : null; if (catalog == null || catalog.generationConfig == null) return;
            int lvl = Mathf.Clamp(craftLevel, 1, Math.Max(1, CraftService.MaxItemLevel)); var gen = new WeaponGenerator(catalog.generationConfig, new SystemRandomSource());
            WeaponInstance lo = gen.GenerateWithQualities(def, rarity, lvl, 0d, 0d), hi = gen.GenerateWithQualities(def, rarity, lvl, 1d, 1d);
            body.Add(Section("Possible rolls at item level " + lvl + "  (not guaranteed)"));
            body.Add(KvStatic("Damage", N(lo.Damage) + " - " + N(hi.Damage)));
            body.Add(KvStatic("Fire rate", lo.ShotsPerSecond.ToString("0.##", Inv) + " - " + hi.ShotsPerSecond.ToString("0.##", Inv) + " /s"));
            body.Add(KvStatic("DPS (before bonuses)", N(lo.Damage * lo.ShotsPerSecond) + " - " + N(hi.Damage * hi.ShotsPerSecond)));
        }

        // ================================================================== Enhance

        private void BuildEnhanceTab(VisualElement root)
        {
            Split(root, 0.40f, out VisualElement left, out VisualElement right);
            var search = UiKit.MakeSearchField("Search weapons", t => { enhSearch = t ?? ""; Rebuild(); }, out TextField f); f.SetValueWithoutNotify(enhSearch); left.Add(search);
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll);
            var eq = IndustryContext.Equipment; var inv = IndustryContext.Inventory; var list = new List<WeaponInstance>();
            if (eq != null && eq.Weapon != null) list.Add(eq.Weapon);
            if (inv != null) foreach (WeaponInstance w in inv.Inventory.Items) list.Add(w);
            list.Sort((a, b) => b.Rarity != a.Rarity ? b.Rarity.CompareTo(a.Rarity) : b.EnhancementRank != a.EnhancementRank ? b.EnhancementRank.CompareTo(a.EnhancementRank) : b.ItemLevel.CompareTo(a.ItemLevel));
            WeaponInstance sel = null; foreach (WeaponInstance w in list) if (w.Id == enhSelected) sel = w;
            if (sel == null && list.Count > 0) { sel = list[0]; enhSelected = sel.Id; }
            var rows = new Dictionary<string, VisualElement>();
            foreach (WeaponInstance w in list)
            {
                if (enhSearch.Length > 0 && (RarityName(w.Rarity) + " " + WeaponTypeName(w)).IndexOf(enhSearch, StringComparison.OrdinalIgnoreCase) < 0) continue;
                WeaponInstance ww = w; string id = w.Id; bool equipped = eq != null && eq.Weapon != null && eq.Weapon.Id == id;
                var row = new VisualElement(); row.AddToClassList("ind-row"); row.AddToClassList("ind-row--tall"); if (id == enhSelected) row.AddToClassList("ind-row--selected");
                var th = new VisualElement { pickingMode = PickingMode.Ignore }; th.AddToClassList("ind-thumb"); th.style.width = 64; th.style.height = 38; row.Add(th); if (TryDefinition(w, out WeaponDefinition d)) SetThumb(th, d, w.Rarity);
                Stack(row, RarityName(w.Rarity) + " " + WeaponTypeName(w), out Label nm, out Label lv); nm.style.color = RarityColor(w.Rarity); lv.text = "Item level " + w.ItemLevel;
                Label rk = L("", "ind-row__right"); row.Add(rk); listLive.Add(() => SetText(rk, (equipped ? "Equipped  " : "") + "+" + ww.EnhancementRank));
                row.RegisterCallback<ClickEvent>(e => { enhSelected = id; foreach (var kv in rows) SetClass(kv.Value, "ind-row--selected", kv.Key == id); BuildEnhanceDetail(right); });
                rows[id] = row; scroll.Add(row);
            }
            if (list.Count == 0) scroll.Add(L("You have no weapon to enhance.", "ind-muted"));
            BuildEnhanceDetail(right);
        }

        private void BuildEnhanceDetail(VisualElement host)
        {
            detailLive.Clear(); var inv = IndustryContext.Inventory; var eq = IndustryContext.Equipment; WeaponInstance w = null;
            if (eq != null && eq.Weapon != null && eq.Weapon.Id == enhSelected) w = eq.Weapon; else if (inv != null) w = inv.Inventory.Find(enhSelected);
            if (w == null) { host.Clear(); host.Add(L("Select a weapon.", "ind-muted")); return; }
            DetailFrame(host, out VisualElement body, out VisualElement actions); WeaponInstance weapon = w;
            TryDefinition(w, out WeaponDefinition def);
            var hero = new VisualElement(); hero.AddToClassList("ind-preview"); hero.style.height = 110; body.Add(hero);
            var th = new VisualElement(); th.style.flexGrow = 1f; th.style.alignSelf = Align.Stretch; th.AddToClassList("ind-thumb--large"); hero.Add(th); if (def != null) SetThumb(th, def, w.Rarity);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            Label nm = L(RarityName(w.Rarity) + " " + WeaponTypeName(w), "ind-head2__name"); nm.style.color = RarityColor(w.Rarity); nm.style.marginLeft = 0; head.Add(nm);
            head.Add(Pill("Item level " + w.ItemLevel, "")); head.Add(Pill("Roll " + UiFormat.Percent(WeaponRollQuality.Overall(w)), ""));
            body.Add(ProgressRow(detailLive, () => (float)weapon.EnhancementRank / IndustryConfig.EnhancementCap, () => "Enhancement rank " + weapon.EnhancementRank + " / " + IndustryConfig.EnhancementCap, () => weapon.EnhancementRank >= IndustryConfig.EnhancementCap ? "Maximum" : "Next: +" + (weapon.EnhancementRank + 1), "ind-bar__fill--money"));

            body.Add(Section("Statistics"));
            var head2 = new VisualElement(); head2.AddToClassList("ind-table-head"); head2.Add(L("", "ind-cell", "ind-cell--name")); head2.Add(L("Rolled", "ind-cell")); head2.Add(L("Now", "ind-cell")); head2.Add(L("After +1", "ind-cell")); head2.Add(L("Change", "ind-cell")); body.Add(head2);
            AddStatRow(body, "Damage", () => weapon.BaseDamage, () => weapon.Damage, () => EnhanceService.Preview(weapon).damageNext);
            AddStatRow(body, "Fire rate", () => weapon.ShotsPerSecond, () => weapon.ShotsPerSecond, () => weapon.ShotsPerSecond, "/s");
            AddStatRow(body, "DPS", () => weapon.BaseDamage * weapon.ShotsPerSecond, () => weapon.Damage * weapon.ShotsPerSecond, () => EnhanceService.Preview(weapon).dpsNext);
            if (def != null)
            {
                int cat = (int)def.category;
                AddStatRow(body, "DPS with your bonuses", () => weapon.BaseDamage * weapon.ShotsPerSecond, () => WeaponController.EffectiveFor(new WeaponStats(weapon.Damage, weapon.ShotsPerSecond, def.bulletSpeed, def.range), cat).Dps, () => { EnhancePreview p = EnhanceService.Preview(weapon); return p.atCap ? WeaponController.EffectiveFor(new WeaponStats(weapon.Damage, weapon.ShotsPerSecond, def.bulletSpeed, def.range), cat).Dps : WeaponController.EffectiveFor(new WeaponStats(p.damageNext, weapon.ShotsPerSecond, def.bulletSpeed, def.range), cat).Dps; });
            }
            body.Add(L("Rolled = the weapon as generated. Now = with its enhancement rank. The last row adds your character-wide damage and attack-speed bonuses (the same calculation used in combat).", "ind-muted"));
            var range = IndustryContext.Range; if (range != null && range.Facility != null && range.Facility.FindRobotWithWeapon(w.Id) != null) body.Add(L("This weapon is assigned to a robot: enhancing it raises that robot's production.", "ind-good"));

            body.Add(Section("Next rank requirements"));
            EnhancePreview pv = EnhanceService.Preview(w);
            if (pv.atCap) body.Add(L("This weapon is at its maximum enhancement rank.", "ind-good"));
            else
            {
                CostBlock(detailLive, body, pv.costs, pv.money);
                int smith = EnhancementMath.SmithingLevelFor(pv.nextRank); string rs = EnhancementMath.ResearchFor(pv.nextRank);
                if (smith > 0) body.Add(ReqLine(detailLive, new Req(ReqKind.Skill, "smithing", smith)));
                if (rs != null) body.Add(ReqLine(detailLive, new Req(ReqKind.Research, rs, 1)));
            }
            actions.Add(LiveBtn(detailLive, () => { EnhancePreview p = EnhanceService.Preview(weapon); return p.atCap ? "Maximum rank" : "Enhance to +" + p.nextRank; }, () =>
            {
                if (EnhanceService.TryEnhance(weapon, out string msg)) Notify("enhance", "Enhanced", msg, true); else UiOverlay.Error(msg);
            }, ButtonKind.Primary, () => { EnhancePreview p = EnhanceService.Preview(weapon); return p.canEnhance ? null : p.blocker; }));
            actions.Add(LiveLabel(detailLive, () => { EnhancePreview p = EnhanceService.Preview(weapon); return p.canEnhance ? "No chance of failure; the weapon is never destroyed." : p.blocker; }, "ind-actions__note"));
        }

        private void AddStatRow(VisualElement body, string name, Func<double> rolled, Func<double> now, Func<double> next, string unit = "")
        {
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.flexShrink = 0f; row.style.paddingTop = 3; row.style.paddingBottom = 3; row.style.paddingLeft = 8; row.style.paddingRight = 8; body.Add(row);
            row.Add(L(name, "ind-cell", "ind-cell--name"));
            Label a = L("", "ind-cell"), b = L("", "ind-cell"), c = L("", "ind-cell"), d = L("", "ind-cell"); row.Add(a); row.Add(b); row.Add(c); row.Add(d);
            detailLive.Add(() =>
            {
                double r = rolled(), n = now(), x = next(); SetText(a, N(r) + unit); SetText(b, N(n) + unit); SetText(c, N(x) + unit);
                double diff = x - n; SetText(d, Math.Abs(diff) < 1e-9 ? "-" : "+" + N(diff) + (n > 0 ? "  (+" + (diff / n * 100d).ToString("0.#", Inv) + "%)" : "")); Tone(d, diff);
            });
        }

        // ================================================================== Blueprints

        private void BuildBlueprintTab(VisualElement root)
        {
            int total = BlueprintCatalog.All.Count, have = 0; foreach (BlueprintDef b in BlueprintCatalog.All) if (IndustryRuntime.Blueprints.Contains(b.id)) have++;
            var prog = new VisualElement(); prog.style.flexShrink = 0f; root.Add(prog);
            prog.Add(ProgressRow(pageLive, () => (float)CountBlueprints() / Math.Max(1, total), () => "Blueprint collection: " + CountBlueprints() + " / " + total, null, "ind-bar__fill--good"));
            Split(root, 0.40f, out VisualElement left, out VisualElement right);
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll);
            if (!BlueprintCatalog.TryGet(bpSelected, out _) && BlueprintCatalog.All.Count > 0) bpSelected = BlueprintCatalog.All[0].id;
            var rows = new Dictionary<string, VisualElement>();
            foreach (BlueprintDef b in BlueprintCatalog.All)
            {
                BlueprintDef bb = b; var row = new VisualElement(); row.AddToClassList("ind-row"); row.style.height = 48; if (b.id == bpSelected) row.AddToClassList("ind-row--selected");
                row.Add(UiIcons.Create("crafting", 28f, new Color(0.38f, 0.65f, 0.98f), new Color(0.96f, 0.77f, 0.26f))); row.Add(L(b.name, "ind-row__name"));
                Label st = L("", "ind-row__right"); row.Add(st); listLive.Add(() => { bool h = IndustryRuntime.Blueprints.Contains(bb.id); SetText(st, h ? "Unlocked" : "Locked"); SetClass(st, "ind-good", h); SetClass(row, "ind-row--locked", !h); });
                row.RegisterCallback<ClickEvent>(e => { bpSelected = bb.id; foreach (var kv in rows) SetClass(kv.Value, "ind-row--selected", kv.Key == bb.id); BuildBlueprintDetail(right); });
                rows[b.id] = row; scroll.Add(row);
            }
            BuildBlueprintDetail(right);
        }
        private static int CountBlueprints() { int h = 0; foreach (BlueprintDef b in BlueprintCatalog.All) if (IndustryRuntime.Blueprints.Contains(b.id)) h++; return h; }

        private void BuildBlueprintDetail(VisualElement host)
        {
            detailLive.Clear(); if (!BlueprintCatalog.TryGet(bpSelected, out BlueprintDef b)) { host.Clear(); return; }
            DetailFrame(host, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head); head.Add(UiIcons.Create("crafting", 48f, new Color(0.38f, 0.65f, 0.98f), new Color(0.96f, 0.77f, 0.26f))); head.Add(L(b.name, "ind-head2__name"));
            Label state = LiveLabel(detailLive, () => IndustryRuntime.Blueprints.Contains(b.id) ? "Unlocked" : "Locked", "ind-pill"); head.Add(state);
            detailLive.Add(() => { bool h = IndustryRuntime.Blueprints.Contains(b.id); SetClass(state, "ind-pill--good", h); SetClass(state, "ind-pill--warn", !h); });
            body.Add(L(b.description, "ind-muted"));
            body.Add(Section("How to obtain"));
            body.Add(L(b.startsUnlocked ? "Known from the start." : b.source, "ind-kv__value"));
            var links = new VisualElement(); links.AddToClassList("ind-links"); body.Add(links);
            if (!string.IsNullOrEmpty(b.bossId)) { string bid = b.bossId; InfinityForge.World.BossData bd = null; foreach (InfinityForge.World.BossData x in InfinityForge.World.BossCatalog.All) if (x.id == bid) bd = x; links.Add(Link("Boss: " + (bd != null ? bd.name : bid), () => NavigateTo("bosses"))); }
            if (!string.IsNullOrEmpty(b.researchId)) { string rid = b.researchId; ResearchNode rn = ResearchCatalog.Get(rid); links.Add(Link("Research: " + (rn != null ? rn.name : rid), () => { if (rn != null) { resBranch = ((int)rn.branch).ToString(); resSelected = rid; } NavigateTo("research"); })); }
            body.Add(Section("Recipes this blueprint unlocks"));
            var rl = new VisualElement(); rl.AddToClassList("ind-links"); body.Add(rl);
            foreach (string rid in b.recipeIds) { RecipeDef r = RecipeCatalog.Get(rid); if (r != null) { RecipeDef rr = r; rl.Add(Link(r.name, () => OpenRecipe(rr))); } }
            actions.Add(L("Blueprints are permanent. They are unlocked by playing, never by previewing.", "ind-actions__note"));
        }
    }
}
