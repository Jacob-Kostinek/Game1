using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>
    /// The Settings page (UI Toolkit). Presentation only. It has the four sections the game will need
    /// (Audio, Video, Controls, Gameplay). Only settings that do something are shown: Audio, Video and
    /// Gameplay currently say "coming later" because the game has nothing to configure there yet, and
    /// Controls lists the keyboard shortcuts as a read-only reference.
    /// To add a real setting later: create its control (Slider, Toggle, ...) and add it to the section with
    /// SettingsRow.Create, then store the value in a settings service (not in this view).
    /// </summary>
    [RequireComponent(typeof(PageHost))]
    [RequireComponent(typeof(NavigationController))]
    public class SettingsPageView : MonoBehaviour
    {
        [Tooltip("The id of this page in the Navigation Config.")]
        [SerializeField] private string pageId = "settings";

        private PageHost host;
        private NavigationController navigation;
        private VisualElement list;
        private VisualElement controlsBody;

        private void Awake()
        {
            host = GetComponent<PageHost>();
            navigation = GetComponent<NavigationController>();
        }

        private void OnEnable() => host.PageOpened += OnPageOpened;
        private void OnDisable() => host.PageOpened -= OnPageOpened;

        private void OnPageOpened(PageDefinition page, VisualElement content)
        {
            if (page.id != pageId) return;

            if (list == null)
            {
                list = content.Q("settings-list");
                BuildSections();
            }

            RebuildControls(); // shortcuts come from data and can change between sessions
        }

        private void BuildSections()
        {
            AddComingLater("Audio", "Volume options will appear here when the game has sound.");

            AddComingLater("Video", "Display options (resolution, window mode, interface scale) will appear here later.");

            list.Add(SettingsSection.Create("Controls", out controlsBody));

            AddComingLater("Gameplay", "Options such as automatic reload and automatic looting will appear here when those features are unlocked.");
        }

        private void AddComingLater(string title, string text)
        {
            list.Add(SettingsSection.Create(title, out VisualElement body));
            body.Add(SettingsRow.CreateNote(text));
        }

        private void RebuildControls()
        {
            controlsBody.Clear();

            controlsBody.Add(SettingsRow.CreateInfo("Move", "W A S D or arrow keys"));
            controlsBody.Add(SettingsRow.CreateInfo("Fire weapon", "Hold left mouse button"));
            controlsBody.Add(SettingsRow.CreateInfo("Collapse or expand the menu", "Tab"));
            controlsBody.Add(SettingsRow.CreateInfo("Close the open page", "Escape"));

            if (navigation.Config != null)
            {
                foreach (PageDefinition page in navigation.Config.pages)
                {
                    if (page.shortcut == Key.None && page.alternateShortcut == Key.None) continue;

                    string keys = page.alternateShortcut != Key.None && page.shortcut != Key.None
                        ? $"{page.shortcut} or {page.alternateShortcut}"
                        : (page.shortcut != Key.None ? page.shortcut : page.alternateShortcut).ToString();
                    controlsBody.Add(SettingsRow.CreateInfo($"Open {page.displayName}", keys));
                }
            }

            controlsBody.Add(SettingsRow.CreateNote("Changing these keys will be possible in a later update."));
        }
    }
}
