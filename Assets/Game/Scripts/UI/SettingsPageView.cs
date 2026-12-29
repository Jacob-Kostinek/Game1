using System;
using System.Collections.Generic;
using InfinityForge.Presentation;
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
    /// Visual and accessibility options (V2.6) are real: they edit VisualPreferences (its own file, never the character save) and take
    /// effect immediately; changes are written to the file shortly after the last edit and when the page is closed.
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
        private UiTabs tabs;
        private readonly Dictionary<string, VisualElement> bodies = new Dictionary<string, VisualElement>();
        private IVisualElementScheduledItem pendingSave;
        private bool dirty;

        private void Awake()
        {
            host = GetComponent<PageHost>();
            navigation = GetComponent<NavigationController>();
        }

        private void OnEnable() => host.PageOpened += OnPageOpened;
        private void OnDisable()
        {
            host.PageOpened -= OnPageOpened;
            FlushSave();
        }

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

        private VisualElement AddTab(string id, string label)
        {
            tabs.Add(id, label);
            var body = new VisualElement();
            body.style.display = id == tabs.Selected ? DisplayStyle.Flex : DisplayStyle.None;
            bodies[id] = body;
            list.Add(body);
            return body;
        }

        private void BuildSections()
        {
            // V3: one tab per group, so every group fits on screen without long scrolling. Only settings that do something are listed.
            tabs = new UiTabs();
            list.Add(tabs);
            tabs.Changed += id => { foreach (var entry in bodies) entry.Value.style.display = entry.Key == id ? DisplayStyle.Flex : DisplayStyle.None; };

            AddTab("graphics", "Graphics");
            AddTab("effects", "Visual Effects");
            AddTab("combat", "Combat Presentation");
            AddTab("camera", "Camera");
            AddTab("access", "Accessibility");
            VisualElement controlsTab = AddTab("controls", "Controls");
            VisualElement saveTab = AddTab("save", "Save Management");

            BuildVisualSections();

            controlsTab.Add(SettingsSection.Create("Controls", out controlsBody));

            saveTab.Add(SettingsSection.Create("Save Management", out VisualElement saveBody));
            saveBody.Add(SettingsRow.CreateNote("Your progress is saved automatically. Manual saving, reloading and backups are on the Save Management page."));
            Button openSave = UiKit.MakeButton("Open Save Management", () =>
            {
                PageDefinition page = navigation.Config.Find("save");
                if (page != null) navigation.TryOpen(page);
            }, ButtonKind.Primary);
            openSave.style.alignSelf = Align.FlexStart;
            openSave.style.marginTop = 8f;
            saveBody.Add(openSave);
        }

        // ------------------------------------------------------------------ visual and accessibility settings (V2.6)

        private static VisualPreferences Prefs { get { return VisualPreferencesStore.Current; } }

        private void BuildVisualSections()
        {
            foreach (string id in new[] { "graphics", "effects", "combat", "camera", "access" }) bodies[id].Clear();

            bodies["graphics"].Add(SettingsSection.Create("Graphics", out VisualElement graphics));
            AddPercent(graphics, "Particle density", "How many particles effects use. Lower this if the game runs slowly in big fights.", () => Prefs.particleDensity, v => Prefs.particleDensity = v);
            graphics.Add(SettingsRow.CreateNote("Resolution, window mode and interface scale will appear here later."));

            bodies["effects"].Add(SettingsSection.Create("Visual Effects", out VisualElement fx));
            AddPercent(fx, "Muzzle flash intensity", "Brightness and size of the flash at the gun.", () => Prefs.muzzleFlashIntensity, v => Prefs.muzzleFlashIntensity = v);
            AddPercent(fx, "Projectile trail visibility", "How visible the short trail behind each bullet is. 0 hides trails.", () => Prefs.projectileTrailVisibility, v => Prefs.projectileTrailVisibility = v);
            AddPercent(fx, "Impact effect intensity", "Sparks and dust where bullets hit enemies, obstacles and the ground.", () => Prefs.impactIntensity, v => Prefs.impactIntensity = v);
            AddPercent(fx, "Enemy death effect intensity", "The burst when an enemy dies.", () => Prefs.deathEffectIntensity, v => Prefs.deathEffectIntensity = v);
            AddPercent(fx, "Loot effect intensity", "Beams, rings, crystals and sparks on dropped loot. 0 leaves only the plain item.", () => Prefs.lootEffectIntensity, v => Prefs.lootEffectIntensity = v);

            bodies["combat"].Add(SettingsSection.Create("Combat Presentation", out VisualElement combat));
            var modes = new List<string> { "All damage numbers", "Combined damage numbers", "Critical hits only", "Minimal damage numbers", "Disabled" };
            var dropdown = new DropdownField(modes, (int)Prefs.damageNumberMode);
            dropdown.RegisterValueChangedCallback(_ => { Prefs.damageNumberMode = (DamageNumberMode)dropdown.index; Changed(); });
            combat.Add(SettingsRow.Create("Damage numbers", "All: every hit. Combined: rapid hits on one enemy are added together. Critical only: the game has no critical hits yet, so nothing shows. Minimal: a few small numbers.", dropdown));
            AddPercent(combat, "Damage number size", "Text size (50% to 200%).", () => Prefs.damageNumberSize, v => Prefs.damageNumberSize = v, 0.5f, 2f);
            AddPercent(combat, "Damage number opacity", "20% to 100%.", () => Prefs.damageNumberOpacity, v => Prefs.damageNumberOpacity = v, 0.2f, 1f);
            AddPercent(combat, "Screen shake intensity", "Small camera shake from shooting and big events. 0 turns it off.", () => Prefs.screenShake, v => Prefs.screenShake = v);

            bodies["camera"].Add(SettingsSection.Create("Camera", out VisualElement camera));
            AddPercent(camera, "Default zoom", "Camera distance. 100% is the standard view (75% closer, 150% farther).", () => Prefs.cameraDefaultZoom, v => Prefs.cameraDefaultZoom = v, VisualPreferences.ZoomMin, VisualPreferences.ZoomMax);
            AddToggle(camera, "Mouse wheel zoom", "Zoom with the mouse wheel during combat.", () => Prefs.mouseWheelZoom, v => Prefs.mouseWheelZoom = v);
            AddToggle(camera, "Show player ground indicator", "The ring on the ground around the player.", () => Prefs.groundRingVisible, v => Prefs.groundRingVisible = v);
            AddPercent(camera, "Ground indicator opacity", "How solid the ring is.", () => Prefs.groundRingOpacity, v => Prefs.groundRingOpacity = v);
            var size = new Slider(VisualPreferences.RingSizeMin, VisualPreferences.RingSizeMax) { value = Prefs.groundRingSize, showInputField = true };
            size.RegisterValueChangedCallback(e => { Prefs.groundRingSize = e.newValue; Changed(); });
            camera.Add(SettingsRow.Create("Ground indicator size", "Diameter in metres (default 2.4).", size));

            bodies["access"].Add(SettingsSection.Create("Accessibility", out VisualElement access));
            AddToggle(access, "Reduced flashes", "Dimmer, rarer muzzle flashes; no hit flashes or pulsing loot glow.", () => Prefs.reducedFlashes, v => Prefs.reducedFlashes = v);
            AddToggle(access, "Reduced motion", "No screen shake; damage numbers do not drift; loot crystals and rings stay still.", () => Prefs.reducedMotion, v => Prefs.reducedMotion = v);
            var reset = new Button(() => { VisualPreferencesStore.ResetToDefaults(); BuildVisualSections(); }) { text = "Reset visual settings to defaults" };
            reset.AddToClassList("settings-reset");
            access.Add(reset);
            access.Add(SettingsRow.CreateNote("Visual settings are stored in their own file and never touch your character save."));
        }

        private void AddPercent(VisualElement body, string label, string description, Func<float> get, Action<float> set, float min = 0f, float max = 1f)
        {
            var slider = new SliderInt(Mathf.RoundToInt(min * 100f), Mathf.RoundToInt(max * 100f)) { value = Mathf.RoundToInt(get() * 100f), showInputField = true };
            slider.RegisterValueChangedCallback(e => { set(e.newValue / 100f); Changed(); });
            body.Add(SettingsRow.Create(label + " (%)", description, slider));
        }

        private void AddToggle(VisualElement body, string label, string description, Func<bool> get, Action<bool> set)
        {
            var toggle = new Toggle { value = get() };
            toggle.RegisterValueChangedCallback(e => { set(e.newValue); Changed(); });
            body.Add(SettingsRow.Create(label, description, toggle));
        }

        /// <summary>A value changed: apply it live right away and write the file shortly after the last edit.</summary>
        private void Changed()
        {
            dirty = true;
            VisualPreferencesStore.NotifyChanged();
            if (pendingSave == null) pendingSave = list.schedule.Execute(FlushSave);
            pendingSave.ExecuteLater(600);
        }

        private void FlushSave()
        {
            if (!dirty) return;
            dirty = false;
            VisualPreferencesStore.Save();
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
                foreach (PageDefinition page in navigation.Config.EffectivePages)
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
