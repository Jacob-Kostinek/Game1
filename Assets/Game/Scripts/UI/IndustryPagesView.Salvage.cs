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
        private readonly HashSet<string> salvageSel = new HashSet<string>();
        private string salvSearch = ""; private int salvTypeFilter = -1;
        private int bulkMaxRarity = 0, bulkMaxLevel = 9999; private double bulkMaxRoll = 1d;     // default bulk selection: Common
        private float salvageLockUntil; private int salvInvVersion = int.MinValue;
        private readonly List<WeaponInstance> salvShown = new List<WeaponInstance>(); private ListView salvList; private VisualElement salvPreviewHost, salvToolbarHost; private Label salvBulkLabel;
        private readonly List<KeyValuePair<Button, Func<bool>>> salvChips = new List<KeyValuePair<Button, Func<bool>>>();

        private sealed class SalvRow : VisualElement
        {
            public string WeaponId; public Toggle Check; public VisualElement Thumb; public Label Name, Sub, Tag;
        }

        private int InventoryVersion()
        {
            var inv = IndustryContext.Inventory; if (inv == null) return 0;
            unchecked
            {
                int h = inv.Inventory.Count;
                foreach (WeaponInstance w in inv.Inventory.Items) h = h * 31 + w.Id.GetHashCode() + w.EnhancementRank * 7 + (inv.Locks.IsLocked(w.Id) ? 3 : 0);
                var eq = IndustryContext.Equipment; if (eq != null && eq.Slots != null && eq.Slots.PrimaryWeapon != null) h = h * 31 + eq.Slots.PrimaryWeapon.Id.GetHashCode();
                return h;
            }
        }

        private void BuildSalvage(VisualElement root)
        {
            salvChips.Clear(); salvInvVersion = int.MinValue;
            Header(root, "Break unwanted equipment down into materials. Equipped, locked and robot-assigned weapons are always protected. Nothing is selected automatically.");
            Split(root, 0.52f, out VisualElement left, out VisualElement right);
            var inv = IndustryContext.Inventory; if (inv == null) { left.Add(L("No inventory.", "ind-muted")); return; }

            var search = UiKit.MakeSearchField("Search by name or rarity", t => { salvSearch = t ?? ""; RefreshSalvageList(true); }, out TextField f); f.SetValueWithoutNotify(salvSearch); left.Add(search);
            VisualElement bar = Toolbar(left);
            SalvChip(bar, "All types", () => salvTypeFilter < 0, () => salvTypeFilter = -1);
            foreach (WeaponCategory wc in Enum.GetValues(typeof(WeaponCategory))) { int wi = (int)wc; SalvChip(bar, wc.ToString(), () => salvTypeFilter == wi, () => salvTypeFilter = wi); }

            // bulk selection criteria
            left.Add(L("BULK SELECTION", "ind-section"));
            VisualElement b1 = Toolbar(left); b1.Add(L("Up to rarity", "ind-muted")); b1.style.marginBottom = 0;
            foreach (Rarity r in Enum.GetValues(typeof(Rarity))) { int ri = (int)r; SalvChip(b1, RarityName(r), () => bulkMaxRarity == ri, () => bulkMaxRarity = ri, true); }
            VisualElement b2 = Toolbar(left); b2.Add(L("Max item level", "ind-muted")); foreach (int lv in new[] { 10, 25, 50, 9999 }) { int l2 = lv; SalvChip(b2, l2 >= 9999 ? "Any" : l2.ToString(), () => bulkMaxLevel == l2, () => bulkMaxLevel = l2, true); }
            b2.Add(L("   Max roll", "ind-muted")); foreach (double rr in new[] { 0.25d, 0.5d, 0.75d, 1d }) { double r2 = rr; SalvChip(b2, r2 >= 1d ? "Any" : (int)(r2 * 100) + "%", () => Math.Abs(bulkMaxRoll - r2) < 1e-6, () => bulkMaxRoll = r2, true); }
            VisualElement b3 = Toolbar(left);
            salvBulkLabel = L("", "ind-muted"); salvBulkLabel.style.marginRight = 10;
            b3.Add(Btn("Select matching", () => { foreach (WeaponInstance w in new List<WeaponInstance>(inv.Inventory.Items)) if (BulkMatches(w)) salvageSel.Add(w.Id); AfterSelectionChanged(); }, ButtonKind.Secondary, "Selects every unprotected weapon that meets the criteria above."));
            b3.Add(Btn("Select shown", () => { foreach (WeaponInstance w in salvShown) if (IndustryContext.ProtectionReason(w) == null) salvageSel.Add(w.Id); AfterSelectionChanged(); }, ButtonKind.Secondary, "Selects every unprotected weapon currently listed."));
            b3.Add(Btn("Clear", () => { salvageSel.Clear(); AfterSelectionChanged(); })); b3.Add(salvBulkLabel);

            salvList = new ListView { fixedItemHeight = 66, selectionType = SelectionType.None, virtualizationMethod = CollectionVirtualizationMethod.FixedHeight, showAlternatingRowBackgrounds = AlternatingRowBackground.None };
            salvList.AddToClassList("ind-list"); salvList.itemsSource = salvShown; salvList.makeItem = MakeSalvRow; salvList.bindItem = BindSalvRow; salvList.horizontalScrollingEnabled = false; left.Add(salvList);

            salvPreviewHost = right; RefreshSalvageList(true); BuildSalvagePreview();
        }

        private void SalvChip(VisualElement bar, string text, Func<bool> active, Action act, bool bulk = false)
        {
            Button b = Chip(bar, text, active(), () => { act(); foreach (var c in salvChips) SetClass(c.Key, "chip--active", c.Value()); if (bulk) UpdateBulkCount(); else RefreshSalvageList(true); });
            salvChips.Add(new KeyValuePair<Button, Func<bool>>(b, active));
        }

        private bool BulkMatches(WeaponInstance w)
        {
            return (int)w.Rarity <= bulkMaxRarity && w.ItemLevel <= bulkMaxLevel && WeaponRollQuality.Overall(w) <= bulkMaxRoll + 1e-9 && IndustryContext.ProtectionReason(w) == null;
        }
        private void UpdateBulkCount()
        {
            var inv = IndustryContext.Inventory; if (inv == null || salvBulkLabel == null) return;
            int n = 0; foreach (WeaponInstance w in inv.Inventory.Items) if (BulkMatches(w)) n++; SetText(salvBulkLabel, n + " match the criteria");
        }

        private VisualElement MakeSalvRow()
        {
            var row = new SalvRow { focusable = false }; row.AddToClassList("ind-row"); row.style.height = 62; row.style.marginBottom = 0;
            row.Check = new Toggle(); row.Check.style.marginRight = 6; row.Add(row.Check);
            row.Thumb = new VisualElement { pickingMode = PickingMode.Ignore }; row.Thumb.AddToClassList("ind-thumb"); row.Thumb.style.width = 72; row.Thumb.style.height = 44; row.Thumb.style.flexShrink = 0f; row.Add(row.Thumb);
            Stack(row, "", out Label sn, out Label ss); row.Name = sn; row.Sub = ss;
            row.Tag = L("", "ind-row__right"); row.Add(row.Tag);
            row.Check.RegisterValueChangedCallback(e => { if (row.WeaponId == null) return; if (e.newValue) salvageSel.Add(row.WeaponId); else salvageSel.Remove(row.WeaponId); SetClass(row, "ind-row--selected", e.newValue); BuildSalvagePreview(); });
            row.RegisterCallback<ClickEvent>(e => { if (e.target is Toggle || (e.target is VisualElement ve && ve.GetFirstAncestorOfType<Toggle>() != null)) return; if (row.WeaponId != null && row.Check.enabledSelf) row.Check.value = !row.Check.value; });
            return row;
        }

        private void BindSalvRow(VisualElement el, int index)
        {
            var row = (SalvRow)el; if (index < 0 || index >= salvShown.Count) { row.WeaponId = null; return; }
            WeaponInstance w = salvShown[index]; row.WeaponId = w.Id; string why = IndustryContext.ProtectionReason(w);
            row.Name.text = RarityName(w.Rarity) + " " + WeaponTypeName(w) + (w.EnhancementRank > 0 ? "  +" + w.EnhancementRank : ""); row.Name.style.color = RarityColor(w.Rarity);
            row.Sub.text = "Level " + w.ItemLevel + "   Roll " + UiFormat.Percent(WeaponRollQuality.Overall(w));
            row.Tag.text = why ?? ""; SetClass(row.Tag, "ind-warn", why != null);
            row.Check.SetValueWithoutNotify(salvageSel.Contains(w.Id)); row.Check.SetEnabled(why == null); SetClass(row, "ind-row--locked", why != null); SetClass(row, "ind-row--selected", salvageSel.Contains(w.Id));
            if (TryDefinition(w, out WeaponDefinition d)) SetThumb(row.Thumb, d, w.Rarity); else row.Thumb.style.backgroundImage = StyleKeyword.Null;
        }

        /// <summary>Re-filters the shown list. ListView keeps its scroll position on RefreshItems; the list is only rebuilt when the inventory really changed or a filter changed.</summary>
        private void RefreshSalvageList(bool force)
        {
            var inv = IndustryContext.Inventory; if (inv == null || salvList == null) return;
            int v = InventoryVersion(); if (!force && v == salvInvVersion) return; salvInvVersion = v;
            salvShown.Clear();
            foreach (WeaponInstance w in inv.Inventory.Items)
            {
                if (salvTypeFilter >= 0 && IndustryContext.CategoryOf(w) != salvTypeFilter) continue;
                if (salvSearch.Length > 0 && (RarityName(w.Rarity) + " " + WeaponTypeName(w)).IndexOf(salvSearch, StringComparison.OrdinalIgnoreCase) < 0) continue;
                salvShown.Add(w);
            }
            salvShown.Sort((a, b) => b.Rarity != a.Rarity ? b.Rarity.CompareTo(a.Rarity) : b.ItemLevel.CompareTo(a.ItemLevel));
            salvageSel.RemoveWhere(id => inv.Inventory.Find(id) == null || IndustryContext.ProtectionReason(inv.Inventory.Find(id)) != null);
            salvList.RefreshItems(); UpdateBulkCount(); BuildSalvagePreview();
        }

        private void AfterSelectionChanged() { salvList?.RefreshItems(); BuildSalvagePreview(); }
        private void TickSalvage() { RefreshSalvageList(false); }

        private void BuildSalvagePreview()
        {
            if (salvPreviewHost == null) return;
            detailLive.Clear(); DetailFrame(salvPreviewHost, out VisualElement body, out VisualElement actions);
            var ids = new List<string>(salvageSel); SalvagePreview p = SalvageService.Preview(ids); var inv = IndustryContext.Inventory;
            body.Add(L("Salvage preview", "ind-head2__name")); body.Add(L(p.count == 0 ? "Select weapons on the left." : p.count + " weapon" + (p.count == 1 ? "" : "s") + " selected", "ind-muted"));
            body.Add(Section("Selected by rarity"));
            var byRarity = new int[7]; double enhRecovered = 0d;
            foreach (string id in ids) { WeaponInstance w = inv != null ? inv.Inventory.Find(id) : null; if (w == null || IndustryContext.ProtectionReason(w) != null) continue; byRarity[(int)w.Rarity]++; enhRecovered += SalvageMath.EnhancementScrapRecovered(w); }
            bool any = false; for (int i = 6; i >= 0; i--) if (byRarity[i] > 0) { any = true; Label l = L(RarityName((Rarity)i) + "  \u00D7" + byRarity[i], "ind-kv__value"); l.style.color = RarityColor((Rarity)i); l.style.unityTextAlign = TextAnchor.MiddleLeft; body.Add(l); }
            if (!any) body.Add(L("None", "ind-muted"));
            body.Add(Kv(detailLive, "Yield multiplier", () => "\u00D7" + SalvageService.YieldMultiplier.ToString("0.###", Inv)));
            body.Add(Section("You receive"));
            if (p.yields.Count == 0) body.Add(L("Nothing yet", "ind-muted"));
            foreach (var kv in p.yields)
            {
                var row = new VisualElement(); row.AddToClassList("ind-cost"); row.Add(MaterialIconCatalog.Create(kv.Key, 28f)); row.Add(L(MaterialCatalog.NameOf(kv.Key), "ind-cost__name"));
                row.Add(L("+" + (kv.Value >= 100 ? N(kv.Value) : kv.Value.ToString("0.##", Inv)), "ind-cost__qty", "ind-good")); body.Add(row);
            }
            if (enhRecovered > 0d) body.Add(L("Includes " + N(enhRecovered * SalvageService.YieldMultiplier) + " Metal Scrap recovered from enhancement ranks.", "ind-muted"));
            body.Add(L("Yields are exact (no random failure) and fractions carry over, so nothing is lost.", "ind-muted"));
            if (p.epicOrBetter > 0) body.Add(L(p.epicOrBetter + " selected weapon(s) are Epic or better: you will be asked to confirm.", "ind-warn"));
            if (p.skipped.Count > 0) body.Add(L(p.skipped.Count + " selected weapon(s) are no longer eligible and will be skipped.", "ind-bad"));
            int count = p.count, epic = p.epicOrBetter;
            Button go = Btn(count == 0 ? "Salvage" : "Salvage " + count + (count == 1 ? " weapon" : " weapons"), () =>
            {
                if (Time.unscaledTime < salvageLockUntil) return; salvageLockUntil = Time.unscaledTime + 0.6f;
                var chosen = new List<string>(salvageSel);
                Action doIt = () => { SalvagePreview r = SalvageService.TrySalvage(chosen); salvageSel.Clear(); if (r.count > 0) Notify("salvage", "Salvaged " + r.count + " weapon(s)", SalvageSummary(r), true); RefreshSalvageList(true); };
                if (epic > 0) UiOverlay.Confirm("Salvage valuable equipment?", epic + " of the selected weapons are Epic or better. This cannot be undone.", "Salvage", true, doIt); else doIt();
            }, ButtonKind.Danger, count == 0 ? "Select at least one weapon." : null);
            go.SetEnabled(count > 0); actions.Add(go);
            actions.Add(L("Locked, equipped and robot-assigned weapons can never be salvaged.", "ind-actions__note"));
        }

        private static string SalvageSummary(SalvagePreview r)
        {
            var parts = new List<string>(); foreach (var kv in r.yields) parts.Add("+" + (kv.Value >= 100 ? N(kv.Value) : kv.Value.ToString("0.#", Inv)) + " " + MaterialCatalog.NameOf(kv.Key));
            return string.Join(", ", parts);
        }
    }
}
