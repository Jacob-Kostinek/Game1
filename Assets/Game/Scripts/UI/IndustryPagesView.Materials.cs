using System;
using System.Collections.Generic;
using InfinityForge.Industry;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public partial class IndustryPagesView
    {
        private string matSearch = "", matSelected = "iron_ore", matSort = "name"; private int matCategory = -1; private bool matOwnedOnly;
        private sealed class MatEntry { public MaterialDef def; public VisualElement el; }
        private readonly Dictionary<string, MatEntry> matEntries = new Dictionary<string, MatEntry>();
        private VisualElement matContainer, matDetailHost; private ScrollView matScrollHost; private readonly List<KeyValuePair<Button, Func<bool>>> matChips = new List<KeyValuePair<Button, Func<bool>>>();

        private static bool MatGrid { get { return PlayerPrefs.GetInt("ind.materials.grid", 1) == 1; } set { PlayerPrefs.SetInt("ind.materials.grid", value ? 1 : 0); } }

        /// <summary>Shortage: more is consumed than produced and the stock would run out within two minutes.</summary>
        private static bool Shortage(string id)
        {
            double net = IndustryRates.Net(id); if (net >= -0.005) return false;
            return IndustryRuntime.Materials.Get(id) / -net < 120d;
        }

        private void MatChip(VisualElement bar, string text, Func<bool> active, Action act)
        {
            Button b = Chip(bar, text, active(), () => { act(); foreach (var c in matChips) SetClass(c.Key, "chip--active", c.Value()); ApplyMatFilter(); });
            matChips.Add(new KeyValuePair<Button, Func<bool>>(b, active));
        }

        private void BuildMaterials(VisualElement root)
        {
            matChips.Clear();
            Header(root, "Everything you gather, mine and make. Stored separately from equipment, with no storage limit.");
            // overview (counts, never a sum of unrelated units)
            var stats = new VisualElement(); stats.AddToClassList("ind-stats"); root.Add(stats);
            AddStat(stats, "Materials discovered", () => { int d = 0; foreach (MaterialDef m in MaterialCatalog.All) if (IndustryRuntime.Materials.Acquired(m.id) > 0d) d++; return d + " / " + MaterialCatalog.All.Count; });
            AddStat(stats, "Currently owned", () => { int d = 0; foreach (MaterialDef m in MaterialCatalog.All) if (IndustryRuntime.Materials.Get(m.id) > 0L) d++; return d.ToString(); });
            AddStat(stats, "Being produced", () => { int d = 0; foreach (MaterialDef m in MaterialCatalog.All) if (IndustryRates.Net(m.id) > 0.005) d++; return d.ToString(); });
            AddStat(stats, "Running short", () => { int d = 0; foreach (MaterialDef m in MaterialCatalog.All) if (Shortage(m.id)) d++; return d.ToString(); });

            Split(root, 0.42f, out VisualElement left, out VisualElement right);
            var search = UiKit.MakeSearchField("Search materials", t => { matSearch = t ?? ""; ApplyMatFilter(); }, out TextField field); field.SetValueWithoutNotify(matSearch); left.Add(search);
            VisualElement bar = Toolbar(left);
            MatChip(bar, "All", () => matCategory == -1, () => matCategory = -1);
            foreach (MaterialCategory cat in Enum.GetValues(typeof(MaterialCategory))) { int ci = (int)cat; MatChip(bar, CategoryName(cat), () => matCategory == ci, () => matCategory = ci); }
            VisualElement bar2 = Toolbar(left);
            MatChip(bar2, "Owned only", () => matOwnedOnly, () => matOwnedOnly = !matOwnedOnly);
            foreach (string key in new[] { "name", "amount", "tier", "production" }) { string k = key; MatChip(bar2, "Sort: " + (k == "amount" ? "owned" : k), () => matSort == k, () => matSort = k); }
            Chip(bar2, MatGrid ? "List view" : "Grid view", false, () => { MatGrid = !MatGrid; Rebuild(); });

            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("ind-list"); scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden; left.Add(scroll);
            matScrollHost = scroll; matContainer = scroll.contentContainer;
            if (MatGrid) { matContainer.AddToClassList("ind-grid"); matContainer.RegisterCallback<GeometryChangedEvent>(e => LayoutGrid()); scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(e => LayoutGrid()); }
            foreach (MaterialDef d in MaterialCatalog.All) CreateMatEntry(d);
            ApplyMatFilter();
            if (MatGrid) scroll.schedule.Execute(LayoutGrid).ExecuteLater(30);          // first layout pass: the viewport width is not known yet when the tiles are created

            matDetailHost = right; BuildMaterialDetail(matSelected);
        }

        private static string CategoryName(MaterialCategory c) { return c == MaterialCategory.Component ? "Components" : c == MaterialCategory.Fragment ? "Fragments" : c == MaterialCategory.Boss ? "Boss" : c.ToString(); }

        private void AddStat(VisualElement parent, string label, Func<string> value)
        {
            var s = new VisualElement(); s.AddToClassList("ind-stat"); s.Add(L(label, "ind-stat__label")); s.Add(LiveLabel(pageLive, value, "ind-stat__value")); parent.Add(s);
        }

        private void LayoutGrid()
        {
            if (!MatGrid || matScrollHost == null) return;
            float w = matScrollHost.contentViewport.layout.width; if (float.IsNaN(w) || w < 50f) return;
            int cols = Mathf.Clamp(Mathf.FloorToInt(w / 140f), 2, 5); float tile = Mathf.Floor(w / cols) - 8f;
            foreach (var kv in matEntries) if (kv.Value.el.style.width.value.value != tile) kv.Value.el.style.width = tile;
        }

        private void CreateMatEntry(MaterialDef d)
        {
            string id = d.id; bool grid = MatGrid; var el = new VisualElement { focusable = false }; el.userData = d;
            Label qty = L("", grid ? "ind-tile__qty" : "ind-row__right");
            if (grid)
            {
                el.AddToClassList("ind-tile"); el.Add(MaterialIconCatalog.Create(id, 40f)); el.Add(L(d.name, "ind-tile__name")); el.Add(qty);
                var dot = new VisualElement { pickingMode = PickingMode.Ignore }; dot.AddToClassList("ind-dot"); el.Add(dot);
                listLive.Add(() => { double net = IndustryRates.Net(id); bool sh = Shortage(id); SetClass(dot, "ind-dot--good", net > 0.005 && !sh); SetClass(dot, "ind-dot--bad", sh); dot.style.display = (net > 0.005 || sh) ? DisplayStyle.Flex : DisplayStyle.None; });
            }
            else
            {
                el.AddToClassList("ind-row"); el.AddToClassList("ind-row--tall"); el.Add(MaterialIconCatalog.Create(id, 32f)); Stack(el, d.name, out Label nmL, out Label catL, true); catL.text = CategoryName(d.category) + "  \u00B7  Tier " + d.tier;
                Label rate = L("", "ind-row__sub"); el.Add(rate); el.Add(qty);
                listLive.Add(() => { double net = IndustryRates.Net(id); SetText(rate, Math.Abs(net) > 0.005 ? Signed(net) : ""); Tone(rate, Shortage(id) ? -1d : net); });
            }
            listLive.Add(() => { SetText(qty, N(IndustryRuntime.Materials.Get(id))); SetClass(el, grid ? "ind-tile--empty" : "ind-row--locked", IndustryRuntime.Materials.Get(id) == 0L); });
            el.RegisterCallback<ClickEvent>(e => SelectMaterial(id));
            UiKit.Tip(el, () => "<b>" + d.name + "</b>\n" + d.description + "\nSource: " + d.sources);
            matEntries[id] = new MatEntry { def = d, el = el }; matContainer.Add(el);
            SetClass(el, grid ? "ind-tile--selected" : "ind-row--selected", id == matSelected);
        }

        private void SelectMaterial(string id)
        {
            if (matSelected == id) return;
            if (matEntries.TryGetValue(matSelected, out MatEntry old)) { SetClass(old.el, "ind-tile--selected", false); SetClass(old.el, "ind-row--selected", false); }
            matSelected = id;
            if (matEntries.TryGetValue(id, out MatEntry now)) { SetClass(now.el, "ind-tile--selected", true); SetClass(now.el, "ind-row--selected", true); }
            BuildMaterialDetail(id);
        }

        /// <summary>Show/hide and reorder the existing entries. Nothing is created or destroyed, so the scroll position is kept (it is only clamped by Unity when the content gets shorter).</summary>
        private void ApplyMatFilter()
        {
            if (matContainer == null) return;
            foreach (var kv in matEntries)
            {
                MaterialDef d = kv.Value.def; bool show = true;
                if (matCategory >= 0 && (int)d.category != matCategory) show = false;
                if (matOwnedOnly && IndustryRuntime.Materials.Get(d.id) <= 0L) show = false;
                if (show && matSearch.Length > 0 && d.name.IndexOf(matSearch, StringComparison.OrdinalIgnoreCase) < 0 && CategoryName(d.category).IndexOf(matSearch, StringComparison.OrdinalIgnoreCase) < 0) show = false;
                DisplayStyle want = show ? DisplayStyle.Flex : DisplayStyle.None; if (kv.Value.el.style.display != want) kv.Value.el.style.display = want;
            }
            matContainer.Sort((a, b) =>
            {
                var da = (MaterialDef)a.userData; var db = (MaterialDef)b.userData;
                int r;
                switch (matSort)
                {
                    case "amount": r = IndustryRuntime.Materials.Get(db.id).CompareTo(IndustryRuntime.Materials.Get(da.id)); break;
                    case "tier": r = da.tier.CompareTo(db.tier); break;
                    case "production": r = IndustryRates.Net(db.id).CompareTo(IndustryRates.Net(da.id)); break;
                    default: r = 0; break;
                }
                return r != 0 ? r : string.CompareOrdinal(da.name, db.name);
            });
            LayoutGrid();
        }

        private void BuildMaterialDetail(string id)
        {
            MaterialDef d = MaterialCatalog.Get(id); detailLive.Clear(); if (d == null) { matDetailHost.Clear(); return; }
            DetailFrame(matDetailHost, out VisualElement body, out VisualElement actions);
            var head = new VisualElement(); head.AddToClassList("ind-head2"); body.Add(head);
            head.Add(MaterialIconCatalog.Create(id, 72f));
            var title = new VisualElement(); title.style.flexShrink = 1f; head.Add(title);
            var nameRow = new VisualElement(); nameRow.style.flexDirection = FlexDirection.Row; nameRow.style.alignItems = Align.Center; nameRow.style.flexWrap = Wrap.Wrap; title.Add(nameRow);
            nameRow.Add(L(d.name, "ind-head2__name")); nameRow.Add(Pill(CategoryName(d.category), "")); nameRow.Add(Pill("Tier " + d.tier, ""));
            title.Add(LiveLabel(detailLive, () => N(IndustryRuntime.Materials.Get(id)) + " owned", "ind-big"));
            body.Add(L(d.description, "ind-muted"));

            body.Add(Section("Production"));
            double P() { IndustryRates.Produced.TryGetValue(id, out double v); return v; }
            double C() { IndustryRates.Consumed.TryGetValue(id, out double v); return v; }
            body.Add(Kv(detailLive, "Production", () => Rate(P()), () => P() > 0.005 ? 1 : 0));
            body.Add(Kv(detailLive, "Consumption", () => Rate(C()), () => C() > 0.005 ? -1 : 0));
            body.Add(Kv(detailLive, "Net", () => Signed(P() - C()) + (Shortage(id) ? "  (running short)" : ""), () => P() - C()));

            body.Add(Section("Where it comes from"));
            var src = new VisualElement(); src.AddToClassList("ind-links"); body.Add(src);
            foreach (string part in (d.sources ?? "").Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries)) AddSourceLink(src, id, part.Trim());
            var made = RecipesOutputting(id); if (made.Count > 0) { body.Add(L("Recipes that produce it", "ind-muted")); body.Add(RecipeLinks(made)); }
            body.Add(Section("Where it is used"));
            var used = RecipesConsuming(id);
            if (used.Count > 0) body.Add(RecipeLinks(used)); else body.Add(L("Research, enhancement and facility costs", "ind-muted"));

            body.Add(Section("Lifetime"));
            body.Add(Kv(detailLive, "Acquired", () => N(IndustryRuntime.Materials.Acquired(id))));
            body.Add(Kv(detailLive, "Consumed", () => N(IndustryRuntime.Materials.Consumed(id))));
            body.Add(Kv(detailLive, "Manufacturing reserve", () => IndustryRuntime.Manufacturing.reserves.TryGetValue(id, out long r) && r > 0 ? N(r) + " kept back from machines" : "none"));

            if (IndustryRuntime.Manufacturing.unlocked && d.category != MaterialCategory.Boss && d.category != MaterialCategory.Fragment)
            {
                IndustryRuntime.Manufacturing.reserves.TryGetValue(id, out long cur); var f = new TextField { value = cur.ToString() }; f.style.width = 90; UiTextFocus.Register(f);
                actions.Add(L("Keep in reserve", "ind-muted")); actions.Add(f);
                actions.Add(Btn("Set reserve", () => { if (long.TryParse(f.value, System.Globalization.NumberStyles.Integer, Inv, out long v)) FacilityService.TrySetReserve(id, Math.Max(0L, v)); }, ButtonKind.Secondary, "Machines will never use the last units below this amount."));
            }
            else actions.Add(L("Reserves become available when the Manufacturing Facility is unlocked.", "ind-actions__note"));
        }

        private void AddSourceLink(VisualElement parent, string id, string token)
        {
            string page = null; Action pre = null;
            if (token.StartsWith("Mining")) page = "mining";
            else if (token.StartsWith("Salvaging")) page = "salvaging";
            else if (token.StartsWith("Manufacturing")) { page = "manufacturing"; pre = () => { manuTab = "chains"; chainMaterial = id; chainRecipe = null; }; }
            else if (token.IndexOf("crafting", StringComparison.OrdinalIgnoreCase) >= 0) { page = "crafting"; pre = () => { craftTab = "craft"; }; }
            else if (token.StartsWith("Boss")) page = "bosses";
            if (page == null) { Label plain = L(token, "ind-muted"); plain.style.marginRight = 10; parent.Add(plain); return; }
            string target = page; parent.Add(Link(token, () => { pre?.Invoke(); NavigateTo(target); }));
        }

        private static List<RecipeDef> RecipesOutputting(string id) { var l = new List<RecipeDef>(); foreach (RecipeDef r in RecipeCatalog.All) foreach (Cost o in r.outputs) if (o.id == id) { l.Add(r); break; } return l; }
        private static List<RecipeDef> RecipesConsuming(string id) { var l = new List<RecipeDef>(); foreach (RecipeDef r in RecipeCatalog.All) foreach (Cost o in r.inputs) if (o.id == id) { l.Add(r); break; } return l; }

        private VisualElement RecipeLinks(List<RecipeDef> list)
        {
            var box = new VisualElement(); box.AddToClassList("ind-links");
            foreach (RecipeDef r in list)
            {
                RecipeDef rr = r;
                box.Add(Link(r.name + (r.kind == RecipeKind.Machine ? " (" + r.machineType + ")" : ""), () => OpenRecipe(rr)));
            }
            return box;
        }

        /// <summary>Opens the system that owns a recipe with that recipe selected: Manufacturing (production chain) for machine recipes, Crafting for manual ones.</summary>
        private void OpenRecipe(RecipeDef r)
        {
            if (r.kind == RecipeKind.Machine) { manuTab = "chains"; chainRecipe = r.id; chainMaterial = r.outputs.Length > 0 ? r.outputs[0].id : null; NavigateTo("manufacturing"); }
            else { craftTab = "craft"; craftSelected = r.id; craftQty = 1; NavigateTo("crafting"); }
        }
    }
}
