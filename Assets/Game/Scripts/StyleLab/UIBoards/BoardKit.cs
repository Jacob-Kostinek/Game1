#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using InfinityForge.Utilities;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.StyleLab.UIBoards
{
    /// <summary>Small builders for the comparison widgets. Everything is styled from a BoardTheme (no USS assets).</summary>
    public class BoardKit
    {
        public readonly BoardTheme t;
        public BoardKit(BoardTheme theme) { t = theme; }
        private BoardPalette P { get { return t.pal; } }

        // ---------------------------------------------------------------- basics
        public Label Text(string s, TextRole role, Color? color = null)
        {
            Label l = new Label(s);
            t.ApplyText(l, role, color);
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }

        public VisualElement Row(float gap = 8f)
        {
            VisualElement r = new VisualElement();
            r.style.flexDirection = FlexDirection.Row;
            r.style.alignItems = Align.Center;
            r.style.flexShrink = 0;
            return r;
        }

        public VisualElement Col()
        {
            VisualElement c = new VisualElement();
            c.style.flexDirection = FlexDirection.Column;
            return c;
        }

        public static void Pad(VisualElement e, float all) { e.style.paddingLeft = e.style.paddingRight = e.style.paddingTop = e.style.paddingBottom = all; }
        public static void Margin(VisualElement e, float l, float t, float r, float b) { e.style.marginLeft = l; e.style.marginTop = t; e.style.marginRight = r; e.style.marginBottom = b; }
        public static void Border(VisualElement e, float w, Color c, float radius)
        {
            e.style.borderLeftWidth = e.style.borderRightWidth = e.style.borderTopWidth = e.style.borderBottomWidth = w;
            e.style.borderLeftColor = e.style.borderRightColor = e.style.borderTopColor = e.style.borderBottomColor = c;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        public VisualElement Panel(float pad = 12f, bool raised = false)
        {
            VisualElement p = new VisualElement();
            p.style.backgroundColor = raised ? P.panelRaised : P.panel;
            Border(p, 1, P.border, 6);
            Pad(p, pad);
            return p;
        }

        public VisualElement Gap(float h) { VisualElement g = new VisualElement(); g.style.height = h; g.style.width = h; g.style.flexShrink = 0; return g; }

        public VisualElement Section(string title, string subtitle = null)
        {
            VisualElement s = Panel(14f);
            Margin(s, 0, 0, 0, 12);
            s.Add(Text(title, TextRole.Heading));
            if (subtitle != null) { Label sub = Text(subtitle, TextRole.Small); sub.style.marginTop = 2; s.Add(sub); }
            s.Add(Gap(8));
            return s;
        }

        public Label LabelCaps(string s)
        {
            Label l = Text(s.ToUpperInvariant(), TextRole.Small, P.textSecondary);
            l.style.letterSpacing = 1.5f;
            return l;
        }

        // ---------------------------------------------------------------- icons
        public VisualElement Icon(string name, float size = 24f, Color? main = null, Color? accent = null)
        {
            return IconLibrary.Create(name, t.icons, size, main ?? P.text, accent ?? P.accentText);
        }

        // ---------------------------------------------------------------- buttons
        public enum BtnState { Default, Hover, Selected, Disabled }

        /// <summary>Button. Static state (for the state matrix) or live hover when state == Default and live == true.</summary>
        public VisualElement Button(string label, string icon, BtnState state, bool live = true, Action onClick = null)
        {
            VisualElement b = new VisualElement();
            b.style.flexDirection = FlexDirection.Row;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            b.style.minHeight = 36;
            b.style.paddingLeft = b.style.paddingRight = 14;
            b.style.flexShrink = 0;
            Color fill = P.buttonFill, text = P.buttonText, border = P.buttonFill;
            switch (state)
            {
                case BtnState.Hover: fill = P.buttonHover; border = P.buttonHover; break;
                case BtnState.Selected: fill = P.selectedFill; text = P.text; border = P.accentText; break;
                case BtnState.Disabled: fill = P.disabledFill; text = P.textDisabled; border = P.border; break;
            }
            b.style.backgroundColor = fill;
            Border(b, state == BtnState.Selected ? 2 : 1, border, 4);
            if (icon != null) { VisualElement ic = Icon(icon, 18, text, text); ic.style.marginRight = 6; b.Add(ic); }
            Label l = Text(label, TextRole.BodyBold, text);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.Add(l);
            if (state == BtnState.Selected)
            {   // selected is not colour-only: a check mark + thicker border
                VisualElement ck = Icon("check", 16, text, text); ck.style.marginLeft = 6; b.Add(ck);
            }
            if (live && state == BtnState.Default)
            {
                b.RegisterCallback<PointerEnterEvent>(_ => { b.style.backgroundColor = P.buttonHover; });
                b.RegisterCallback<PointerLeaveEvent>(_ => { b.style.backgroundColor = P.buttonFill; });
                if (onClick != null) b.RegisterCallback<PointerDownEvent>(_ => onClick());
            }
            return b;
        }

        /// <summary>Secondary (outlined) button used for sort controls and tabs.</summary>
        public VisualElement Chip(string label, bool selected, string icon = null)
        {
            VisualElement c = new VisualElement();
            c.style.flexDirection = FlexDirection.Row;
            c.style.alignItems = Align.Center;
            c.style.paddingLeft = c.style.paddingRight = 10;
            c.style.minHeight = 30;
            c.style.flexShrink = 0;
            c.style.backgroundColor = selected ? P.selectedFill : P.panelRaised;
            Border(c, selected ? 2 : 1, selected ? P.accentText : P.border, 15);
            if (icon != null) { VisualElement ic = Icon(icon, 14, P.text, P.accentText); ic.style.marginRight = 5; c.Add(ic); }
            c.Add(Text(label, TextRole.Small, selected ? P.text : P.textSecondary));
            c.RegisterCallback<PointerEnterEvent>(_ => { if (!selected) c.style.backgroundColor = P.hoverFill; });
            c.RegisterCallback<PointerLeaveEvent>(_ => { if (!selected) c.style.backgroundColor = P.panelRaised; });
            return c;
        }

        // ---------------------------------------------------------------- bars
        public VisualElement ProgressBar(float value01, string label, Color? fillColor = null, float height = 16f)
        {
            VisualElement track = new VisualElement();
            track.style.height = height;
            track.style.backgroundColor = P.trackBack;
            Border(track, 1, P.border, 3);
            track.style.flexGrow = 1;
            VisualElement fill = new VisualElement();
            fill.style.width = Length.Percent(Mathf.Clamp01(value01) * 100f);
            fill.style.height = Length.Percent(100);
            fill.style.backgroundColor = fillColor ?? P.accent;
            fill.style.borderTopLeftRadius = fill.style.borderBottomLeftRadius = 2;
            track.Add(fill);
            if (!string.IsNullOrEmpty(label))
            {
                Label l = Text(label, TextRole.Small, P.text);
                l.style.position = Position.Absolute;
                l.style.left = 0; l.style.right = 0; l.style.top = -2;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.fontSize = Mathf.Min(13, height - 1);
                track.Add(l);
            }
            return track;
        }

        public ScrollView Scroll(float maxHeight = -1f)
        {
            ScrollView sv = new ScrollView(ScrollViewMode.Vertical);
            sv.style.flexGrow = 1;
            if (maxHeight > 0) sv.style.maxHeight = maxHeight;
            StyleScroll(sv);
            return sv;
        }

        public void StyleScroll(ScrollView sv)
        {
            sv.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
            Scroller sc = sv.verticalScroller;
            sc.style.width = 14;
            sc.style.backgroundColor = P.trackBack;
            sc.style.borderLeftWidth = 1; sc.style.borderLeftColor = P.border;
            VisualElement slider = sc.slider;
            slider.style.backgroundColor = P.trackBack;
            slider.style.borderLeftWidth = slider.style.borderRightWidth = slider.style.borderTopWidth = slider.style.borderBottomWidth = 0;
            VisualElement drag = sc.slider.Q(className: "unity-base-slider__dragger");
            if (drag != null)
            {
                drag.style.backgroundColor = P.scrollThumb;
                drag.style.minHeight = 30;
                drag.style.borderTopLeftRadius = drag.style.borderTopRightRadius = drag.style.borderBottomLeftRadius = drag.style.borderBottomRightRadius = 3;
            }
            VisualElement lo = sc.lowButton, hi = sc.highButton;
            if (lo != null) lo.style.display = DisplayStyle.None;
            if (hi != null) hi.style.display = DisplayStyle.None;
        }

        // ---------------------------------------------------------------- tooltip (live: follows hover)
        public void AttachTooltip(VisualElement target, VisualElement root, string title, string[] lines)
        {
            VisualElement tip = null;
            target.RegisterCallback<PointerEnterEvent>(e =>
            {
                tip = Panel(10, true);
                tip.style.position = Position.Absolute;
                tip.style.maxWidth = 280;
                Border(tip, 1, P.borderStrong, 4);
                tip.Add(Text(title, TextRole.BodyBold));
                foreach (string ln in lines) tip.Add(Text(ln, TextRole.Small, P.text));
                root.Add(tip);
                tip.pickingMode = PickingMode.Ignore;
                Vector2 lp = root.WorldToLocal(e.position);
                tip.style.left = lp.x + 14; tip.style.top = lp.y + 14;
            });
            target.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (tip == null) return;
                Vector2 lp = root.WorldToLocal(e.position);
                float x = lp.x + 14, y = lp.y + 14;
                float w = root.resolvedStyle.width, h = root.resolvedStyle.height;
                if (x + 290 > w) x = lp.x - 290;
                if (y + 120 > h) y = lp.y - 120;
                tip.style.left = Mathf.Max(0, x); tip.style.top = Mathf.Max(0, y);
            });
            target.RegisterCallback<PointerLeaveEvent>(_ => { if (tip != null) { tip.RemoveFromHierarchy(); tip = null; } });
        }

        // ---------------------------------------------------------------- numbers / comparison
        public Label Money(double v, TextRole role = TextRole.Number)
        {
            Label l = Text(NumberFormatter.Format(v), role, P.currency);
            return l;
        }

        public VisualElement Currency(double v, TextRole role = TextRole.Number)
        {
            VisualElement r = Row();
            VisualElement c = Icon("coin", role == TextRole.NumberBig ? 26 : 18, P.currency, P.currency);
            c.style.marginRight = 5;
            r.Add(c);
            r.Add(Money(v, role));
            return r;
        }

        public enum Delta { Better, Worse, Same }

        /// <summary>Comparison value: colour + sign/arrow glyph so it is not colour-only.</summary>
        public Label Compare(string value, Delta d)
        {
            string prefix = d == Delta.Better ? "^ " : d == Delta.Worse ? "v " : "= ";
            Color c = d == Delta.Better ? P.positive : d == Delta.Worse ? P.negative : P.neutral;
            return Text(prefix + value, TextRole.Number, c);
        }

        // ---------------------------------------------------------------- rarity
        public static readonly string[] RarityLetters = { "C", "U", "R", "E", "L", "M", "D" };

        /// <summary>Rarity name text: uses palette text-adjusted tint + letter chip + pips (rarity never colour-only).</summary>
        public VisualElement RarityTag(int rarity, string overrideText = null, bool useRawColor = false)
        {
            Color col = useRawColor ? LabLoot.Colors[rarity] : P.RarityText(rarity);
            VisualElement r = Row();
            VisualElement chip = new VisualElement();
            chip.style.width = 22; chip.style.height = 22;
            chip.style.backgroundColor = LabLoot.Colors[rarity];
            Border(chip, 1, P.borderStrong, rarity >= 4 ? 11 : rarity >= 2 ? 4 : 2);   // shape cue: square -> rounded -> round
            chip.style.alignItems = Align.Center; chip.style.justifyContent = Justify.Center;
            chip.style.marginRight = 6;
            Label letter = Text(RarityLetters[rarity], TextRole.Small, Color.black);
            letter.style.fontSize = 13; letter.style.unityFontStyleAndWeight = FontStyle.Bold;
            chip.Add(letter);
            r.Add(chip);
            Label name = Text(overrideText ?? LabLoot.Names[rarity], TextRole.BodyBold, col);
            r.Add(name);
            VisualElement pips = Row(); pips.style.marginLeft = 6;
            for (int i = 0; i <= rarity; i++)
            {
                VisualElement pip = new VisualElement();
                pip.style.width = 5; pip.style.height = 5; pip.style.marginRight = 2;
                pip.style.backgroundColor = col;
                pip.style.borderTopLeftRadius = pip.style.borderTopRightRadius = pip.style.borderBottomLeftRadius = pip.style.borderBottomRightRadius = 3;
                pips.Add(pip);
            }
            r.Add(pips);
            return r;
        }

        /// <summary>Card shell with a rarity-coloured left stripe + optional selected indicator.</summary>
        public VisualElement Card(int rarity, bool selected)
        {
            VisualElement c = new VisualElement();
            c.style.backgroundColor = selected ? P.selectedFill : P.panelRaised;
            Border(c, selected ? 2 : 1, selected ? P.accentText : P.border, 5);
            c.style.borderLeftWidth = 5;
            c.style.borderLeftColor = LabLoot.Colors[rarity];
            Pad(c, 10);
            c.style.marginBottom = 6;
            c.style.flexShrink = 0;
            c.RegisterCallback<PointerEnterEvent>(_ => { if (!selected) c.style.backgroundColor = P.hoverFill; });
            c.RegisterCallback<PointerLeaveEvent>(_ => { if (!selected) c.style.backgroundColor = P.panelRaised; });
            return c;
        }

        public VisualElement StatRow(string name, string value, Delta d, bool showDelta = true)
        {
            VisualElement r = Row();
            r.style.justifyContent = Justify.SpaceBetween;
            r.style.minHeight = 22;
            Label n = Text(name, TextRole.Small, P.textSecondary); n.style.flexGrow = 1;
            r.Add(n);
            r.Add(showDelta ? (VisualElement)Compare(value, d) : Text(value, TextRole.Number));
            return r;
        }

        public VisualElement Divider() { VisualElement d = new VisualElement(); d.style.height = 1; d.style.backgroundColor = P.border; Margin(d, 0, 6, 0, 6); return d; }

        public VisualElement NavBar(string[] icons, string[] labels, int selected)
        {
            VisualElement bar = Col();
            bar.style.backgroundColor = P.panel;
            Border(bar, 1, P.border, 6);
            bar.style.paddingTop = bar.style.paddingBottom = 6;
            bar.style.width = 150; bar.style.flexShrink = 0;
            for (int i = 0; i < icons.Length; i++)
            {
                bool sel = i == selected;
                VisualElement item = Row();
                item.style.height = 38;
                item.style.paddingLeft = 10;
                item.style.backgroundColor = sel ? P.selectedFill : new Color(0, 0, 0, 0);
                item.style.borderLeftWidth = 4;
                item.style.borderLeftColor = sel ? P.accentText : new Color(0, 0, 0, 0);
                VisualElement ic = Icon(icons[i], 20, sel ? P.text : P.textSecondary, P.accentText);
                ic.style.marginRight = 8;
                item.Add(ic);
                item.Add(Text(labels[i], TextRole.Body, sel ? P.text : P.textSecondary));
                item.RegisterCallback<PointerEnterEvent>(_ => { if (!sel) item.style.backgroundColor = P.hoverFill; });
                item.RegisterCallback<PointerLeaveEvent>(_ => { if (!sel) item.style.backgroundColor = new Color(0, 0, 0, 0); });
                bar.Add(item);
            }
            return bar;
        }
    }
}
#endif
