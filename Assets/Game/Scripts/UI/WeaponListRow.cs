using UnityEngine;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// One weapon row for a list (inventory now; marketplace and robot assignment later). Presentation only.
    /// The caller supplies the texts and the rarity color, and registers click and tooltip handlers.
    /// </summary>
    public static class WeaponListRow
    {
        public static VisualElement Create(string name, string subtitle, string qualityText, Color rarityColor, bool selected)
        {
            var row = new VisualElement { focusable = false };
            row.AddToClassList("weapon-row");
            if (selected) row.AddToClassList("weapon-row--selected");
            row.style.borderLeftColor = rarityColor;

            var info = new VisualElement { pickingMode = PickingMode.Ignore };
            info.AddToClassList("weapon-row__info");

            var nameLabel = new Label(name) { pickingMode = PickingMode.Ignore };
            nameLabel.AddToClassList("weapon-row__name");
            nameLabel.style.color = rarityColor;

            var subtitleLabel = new Label(subtitle) { pickingMode = PickingMode.Ignore };
            subtitleLabel.AddToClassList("weapon-row__subtitle");

            info.Add(nameLabel);
            info.Add(subtitleLabel);

            var quality = new Label(qualityText) { pickingMode = PickingMode.Ignore };
            quality.AddToClassList("weapon-row__quality");

            row.Add(info);
            row.Add(quality);
            return row;
        }
    }
}
