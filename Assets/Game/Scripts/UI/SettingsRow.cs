using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// Reusable building blocks for the Settings page. A row is "label + optional description on the left,
    /// a control on the right". Real controls (slider, toggle, dropdown) are passed in as the control, so a
    /// new setting is added by creating its control and calling Create. Presentation only.
    /// </summary>
    public static class SettingsRow
    {
        /// <summary>A row with any control on the right (Slider, Toggle, DropdownField, Button, ...).</summary>
        public static VisualElement Create(string label, string description, VisualElement control)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-row");

            var text = new VisualElement();
            text.AddToClassList("settings-row__text");

            var title = new Label(label);
            title.AddToClassList("settings-row__label");
            text.Add(title);

            if (!string.IsNullOrEmpty(description))
            {
                var details = new Label(description);
                details.AddToClassList("settings-row__description");
                text.Add(details);
            }

            row.Add(text);
            if (control != null)
            {
                control.AddToClassList("settings-row__control");
                row.Add(control);
            }
            return row;
        }

        /// <summary>A read-only row that shows a value (for example a keyboard shortcut).</summary>
        public static VisualElement CreateInfo(string label, string value, string description = null)
        {
            var valueLabel = new Label(value);
            valueLabel.AddToClassList("settings-row__value");
            return Create(label, description, valueLabel);
        }

        /// <summary>A muted note line, used for "coming later" sections.</summary>
        public static VisualElement CreateNote(string text)
        {
            var note = new Label(text);
            note.AddToClassList("settings-note");
            return note;
        }
    }

    /// <summary>A titled group of settings rows.</summary>
    public static class SettingsSection
    {
        public static VisualElement Create(string title, out VisualElement body)
        {
            var section = new VisualElement();
            section.AddToClassList("card");
            section.AddToClassList("settings-section");

            var heading = new Label(title);
            heading.AddToClassList("section-title");
            section.Add(heading);

            body = new VisualElement();
            section.Add(body);
            return section;
        }
    }
}
