using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>Everything one compact upgrade row shows. Pure data: the caller computes the numbers (before-and-after values come from the real rules).</summary>
    public struct UpgradeRowData
    {
        public string icon;
        public string name;
        public string rankText;        // "Rank 1 / 18"
        public string currentText;     // effect now, short ("15")
        public string nextText;        // effect after the next rank, short ("20"); ignored when maxed
        public string deltaText;       // effective improvement ("+5 enemies"); ignored when maxed
        public string costText;        // "375"
        public string tooltip;         // description and details (rich text allowed); shown on hover instead of a permanent description line
        public string blockedReason;   // why it cannot be bought (shown in the tooltip), may be null
        public bool maxed, affordable, locked;
        public Action onBuy;
    }

    /// <summary>
    /// Reusable compact upgrade row (arena upgrades now; skills, research, mining, manufacturing and crafting can reuse it).
    /// One horizontal line: icon | name and rank | current -> next with the improvement | cost and Buy (or MAX). Density classes change its height, not its content.
    /// </summary>
    public static class UiUpgradeRow
    {
        public static VisualElement Create(UpgradeRowData d)
        {
            var row = new VisualElement(); row.AddToClassList("upg-row"); row.style.flexShrink = 0f;
            if (d.maxed) row.AddToClassList("upg-row--maxed");
            else if (d.locked) row.AddToClassList("upg-row--locked");
            else if (d.affordable) row.AddToClassList("upg-row--affordable");

            VisualElement iconHolder = new VisualElement(); iconHolder.AddToClassList("upg-row__icon");
            if (UiIcons.Has(d.icon)) iconHolder.Add(UiIcons.Create(d.icon, 20f));
            row.Add(iconHolder);

            var id = new VisualElement(); id.AddToClassList("upg-row__id");
            id.Add(UiKit.MakeLabel(d.name, "upg-row__name"));
            id.Add(UiKit.MakeLabel(d.rankText, "upg-row__rank"));
            row.Add(id);

            var effect = new VisualElement(); effect.AddToClassList("upg-row__effect");
            if (d.maxed)
            {
                effect.Add(UiKit.MakeLabel(d.currentText, "upg-row__now"));
                effect.Add(UiKit.MakeLabel("Maximum rank", "upg-row__delta"));
            }
            else
            {
                var line = new VisualElement(); line.AddToClassList("upg-row__line");
                line.Add(UiKit.MakeLabel(d.currentText, "upg-row__now"));
                line.Add(UiKit.MakeLabel("\u2192", "upg-row__arrow"));
                line.Add(UiKit.MakeLabel(d.nextText, "upg-row__next"));
                effect.Add(line);
                effect.Add(UiKit.MakeLabel(d.deltaText, "upg-row__delta"));
            }
            row.Add(effect);

            var buy = new VisualElement(); buy.AddToClassList("upg-row__buy");
            if (d.maxed) buy.Add(UiKit.MakeLabel("MAX", "upg-row__max"));
            else
            {
                buy.Add(UiKit.MakeLabel(d.costText, "upg-row__cost", d.affordable ? "upg-row__cost--ok" : "upg-row__cost--no"));
                Button b = UiKit.MakeButton("Buy", d.onBuy, ButtonKind.Primary);
                b.AddToClassList("upg-row__button");
                b.SetEnabled(d.affordable && !d.locked);
                buy.Add(b);
            }
            row.Add(buy);

            string tip = d.tooltip;
            if (!string.IsNullOrEmpty(d.blockedReason)) tip = (string.IsNullOrEmpty(tip) ? "" : tip + "\n") + d.blockedReason;
            if (!string.IsNullOrEmpty(tip)) UiKit.Tip(row, () => tip);
            return row;
        }
    }
}
