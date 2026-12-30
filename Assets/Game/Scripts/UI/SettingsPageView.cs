using System;
using System.Collections.Generic;
using InfinityForge.Audio;
using InfinityForge.Maps;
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
            FlushAudioSave();
            FlushMapSave();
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

            AddTab("interface", "Interface");
            AddTab("graphics", "Graphics");
            AddTab("effects", "Visual Effects");
            AddTab("combat", "Combat Presentation");
            AddTab("camera", "Camera");
            AddTab("audio", "Audio");
            AddTab("map", "Minimap");
            AddTab("access", "Accessibility");
            VisualElement controlsTab = AddTab("controls", "Controls");
            VisualElement saveTab = AddTab("save", "Save Management");

            BuildInterfaceSection();
            BuildVisualSections();
            BuildAudioSection();
            BuildMapSection();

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

        // ------------------------------------------------------------------ interface scale and density (UI density phase)

        private void BuildInterfaceSection()
        {
            bodies["interface"].Clear();
            bodies["interface"].Add(SettingsSection.Create("Interface", out VisualElement ui));
            UiPreferences p = UiPreferencesStore.Current;

            var scaleNames = new List<string>();
            foreach (int option in UiPreferences.ScaleOptions) scaleNames.Add(option + "%");
            var scale = new DropdownField(scaleNames, Mathf.Max(0, Array.IndexOf(UiPreferences.ScaleOptions, p.scalePercent)));
            scale.RegisterValueChangedCallback(_ => UiPreferencesStore.Set(UiPreferences.ScaleOptions[Mathf.Clamp(scale.index, 0, UiPreferences.ScaleOptions.Length - 1)], UiPreferencesStore.Current.Density));
            ui.Add(SettingsRow.Create("Interface scale", "The size of everything in the interface (menus, HUD and tooltips). 100% is the standard size. The change applies immediately.", scale));

            var density = new DropdownField(new List<string> { "Compact", "Standard", "Comfortable" }, (int)p.Density);
            density.RegisterValueChangedCallback(_ => UiPreferencesStore.Set(UiPreferencesStore.Current.scalePercent, (UiDensity)Mathf.Clamp(density.index, 0, 2)));
            ui.Add(SettingsRow.Create("Interface density", "How much space pages use: Compact fits the most information, Comfortable has the most room. Density changes spacing and row heights, not only text size. The change applies immediately.", density));

            var reset = new Button(() => { UiPreferencesStore.ResetToDefaults(); BuildInterfaceSection(); }) { text = "Reset interface settings to defaults (100%, Compact)" };
            reset.AddToClassList("settings-reset");
            ui.Add(reset);
            ui.Add(SettingsRow.CreateNote("Interface settings are stored in their own file and never touch your character save."));
        }

        // ------------------------------------------------------------------ visual and accessibility settings (V2.6)

        private static VisualPreferences Prefs { get { return VisualPreferencesStore.Current; } }

        private void BuildVisualSections()
        {
            foreach (string id in new[] { "graphics", "effects", "combat", "camera", "access" }) bodies[id].Clear();

            bodies["graphics"].Add(SettingsSection.Create("Graphics", out VisualElement graphics));
            AddPercent(graphics, "Particle density", "How many particles effects use. Lower this if the game runs slowly in big fights.", () => Prefs.particleDensity, v => Prefs.particleDensity = v);
            graphics.Add(SettingsRow.CreateNote("Interface scale and density are in the Interface tab. Resolution and window mode will appear here later."));

            bodies["effects"].Add(SettingsSection.Create("Visual Effects", out VisualElement fx));
            AddPercent(fx, "Muzzle flash intensity", "Brightness and size of the flash at the gun.", () => Prefs.muzzleFlashIntensity, v => Prefs.muzzleFlashIntensity = v);
            AddPercent(fx, "Projectile trail visibility", "How visible the short trail behind each bullet is. 0 hides trails.", () => Prefs.projectileTrailVisibility, v => Prefs.projectileTrailVisibility = v);
            AddPercent(fx, "Impact effect intensity", "Sparks and dust where bullets hit enemies, obstacles and the ground.", () => Prefs.impactIntensity, v => Prefs.impactIntensity = v);
            AddPercent(fx, "Enemy death effect intensity", "The burst when an enemy dies.", () => Prefs.deathEffectIntensity, v => Prefs.deathEffectIntensity = v);
            AddPercent(fx, "Loot effect intensity", "Beams, rings, crystals and sparks on dropped loot. 0 leaves only the plain item.", () => Prefs.lootEffectIntensity, v => Prefs.lootEffectIntensity = v);
            AddPercent(fx, "Environment effects", "Wind in the trees and the ambient particles of the area (pollen, dust, sparks). 0 turns them off. Reduced motion also turns them off.", () => Prefs.environmentEffects, v => Prefs.environmentEffects = v);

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

        // ------------------------------------------------------------------ audio settings (V6-V8)

        private static AudioPreferences Audio { get { return AudioPreferencesStore.Current; } }
        private IVisualElementScheduledItem pendingAudioSave;
        private bool audioDirty;

        private void BuildAudioSection()
        {
            bodies["audio"].Clear();
            bodies["audio"].Add(SettingsSection.Create("Audio", out VisualElement audio));
            AddAudioPercent(audio, "Master volume", "Everything at once.", () => Audio.master, v => Audio.master = v);
            AddAudioPercent(audio, "Combat sound effects", "Weapon shots, impacts, enemy deaths and damage you take.", () => Audio.combatSfx, v => Audio.combatSfx = v);
            AddAudioPercent(audio, "Interface sound effects", "Button clicks, loot pickups, level-ups and warnings.", () => Audio.interfaceSfx, v => Audio.interfaceSfx = v);
            AddAudioPercent(audio, "Ambient sound", "The wind of the Grasslands and the hum of the Shooting Range.", () => Audio.ambient, v => Audio.ambient = v);
            var reset = new Button(() => { AudioPreferencesStore.ResetToDefaults(); BuildAudioSection(); }) { text = "Reset audio settings to defaults" };
            reset.AddToClassList("settings-reset");
            audio.Add(reset);
            audio.Add(SettingsRow.CreateNote("There is no music volume yet because the game has no music tracks. Audio settings are stored in their own file and never touch your character save."));
        }

        private void AddAudioPercent(VisualElement body, string label, string description, Func<float> get, Action<float> set)
        {
            var slider = new SliderInt(0, 100) { value = Mathf.RoundToInt(get() * 100f), showInputField = true };
            slider.RegisterValueChangedCallback(e =>
            {
                set(e.newValue / 100f);
                audioDirty = true;
                AudioPreferencesStore.NotifyChanged();
                if (pendingAudioSave == null) pendingAudioSave = list.schedule.Execute(FlushAudioSave);
                pendingAudioSave.ExecuteLater(600);
            });
            body.Add(SettingsRow.Create(label + " (%)", description, slider));
        }

        private void FlushAudioSave()
        {
            if (!audioDirty) return;
            audioDirty = false;
            AudioPreferencesStore.Save();
        }

        // ------------------------------------------------------------------ minimap settings (V6-V8 revision)

        private static MapPreferences MapPrefs { get { return MapPreferencesStore.Current; } }
        private IVisualElementScheduledItem pendingMapSave;
        private bool mapDirty;
        private static string[] RarityNames { get { return new[] { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic", "Divine" }; } }

        private void BuildMapSection()
        {
            bodies["map"].Clear();
            bodies["map"].Add(SettingsSection.Create("Minimap", out VisualElement map));
            AddMapToggle(map, "Show minimap", "The small map under the money display. Press M for the large arena map.", () => MapPrefs.enabled, v => MapPrefs.enabled = v);
            AddMapSlider(map, "Minimap size (pixels)", "How big the minimap is on screen.", MapPreferences.MinSizePixels, MapPreferences.MaxSizePixels, () => MapPrefs.sizePixels, v => MapPrefs.sizePixels = v);
            AddMapSlider(map, "Minimap opacity (%)", "30 is faint, 100 is solid.", 30, 100, () => Mathf.RoundToInt(MapPrefs.opacity * 100f), v => MapPrefs.opacity = v / 100f);
            AddMapSlider(map, "Minimap zoom (%)", "100 shows 140 m around you, 400 shows 35 m. 200 is about what the camera shows.", 100, 400, () => Mathf.RoundToInt(MapPrefs.zoom * 100f), v => MapPrefs.zoom = v / 100f);
            AddMapToggle(map, "Show enemies", "Red dots; crowds merge into larger dots.", () => MapPrefs.showEnemies, v => MapPrefs.showEnemies = v);
            AddMapToggle(map, "Show loot", "Weapons on the ground, in their rarity colour.", () => MapPrefs.showLoot, v => MapPrefs.showLoot = v);

            var rarity = new DropdownField(new List<string>(RarityNames), Mathf.Clamp(MapPrefs.minLootRarity, 0, RarityNames.Length - 1));
            rarity.RegisterValueChangedCallback(e => { MapPrefs.minLootRarity = Mathf.Max(0, Array.IndexOf(RarityNames, e.newValue)); MapChanged(); });
            map.Add(SettingsRow.Create("Minimum loot rarity", "Loot below this rarity is hidden on the maps (it still drops and can be picked up).", rarity));

            AddMapToggle(map, "Show landmarks", "Gold diamonds for the monolith, the well, the cairn and the ruined arches.", () => MapPrefs.showLandmarks, v => MapPrefs.showLandmarks = v);
            var reset = new Button(() => { MapPreferencesStore.ResetToDefaults(); BuildMapSection(); }) { text = "Reset minimap settings to defaults" };
            reset.AddToClassList("settings-reset");
            map.Add(reset);
            map.Add(SettingsRow.CreateNote("Map settings are stored in their own file and never touch your character save. The map only displays information; it never changes gameplay."));
        }

        private void AddMapSlider(VisualElement body, string label, string description, int min, int max, Func<int> get, Action<int> set)
        {
            var slider = new SliderInt(min, max) { value = Mathf.Clamp(get(), min, max), showInputField = true };
            slider.RegisterValueChangedCallback(e => { set(e.newValue); MapChanged(); });
            body.Add(SettingsRow.Create(label, description, slider));
        }

        private void AddMapToggle(VisualElement body, string label, string description, Func<bool> get, Action<bool> set)
        {
            var toggle = new Toggle { value = get() };
            toggle.RegisterValueChangedCallback(e => { set(e.newValue); MapChanged(); });
            body.Add(SettingsRow.Create(label, description, toggle));
        }

        private void MapChanged()
        {
            mapDirty = true;
            MapPreferencesStore.NotifyChanged();
            if (pendingMapSave == null) pendingMapSave = list.schedule.Execute(FlushMapSave);
            pendingMapSave.ExecuteLater(600);
        }

        private void FlushMapSave()
        {
            if (!mapDirty) return;
            mapDirty = false;
            MapPreferencesStore.Save();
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
            controlsBody.Add(SettingsRow.CreateInfo("Open or close the arena map", "M"));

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
