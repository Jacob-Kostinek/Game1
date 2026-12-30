using System;
using System.Collections.Generic;
using InfinityForge.Extended;
using InfinityForge.Inventory;
using InfinityForge.Progression;
using InfinityForge.Weapons;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>Shared helpers for the Phase 10 pages (equipment, pets, bestiary, collections, achievements, statistics, shop, challenges, endgame). Same build-once / live-binding architecture as Phase 9.1.</summary>
    public partial class IndustryPagesView
    {
        private Action extRefresh; private int extStamp, extShownStamp;
        private bool extSubscribed;

        private void SubscribeExtended()
        {
            UnsubscribeExtended();
            if (openPage == null || !ExtPageIds.Contains(openPage)) return;
            extSubscribed = true;
            ExtendedRuntime.Gear.Changed += OnExtChanged; ExtendedRuntime.Pets.Changed += OnExtChanged; ExtendedRuntime.Achievements.Changed += OnExtChanged; ExtendedRuntime.Collections.Changed += OnExtChanged;
            ExtendedRuntime.Mastery.Changed += OnExtChanged; ExtendedRuntime.Consumables.Changed += OnExtChanged; ExtendedRuntime.Shop.Changed += OnExtChanged; ExtendedRuntime.Titles.Changed += OnExtChanged;
            ExtendedEvents.Changed += OnExtChanged; WorldChangedSub(true);
        }
        private void UnsubscribeExtended()
        {
            if (!extSubscribed) return; extSubscribed = false;
            ExtendedRuntime.Gear.Changed -= OnExtChanged; ExtendedRuntime.Pets.Changed -= OnExtChanged; ExtendedRuntime.Achievements.Changed -= OnExtChanged; ExtendedRuntime.Collections.Changed -= OnExtChanged;
            ExtendedRuntime.Mastery.Changed -= OnExtChanged; ExtendedRuntime.Consumables.Changed -= OnExtChanged; ExtendedRuntime.Shop.Changed -= OnExtChanged; ExtendedRuntime.Titles.Changed -= OnExtChanged;
            ExtendedEvents.Changed -= OnExtChanged; WorldChangedSub(false);
        }
        private void WorldChangedSub(bool on) { if (on) InfinityForge.World.WorldRuntime.Changed += OnExtChanged; else InfinityForge.World.WorldRuntime.Changed -= OnExtChanged; }
        private void OnExtChanged() { extStamp++; eventDirty = true; }

        private static readonly HashSet<string> ExtPageIds = new HashSet<string> { "equipment", "pets", "bestiary", "collections", "achievements", "statistics", "shop", "challenges", "endgame" };
        private int ExtendedSignature(int h) { return h; }          // extended pages never rebuild by themselves; lists refresh through extRefresh
        private void TickExtended()
        {
            if (extRefresh == null || extStamp == extShownStamp) return;
            extShownStamp = extStamp; extRefresh();
        }
        private void ExtReset() { extRefresh = null; extShownStamp = extStamp; }

        // ------------------------------------------------------------------ formatting

        private static string FormatLine(StatId s, BonusKind k, double v)
        {
            string name = StatInfo.Name(s), sign = v < 0d ? "-" : "+"; double a = Math.Abs(v);
            if (k == BonusKind.Additive || k == BonusKind.Points) return sign + (a * 100d).ToString("0.##", Inv) + "% " + name;
            return sign + (a >= 100d ? N(a) : a >= 10d ? a.ToString("0.#", Inv) : a.ToString("0.##", Inv)) + " " + name;
        }
        private static string FormatBonus(BonusSpec b) { return FormatLine(b.stat, b.kind, b.value); }

        private Color Rc(Rarity r) { return UiColors.Readable(ExtendedUi.RarityColor(r)); }
        private static readonly string[] RarityNames = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };

        /// <summary>A button that cycles through options (compact filter control). The label shows the current choice.</summary>
        private Button CycleButton(VisualElement parent, string prefix, string[] options, Func<int> get, Action<int> set, Action changed)
        {
            Button b = null;
            b = UiKit.MakeButton(prefix + options[get()], () => { set((get() + 1) % options.Length); b.text = prefix + options[get()]; changed(); }, ButtonKind.Secondary); b.focusable = false; parent.Add(b); return b;
        }

        private ListView VirtualList<T>(VisualElement parent, List<T> source, float rowHeight, Func<VisualElement> make, Action<VisualElement, T> bind, Action<T> onSelect)
        {
            var list = new ListView { fixedItemHeight = rowHeight, selectionType = onSelect != null ? SelectionType.Single : SelectionType.None, virtualizationMethod = CollectionVirtualizationMethod.FixedHeight, showAlternatingRowBackgrounds = AlternatingRowBackground.None };
            list.AddToClassList("ind-list"); list.itemsSource = source; list.horizontalScrollingEnabled = false;
            list.makeItem = make; list.bindItem = (el, i) => { if (i >= 0 && i < source.Count) bind(el, source[i]); };
            if (onSelect != null) list.selectionChanged += objs => { foreach (object o in objs) if (o is T t) { onSelect(t); break; } };
            parent.Add(list); return list;
        }

        private VisualElement TwoLineRow(float height, out VisualElement icon, out Label l1, out Label l2, out Label right)
        {
            var row = new VisualElement { focusable = false }; row.AddToClassList("ind-row"); row.style.height = height - 4f; row.style.marginBottom = 0f;
            icon = new VisualElement { pickingMode = PickingMode.Ignore }; icon.style.width = 40; icon.style.height = 40; icon.style.flexShrink = 0f; icon.style.marginRight = 4; row.Add(icon);
            Stack(row, "", out l1, out l2); right = L("", "ind-row__right"); row.Add(right); return row;
        }

        private VisualElement Bar(float height = 8f)
        {
            var bar = new VisualElement(); bar.AddToClassList("ind-bar"); var fill = new VisualElement(); fill.AddToClassList("ind-bar__fill"); bar.Add(fill); bar.style.height = height; return bar;
        }
        private static void SetBar(VisualElement bar, double f) { var fill = bar[0]; fill.style.width = Length.Percent((float)Mathf.Clamp01((float)f) * 100f); }

        private static VisualElement WrapRow(VisualElement parent, bool row = true)
        {
            var w = new VisualElement(); w.style.flexDirection = row ? FlexDirection.Row : FlexDirection.Column; w.style.flexWrap = row ? Wrap.Wrap : Wrap.NoWrap; w.style.flexShrink = 0f; parent.Add(w); return w;
        }

        private ScrollView PageScroll(VisualElement parent)
        {
            var s = new ScrollView(ScrollViewMode.Vertical); s.AddToClassList("ind-list"); s.horizontalScrollerVisibility = ScrollerVisibility.Hidden; s.style.flexGrow = 1f; parent.Add(s); return s;
        }

        /// <summary>One-line help text under a header.</summary>
        private static Label Hint(string text) { Label l = L(text, "ind-muted"); l.style.whiteSpace = WhiteSpace.Normal; l.style.fontSize = 14; l.style.marginBottom = 4; l.style.flexShrink = 0f; return l; }

        private static string ReasonOrNull(bool ok, string reason) { return ok ? null : reason; }
    }
}
