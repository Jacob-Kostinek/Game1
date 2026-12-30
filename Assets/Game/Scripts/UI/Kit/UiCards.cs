using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Shared card-style components used by every redesigned page (UI overhaul). All styling lives in Theme.uss under the "uc-" prefix; these factories only assemble elements,
    /// so a page never hand-builds a card, slot, stat tile, badge or foldout again. Static helpers keep references to the labels a page needs to update.
    /// </summary>
    public static class UiCards
    {
        public static readonly string[] RarityNames = { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" };
        public static readonly Color LockedBorder = new Color(0.33f, 0.38f, 0.46f), Gold = new Color(0.96f, 0.77f, 0.26f), Good = new Color(0.29f, 0.87f, 0.50f);

        private static Label L(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore }; l.AddToClassList("text");
            foreach (string c in classes) if (!string.IsNullOrEmpty(c)) l.AddToClassList(c);
            return l;
        }
        public static void SetBorder(VisualElement e, Color c) { e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c; }
        public static void SetText(Label l, string s) { if (l.text != s) l.text = s; }
        public static void SetClass(VisualElement e, string cls, bool on) { if (e.ClassListContains(cls) != on) e.EnableInClassList(cls, on); }

        // ------------------------------------------------------------------ rarity indicator (never colour alone: name + pip count)
        /// <summary>Rarity name with a pip row (1..7 pips) so rarity is readable without colour.</summary>
        public static VisualElement RarityBadge(int tier, Color color)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore }; row.AddToClassList("uc-rarity");
            var pips = new VisualElement { pickingMode = PickingMode.Ignore }; pips.AddToClassList("uc-pips"); row.Add(pips);
            for (int i = 0; i < 7; i++) { var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("uc-pip"); pips.Add(p); }
            var name = L("", "uc-rarity__name"); row.Add(name);
            SetRarity(row, tier, color); return row;
        }
        public static void SetRarity(VisualElement badge, int tier, Color color)
        {
            tier = Mathf.Clamp(tier, 0, 6); var pips = badge[0];
            for (int i = 0; i < pips.childCount; i++) { var p = pips[i]; p.style.backgroundColor = i <= tier ? color : new Color(0.2f, 0.25f, 0.33f); }
            var name = (Label)badge[1]; SetText(name, RarityNames[tier]); name.style.color = color;
        }

        // ------------------------------------------------------------------ icon tile
        public static VisualElement IconTile(string icon, float size, Color? main = null, Color? accent = null)
        {
            var t = new VisualElement { pickingMode = PickingMode.Ignore }; t.AddToClassList("uc-icontile"); t.style.width = size; t.style.height = size;
            if (!string.IsNullOrEmpty(icon) && UiIcons.Has(icon)) t.Add(UiIcons.Create(icon, size * 0.62f, main, accent)); return t;
        }

        // ------------------------------------------------------------------ equipment slot tile (loadout)
        public sealed class SlotTile : VisualElement
        {
            public readonly UiIcon Icon; public readonly Label Name, Sub; public string Key;
            private readonly string iconName;
            public SlotTile(string label, string icon)
            {
                iconName = icon; focusable = false; AddToClassList("uc-slot");
                Icon = UiIcons.Create(icon, 34f); Icon.pickingMode = PickingMode.Ignore; Add(Icon);
                Name = L(label, "uc-slot__name"); Add(Name); Sub = L("", "uc-slot__sub"); Add(Sub);
            }
            /// <summary>Colour the border and icon by rarity (or neutral when empty).</summary>
            public void SetState(bool filled, Color rarity, string sub, bool selected = false)
            {
                Color c = filled ? rarity : LockedBorder; SetBorder(this, c); Icon.SetColors(c, c); Name.style.color = filled ? c : new Color(0.62f, 0.68f, 0.78f);
                SetText(Sub, sub ?? ""); SetClass(this, "uc-slot--empty", !filled); SetClass(this, "uc-slot--selected", selected);
            }
        }

        // ------------------------------------------------------------------ stat card (big number)
        public static VisualElement StatCard(string title, out Label value, out Label sub)
        {
            var c = new VisualElement(); c.AddToClassList("uc-stat"); c.Add(L(title, "uc-stat__title"));
            value = L("", "uc-stat__value"); c.Add(value); sub = L("", "uc-stat__sub"); c.Add(sub); return c;
        }

        // ------------------------------------------------------------------ progress bars
        public sealed class Bar : VisualElement
        {
            private readonly VisualElement fill;
            public Bar(float height = 8f, Color? fillColor = null, float[] marks = null)
            {
                pickingMode = PickingMode.Ignore; AddToClassList("uc-bar"); style.height = height;
                fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.AddToClassList("uc-bar__fill"); if (fillColor.HasValue) fill.style.backgroundColor = fillColor.Value; Add(fill);
                if (marks != null) foreach (float m in marks) { var t = new VisualElement { pickingMode = PickingMode.Ignore }; t.AddToClassList("uc-bar__mark"); t.style.left = Length.Percent(m * 100f); Add(t); }
            }
            public void Set(double fraction) { fill.style.width = Length.Percent((float)Mathf.Clamp01((float)fraction) * 100f); }
        }

        /// <summary>Label row above a bar (left text, right text) then the bar. Matches the project rule "labels outside the bar".</summary>
        public static VisualElement LabeledBar(out Label left, out Label right, out Bar bar, float height = 8f, Color? fillColor = null, float[] marks = null)
        {
            var wrap = new VisualElement(); wrap.AddToClassList("uc-labeledbar");
            var row = new VisualElement(); row.AddToClassList("uc-labeledbar__row"); wrap.Add(row);
            left = L("", "uc-muted"); right = L("", "uc-muted"); row.Add(left); row.Add(right);
            bar = new Bar(height, fillColor, marks); wrap.Add(bar); return wrap;
        }

        // ------------------------------------------------------------------ expandable section
        public static VisualElement Expandable(VisualElement header, out VisualElement body, bool open = false, Action<bool> changed = null)
        {
            var root = new VisualElement(); root.AddToClassList("uc-expand");
            var head = new VisualElement(); head.AddToClassList("uc-expand__head"); head.focusable = false;
            var arrow = L(open ? "\u25BE" : "\u25B8", "uc-expand__arrow"); head.Add(arrow); head.Add(header); header.style.flexGrow = 1f; root.Add(head);
            body = new VisualElement(); body.AddToClassList("uc-expand__body"); body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None; root.Add(body);
            VisualElement b = body;
            head.RegisterCallback<ClickEvent>(e => { bool show = b.style.display == DisplayStyle.None; b.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; arrow.text = show ? "\u25BE" : "\u25B8"; changed?.Invoke(show); });
            return root;
        }

        // ------------------------------------------------------------------ small pieces
        public static VisualElement RewardChip(string icon, string text, bool claimed = false)
        {
            var c = new VisualElement { pickingMode = PickingMode.Ignore }; c.AddToClassList("uc-reward"); if (claimed) c.AddToClassList("uc-reward--claimed");
            if (!string.IsNullOrEmpty(icon) && UiIcons.Has(icon)) c.Add(UiIcons.Create(icon, 16f, claimed ? Good : (Color?)null, claimed ? Good : Gold));
            c.Add(L(text, "uc-reward__text")); return c;
        }
        public static VisualElement Mark(bool done) { var m = new VisualElement { pickingMode = PickingMode.Ignore }; m.AddToClassList("uc-mark"); if (done) m.Add(UiIcons.Create("check", 14f, Good, Good)); SetClass(m, "uc-mark--done", done); return m; }
        public static VisualElement LockBadge(string reason = null) { var b = UiIcons.Create("lock", 18f, new Color(0.66f, 0.71f, 0.79f), Gold); if (reason != null) UiKit.Tip(b, () => reason); return b; }
        public static Label Pill(string text, string modifier = null) { var l = L(text, "uc-pill"); if (modifier != null) l.AddToClassList(modifier); return l; }

        // ------------------------------------------------------------------ item card (shop / collection / pet / generic)
        /// <summary>Card: optional art area on top, title, up to two detail lines, a price/status row and an optional action button.</summary>
        public sealed class ItemCard : VisualElement
        {
            public readonly VisualElement Art; public readonly UiIcon ArtIcon; public readonly Label Title, Line1, Line2, Price; public readonly VisualElement RarityRow; public readonly Button Btn; public readonly VisualElement LockOverlay;
            public int BoundIndex = -1;
            public ItemCard(float width, float artHeight, bool withButton, string buttonText = "View item")
            {
                focusable = false; AddToClassList("uc-card"); style.width = width;
                Art = new VisualElement { pickingMode = PickingMode.Ignore }; Art.AddToClassList("uc-card__art"); Art.style.height = artHeight; Add(Art);
                ArtIcon = UiIcons.Create("star", artHeight * 0.5f); ArtIcon.pickingMode = PickingMode.Ignore; ArtIcon.style.display = DisplayStyle.None; ArtIcon.AddToClassList("uc-card__arti"); Art.Add(ArtIcon);
                LockOverlay = new VisualElement { pickingMode = PickingMode.Ignore }; LockOverlay.AddToClassList("uc-card__lock"); LockOverlay.Add(UiIcons.Create("lock", artHeight * 0.4f, new Color(0.7f, 0.74f, 0.8f), Gold)); LockOverlay.style.display = DisplayStyle.None; Art.Add(LockOverlay);
                Title = L("", "uc-card__title"); Add(Title); RarityRow = RarityBadge(0, Color.white); RarityRow.style.display = DisplayStyle.None; Add(RarityRow);
                Line1 = L("", "uc-card__line"); Add(Line1); Line2 = L("", "uc-card__line"); Add(Line2);
                Price = L("", "uc-card__price"); Add(Price);
                if (withButton) { Btn = UiKit.MakeButton(buttonText, null); Btn.focusable = false; Btn.AddToClassList("uc-card__btn"); Add(Btn); }
            }
            public void ShowIcon(string icon, Color tint) { if (icon != null && UiIcons.Has(icon)) { ArtIcon.style.display = DisplayStyle.Flex; ArtIcon.SetColors(tint, tint); } else ArtIcon.style.display = DisplayStyle.None; }
            public void SetRarity(int tier, Color c, bool visible = true) { RarityRow.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None; if (visible) UiCards.SetRarity(RarityRow, tier, c); }
            public void SetLocked(bool locked) { LockOverlay.style.display = locked ? DisplayStyle.Flex : DisplayStyle.None; SetClass(this, "uc-card--locked", locked); }
        }

        // ------------------------------------------------------------------ virtualized card grid (rows of cards inside one ListView)
        /// <summary>
        /// A grid that scales to thousands of entries: a ListView whose rows each hold N card elements (N follows the available width). Only the visible rows exist as elements;
        /// cards are bound, never recreated, when the data changes. Selection, filters and scroll position survive Refresh().
        /// </summary>
        public sealed class CardGrid<T> : VisualElement
        {
            private readonly float cardW, cardH, gap; private readonly Func<VisualElement> make; private readonly Action<VisualElement, T, int> bind; private readonly Action<T> select;
            private readonly ListView list; private readonly List<int> rows = new List<int>(); private IReadOnlyList<T> items = new List<T>(); private int columns = 1;
            public CardGrid(float cardWidth, float cardHeight, Func<VisualElement> makeCard, Action<VisualElement, T, int> bindCard, Action<T> onSelect, float spacing = 8f)
            {
                cardW = cardWidth; cardH = cardHeight; gap = spacing; make = makeCard; bind = bindCard; select = onSelect;
                style.flexGrow = 1f; style.flexShrink = 1f;
                list = new ListView { fixedItemHeight = cardHeight + spacing, selectionType = SelectionType.None, virtualizationMethod = CollectionVirtualizationMethod.FixedHeight, showAlternatingRowBackgrounds = AlternatingRowBackground.None };
                list.AddToClassList("uc-grid"); list.horizontalScrollingEnabled = false; list.itemsSource = rows; list.makeItem = MakeRow; list.bindItem = BindRow; list.style.flexGrow = 1f; Add(list);
                list.RegisterCallback<GeometryChangedEvent>(e => { int c = Mathf.Max(1, Mathf.FloorToInt((e.newRect.width - 18f) / (cardW + gap))); if (c != columns) { columns = c; Rebuild(); } });
            }
            public int Columns { get { return columns; } }
            public ListView List { get { return list; } }
            public void SetItems(IReadOnlyList<T> source) { items = source; Rebuild(); }
            private void Rebuild()
            {
                rows.Clear(); int n = (items.Count + columns - 1) / columns; for (int i = 0; i < n; i++) rows.Add(i);
                list.Rebuild();
            }
            /// <summary>Re-binds visible cards (after a filter-neutral data change). Keeps scroll position.</summary>
            public void Refresh() { list.RefreshItems(); }
            private VisualElement MakeRow()
            {
                var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row; row.style.height = cardH + gap; row.style.flexShrink = 0f;
                for (int c = 0; c < columns; c++)
                {
                    VisualElement card = make(); card.style.marginRight = gap; card.style.flexShrink = 0f; row.Add(card);
                    card.RegisterCallback<ClickEvent>(e => { if (card.userData is int idx && idx >= 0 && idx < items.Count) select?.Invoke(items[idx]); });
                }
                return row;
            }
            private void BindRow(VisualElement row, int rowIndex)
            {
                for (int c = 0; c < row.childCount; c++)
                {
                    int idx = rowIndex * columns + c; VisualElement card = row[c];
                    if (idx >= items.Count) { card.style.display = DisplayStyle.None; card.userData = -1; continue; }
                    card.style.display = DisplayStyle.Flex; card.userData = idx; bind(card, items[idx], idx);
                }
            }
        }
    }
}
