using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    public enum ButtonKind { Secondary, Primary, Danger, Ghost }

    /// <summary>
    /// The V3 component kit: small factories for the controls every page needs, so pages never re-implement styling.
    /// All visuals come from Theme.uss classes (colours, sizes and states live there, never here). Controls never take
    /// keyboard focus (so Space/Enter never trigger a button by accident while playing). Methods are named Make* to avoid
    /// clashing with the UI Toolkit type names.
    /// </summary>
    public static class UiKit
    {
        public static Button MakeButton(string text, Action onClick, ButtonKind kind = ButtonKind.Secondary, string icon = null)
        {
            var button = new Button { text = text, focusable = false };
            button.AddToClassList("button");
            switch (kind)
            {
                case ButtonKind.Primary: button.AddToClassList("button--primary"); break;
                case ButtonKind.Danger: button.AddToClassList("button--danger"); break;
                case ButtonKind.Ghost: button.AddToClassList("button--ghost"); break;
            }
            if (onClick != null) button.clicked += onClick;
            return button;
        }

        public static Button MakeIconButton(string icon, Action onClick, string tooltip = null)
        {
            var button = new Button { focusable = false };
            button.AddToClassList("button");
            button.AddToClassList("button--icon");
            button.Add(UiIcons.Create(icon, 20f));
            if (onClick != null) button.clicked += onClick;
            if (tooltip != null) Tip(button, () => tooltip);
            return button;
        }

        public static Button MakeChip(string text, Action onClick)
        {
            var chip = new Button { text = text, focusable = false };
            chip.AddToClassList("chip");
            if (onClick != null) chip.clicked += onClick;
            return chip;
        }

        public static Label MakeLabel(string text, params string[] classes)
        {
            var label = new Label(text);
            foreach (string c in classes) label.AddToClassList(c);
            return label;
        }

        public static VisualElement MakeCard(string title = null)
        {
            var card = new VisualElement();
            card.AddToClassList("card");
            if (!string.IsNullOrEmpty(title)) card.Add(MakeLabel(title, "card-title", "card-title--small"));
            return card;
        }

        public static VisualElement MakeSectionHeader(string title, string subtitle = null)
        {
            var header = new VisualElement();
            header.style.marginBottom = 6f;
            header.Add(MakeLabel(title, "section-title"));
            if (!string.IsNullOrEmpty(subtitle)) header.Add(MakeLabel(subtitle, "text", "text--small", "text--muted"));
            return header;
        }

        /// <summary>Shown instead of a list with nothing in it: says what is missing and what to do about it.</summary>
        public static VisualElement MakeEmptyState(string icon, string title, string text)
        {
            var root = new VisualElement();
            root.AddToClassList("empty-state");
            root.Add(UiIcons.Create(icon, 44f, new Color(0.66f, 0.71f, 0.79f), new Color(0.376f, 0.647f, 0.98f)));
            root.Add(MakeLabel(title, "empty-state__title"));
            if (!string.IsNullOrEmpty(text)) root.Add(MakeLabel(text, "empty-state__text"));
            return root;
        }

        /// <summary>A feature that exists but is not unlocked yet; says exactly why.</summary>
        public static VisualElement MakeLockedState(string title, string reason)
        {
            var root = new VisualElement();
            root.AddToClassList("locked-state");
            root.Add(UiIcons.Create("lock", 32f, new Color(0.66f, 0.71f, 0.79f), new Color(0.957f, 0.773f, 0.259f)));
            root.Add(MakeLabel(title, "empty-state__title"));
            root.Add(MakeLabel(reason, "empty-state__text"));
            return root;
        }

        public static VisualElement MakeKeyValue(string key, string value, out Label valueLabel)
        {
            var row = new VisualElement();
            row.AddToClassList("kv-row");
            row.Add(MakeLabel(key, "kv-row__key"));
            valueLabel = MakeLabel(value, "kv-row__value");
            row.Add(valueLabel);
            return row;
        }

        public static VisualElement MakeSearchField(string placeholder, Action<string> onChanged, out TextField field)
        {
            var wrap = new VisualElement();
            wrap.AddToClassList("search-field");
            wrap.Add(UiIcons.Create("search", 18f, new Color(0.66f, 0.71f, 0.79f), new Color(0.376f, 0.647f, 0.98f)));

            var input = new TextField { value = string.Empty };
            input.AddToClassList("search-field__input");
            UiTextFocus.Register(input);
            wrap.Add(input);

            var clear = new Button(() => input.value = string.Empty) { focusable = false };
            clear.AddToClassList("search-field__clear");
            clear.Add(UiIcons.Create("close", 14f, new Color(0.66f, 0.71f, 0.79f), new Color(0.66f, 0.71f, 0.79f)));
            clear.style.display = DisplayStyle.None;
            wrap.Add(clear);

            input.RegisterValueChangedCallback(e =>
            {
                clear.style.display = string.IsNullOrEmpty(e.newValue) ? DisplayStyle.None : DisplayStyle.Flex;
                onChanged?.Invoke(e.newValue);
            });
            Tip(wrap, () => placeholder);
            field = input;
            return wrap;
        }

        /// <summary>Registers a tooltip through the shared TooltipController (if the scene has one). Text may use rich text tags.</summary>
        public static void Tip(VisualElement element, Func<string> text)
        {
            TooltipController.Current?.Register(element, text);
        }

        /// <summary>Wraps a number in the tooltip colour for "better" (green) or "worse" (red) changes.</summary>
        public static string Tint(string text, DeltaKind kind)
        {
            switch (kind)
            {
                case DeltaKind.Better: return $"<color=#4ADE80>{text}</color>";
                case DeltaKind.Worse: return $"<color=#FB7B7B>{text}</color>";
                default: return text;
            }
        }
    }

    /// <summary>The reusable tab bar (Overview / Robots / ...). Pages add tabs by id and listen to Changed.</summary>
    public class UiTabs : VisualElement
    {
        private readonly Dictionary<string, Button> tabs = new Dictionary<string, Button>();
        private readonly List<string> order = new List<string>();

        public string Selected { get; private set; }
        public event Action<string> Changed;

        public UiTabs() => AddToClassList("tabs");

        public Button Add(string id, string label)
        {
            var tab = new Button { text = label, focusable = false };
            tab.AddToClassList("tab");
            tab.clicked += () => Select(id);
            tabs[id] = tab;
            order.Add(id);
            Add(tab);
            if (Selected == null) Select(id, false);
            return tab;
        }

        public void Select(string id, bool notify = true)
        {
            if (!tabs.ContainsKey(id) || Selected == id) return;
            Selected = id;
            foreach (KeyValuePair<string, Button> entry in tabs) entry.Value.EnableInClassList("tab--active", entry.Key == id);
            if (notify) Changed?.Invoke(id);
        }
    }

    /// <summary>Gold coin + amount. Uses UiFormat.Number so huge values stay readable.</summary>
    public class CurrencyDisplay : VisualElement
    {
        private readonly Label value = new Label("0");
        private double shown = double.NaN;

        public CurrencyDisplay(float iconSize = 20f)
        {
            AddToClassList("currency");
            Add(UiIcons.Create("coin", iconSize, new Color(0.957f, 0.773f, 0.259f), new Color(0.957f, 0.773f, 0.259f)));
            value.AddToClassList("currency__value");
            Add(value);
        }

        public void SetValue(double amount)
        {
            if (amount.Equals(shown)) return;
            shown = amount;
            value.text = UiFormat.Number(amount);
        }
    }

    /// <summary>
    /// A reusable upgrade card (character training now; skills, talents and research later). It only displays what its page
    /// tells it and raises Buy; costs, rules and effects stay in the gameplay code. Distinct from equipment (it says what it changes).
    /// </summary>
    public class UpgradeCard : VisualElement
    {
        private readonly Label nameLabel, levelLabel, currentLabel, nextLabel, reasonLabel;
        private readonly Button buyButton;
        private readonly CurrencyDisplay cost = new CurrencyDisplay(16f);

        public event Action Buy;

        public UpgradeCard(string name, string description)
        {
            AddToClassList("card");
            AddToClassList("upgrade-card");

            var head = new VisualElement();
            head.AddToClassList("upgrade-card__head");
            nameLabel = UiKit.MakeLabel(name, "upgrade-card__name");
            levelLabel = UiKit.MakeLabel(string.Empty, "upgrade-card__level");
            head.Add(nameLabel);
            head.Add(levelLabel);
            Add(head);

            var body = new VisualElement();
            body.AddToClassList("upgrade-card__body");
            if (!string.IsNullOrEmpty(description)) body.Add(UiKit.MakeLabel(description, "text", "text--small", "text--muted"));
            currentLabel = UiKit.MakeLabel(string.Empty, "text", "text--small");
            nextLabel = UiKit.MakeLabel(string.Empty, "text", "text--small");
            body.Add(currentLabel);
            body.Add(nextLabel);
            Add(body);

            var foot = new VisualElement();
            foot.AddToClassList("upgrade-card__foot");
            reasonLabel = UiKit.MakeLabel(string.Empty, "upgrade-card__reason");
            foot.Add(reasonLabel);
            var right = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, flexShrink = 0 } };
            cost.style.marginRight = 10f;
            right.Add(cost);
            buyButton = UiKit.MakeButton("Upgrade", () => Buy?.Invoke(), ButtonKind.Primary);
            right.Add(buyButton);
            foot.Add(right);
            Add(foot);
        }

        public VisualElement BuyButton => buyButton;

        /// <param name="current">What the upgrade gives now (rich text allowed).</param>
        /// <param name="next">What the next level adds, or null when maxed.</param>
        public void Set(string level, string current, string next, double? costValue, bool affordable, bool maxed, string reason)
        {
            SetText(levelLabel, level);
            SetText(currentLabel, current);
            SetText(nextLabel, next ?? string.Empty);
            nextLabel.style.display = string.IsNullOrEmpty(next) ? DisplayStyle.None : DisplayStyle.Flex;
            EnableInClassList("upgrade-card--maxed", maxed);

            cost.style.display = costValue.HasValue && !maxed ? DisplayStyle.Flex : DisplayStyle.None;
            if (costValue.HasValue) cost.SetValue(costValue.Value);

            buyButton.text = maxed ? "Maxed" : "Upgrade";
            buyButton.SetEnabled(!maxed && affordable);
            SetText(reasonLabel, reason ?? string.Empty);
        }

        private static void SetText(Label label, string text)
        {
            label.enableRichText = true;
            if (label.text != text) label.text = text;
        }
    }
}
