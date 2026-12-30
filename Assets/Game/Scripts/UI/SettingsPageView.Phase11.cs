using System;
using System.Collections.Generic;
using InfinityForge.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace InfinityForge.UI
{
    /// <summary>Phase 11 settings: graphics, optional HUD elements and key rebinding. Written, not yet compiled or run by the author.</summary>
    public partial class SettingsPageView
    {
        private static GraphicsPreferences Gfx { get { return GraphicsPreferencesStore.Current; } }
        private IVisualElementScheduledItem pendingGfxSave;

        private void GfxChanged()
        {
            GraphicsPreferencesStore.NotifyChanged();
            if (pendingGfxSave == null) pendingGfxSave = list.schedule.Execute(GraphicsPreferencesStore.Save);
            pendingGfxSave.ExecuteLater(600);
        }

        private void BuildGraphicsSection(VisualElement graphics)
        {
            // resolution (distinct width x height pairs supported by this display, highest refresh rate collapsed)
            var resolutions = new List<Vector2Int>(); var names = new List<string>();
            foreach (Resolution r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height); if (r.width < 1024 || resolutions.Contains(v)) continue;
                resolutions.Add(v); names.Add(r.width + " x " + r.height);
            }
            if (resolutions.Count == 0) { resolutions.Add(new Vector2Int(Screen.width, Screen.height)); names.Add(Screen.width + " x " + Screen.height); }
            int cur = Mathf.Max(0, resolutions.FindIndex(v => v.x == (Gfx.hasResolution ? Gfx.width : Screen.width) && v.y == (Gfx.hasResolution ? Gfx.height : Screen.height)));
            var res = new DropdownField(names, cur);
            res.RegisterValueChangedCallback(_ => { Vector2Int v = resolutions[Mathf.Clamp(res.index, 0, resolutions.Count - 1)]; Gfx.hasResolution = true; Gfx.width = v.x; Gfx.height = v.y; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Resolution", "The size of the game picture. Applies immediately.", res));

            var mode = new DropdownField(new List<string>(GraphicsPreferences.ModeNames), Gfx.windowMode);
            mode.RegisterValueChangedCallback(_ => { Gfx.windowMode = Mathf.Clamp(mode.index, 0, 2); GfxChanged(); });
            graphics.Add(SettingsRow.Create("Window mode", "Fullscreen, a borderless window, or a normal window.", mode));

            var vsync = new Toggle { value = Gfx.vsync };
            vsync.RegisterValueChangedCallback(e => { Gfx.vsync = e.newValue; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Vertical sync", "Matches the frame rate to your monitor and prevents tearing. While it is on, the frame rate limit below is not used.", vsync));

            var fpsNames = new List<string>(); foreach (int f in GraphicsPreferences.FpsOptions) fpsNames.Add(f == 0 ? "Unlimited" : f + " FPS");
            var fps = new DropdownField(fpsNames, Mathf.Max(0, Array.IndexOf(GraphicsPreferences.FpsOptions, Gfx.fpsLimit)));
            fps.RegisterValueChangedCallback(_ => { Gfx.fpsLimit = GraphicsPreferences.FpsOptions[Mathf.Clamp(fps.index, 0, GraphicsPreferences.FpsOptions.Length - 1)]; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Frame rate limit", "Used when vertical sync is off.", fps));

            var presetNames = new List<string>(QualitySettings.names);
            if (presetNames.Count > 0)
            {
                var preset = new DropdownField(presetNames, Mathf.Clamp(Gfx.qualityPreset >= 0 ? Gfx.qualityPreset : QualitySettings.GetQualityLevel(), 0, presetNames.Count - 1));
                preset.RegisterValueChangedCallback(_ => { Gfx.qualityPreset = preset.index; GfxChanged(); });
                graphics.Add(SettingsRow.Create("Quality preset", "The project's Unity quality levels. The individual options below are applied on top of the preset.", preset));
            }

            var shadow = new DropdownField(new List<string>(GraphicsPreferences.ShadowNames), Gfx.shadowQuality);
            shadow.RegisterValueChangedCallback(_ => { Gfx.shadowQuality = Mathf.Clamp(shadow.index, 0, 4); GfxChanged(); });
            graphics.Add(SettingsRow.Create("Shadow quality", "How far from the camera shadows are drawn. Off removes them.", shadow));

            var scaleNames = new List<string>(); foreach (float s in GraphicsPreferences.RenderScaleOptions) scaleNames.Add(Mathf.RoundToInt(s * 100f) + "%");
            int si = 0; for (int i = 0; i < GraphicsPreferences.RenderScaleOptions.Length; i++) if (Mathf.Abs(GraphicsPreferences.RenderScaleOptions[i] - Gfx.renderScale) < Mathf.Abs(GraphicsPreferences.RenderScaleOptions[si] - Gfx.renderScale)) si = i;
            var rs = new DropdownField(scaleNames, si);
            rs.RegisterValueChangedCallback(_ => { Gfx.renderScale = GraphicsPreferences.RenderScaleOptions[Mathf.Clamp(rs.index, 0, GraphicsPreferences.RenderScaleOptions.Length - 1)]; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Render scale", "Draws the 3D picture at this fraction of your resolution. Lower is faster, higher is sharper. The interface is not affected.", rs));

            var aaNames = new List<string>(); foreach (int m in GraphicsPreferences.MsaaOptions) aaNames.Add(m == 1 ? "Off" : m + "x MSAA");
            var aa = new DropdownField(aaNames, Mathf.Max(0, Array.IndexOf(GraphicsPreferences.MsaaOptions, Gfx.msaa)));
            aa.RegisterValueChangedCallback(_ => { Gfx.msaa = GraphicsPreferences.MsaaOptions[Mathf.Clamp(aa.index, 0, 3)]; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Anti-aliasing", "Smooths jagged edges. Higher costs more performance.", aa));

            var post = new Toggle { value = Gfx.postProcessing };
            post.RegisterValueChangedCallback(e => { Gfx.postProcessing = e.newValue; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Post-processing", "Bloom, colour grading and similar screen effects.", post));

            var detail = new SliderInt(50, 150) { value = Mathf.RoundToInt(Gfx.environmentDetail * 100f), showInputField = true };
            detail.RegisterValueChangedCallback(e => { Gfx.environmentDetail = e.newValue / 100f; GfxChanged(); });
            graphics.Add(SettingsRow.Create("Environment detail (%)", "How far away small decoration is drawn. Applies the next time you enter an arena.", detail));

            var reset = new Button(() => { GraphicsPreferencesStore.ResetToDefaults(); foreach (string id in new[] { "graphics" }) bodies[id].Clear(); BuildVisualSections(); }) { text = "Reset graphics settings to defaults" };
            reset.AddToClassList("settings-reset"); graphics.Add(reset);
            graphics.Add(SettingsRow.CreateNote("Graphics settings are stored in their own file and never touch your character save. Interface scale and density are in the Interface tab."));
        }

        private void BuildHudOptions(VisualElement ui)
        {
            UiPreferences p = UiPreferencesStore.Current;
            AddHudToggle(ui, "Weapon switch lines", "Shows primary and secondary weapons and the switch key above the weapon card.", () => p.hudWeaponLines, v => p.hudWeaponLines = v);
            AddHudToggle(ui, "Active effects", "Shows consumable effects with their remaining time.", () => p.hudEffects, v => p.hudEffects = v);
            AddHudToggle(ui, "Tracked achievements", "Shows the achievements you chose to track.", () => p.hudTracker, v => p.hudTracker = v);
            var ch = new Toggle { value = InfinityForge.Extended.ExtendedPrefs.ShowChallengeHud };
            ch.RegisterValueChangedCallback(e => InfinityForge.Extended.ExtendedPrefs.ShowChallengeHud = e.newValue);
            ui.Add(SettingsRow.Create("Challenge tracker", "Shows the active challenge while one is running.", ch));
        }

        private void AddHudToggle(VisualElement body, string label, string description, Func<bool> get, Action<bool> set)
        {
            var t = new Toggle { value = get() };
            t.RegisterValueChangedCallback(e => { set(e.newValue); UiPreferencesStore.NotifyChanged(); UiPreferencesStore.Save(); });
            body.Add(SettingsRow.Create(label, description, t));
        }

        // ------------------------------------------------------------------ key rebinding
        private string rebindingId; private IVisualElementScheduledItem rebindPoll; private string rebindMessage;

        private void BuildControlsRebinding()
        {
            controlsBody.Clear();
            controlsBody.Add(SettingsRow.CreateInfo("Fire weapon", "Hold left mouse button", "Mouse buttons cannot be rebound yet."));
            controlsBody.Add(SettingsRow.CreateInfo("Collapse or expand the menu", "Tab"));
            controlsBody.Add(SettingsRow.CreateInfo("Close the open page or cancel", "Escape"));
            controlsBody.Add(SettingsRow.CreateInfo("Next / previous page", "Page Down / Page Up"));
            controlsBody.Add(SettingsRow.CreateInfo("Move (second set)", "Arrow keys"));

            // make sure every system's actions are known even if its object has not started yet
            KeyBindings.Define("move_up", "Move up", "Movement", Key.W); KeyBindings.Define("move_down", "Move down", "Movement", Key.S);
            KeyBindings.Define("move_left", "Move left", "Movement", Key.A); KeyBindings.Define("move_right", "Move right", "Movement", Key.D);
            KeyBindings.Define("weapon_switch", "Switch primary / secondary weapon", "Combat", Key.Q);
            KeyBindings.Define("map_toggle", "Open or close the arena map", "Interface", Key.M);
            if (navigation.Config != null)
                foreach (PageDefinition page in navigation.Config.EffectivePages)
                    if (page.shortcut != Key.None) KeyBindings.Define("page_" + page.id, "Open " + page.displayName, "Pages", page.shortcut);

            if (!string.IsNullOrEmpty(rebindMessage)) { var msg = SettingsRow.CreateNote(rebindMessage); controlsBody.Add(msg); }
            string lastGroup = null;
            foreach (KeyBindings.ActionDef def in KeyBindings.All)
            {
                if (def.group != lastGroup) { lastGroup = def.group; var h = new Label(def.group); h.AddToClassList("settings-subheading"); h.style.marginTop = 8; h.style.unityFontStyleAndWeight = FontStyle.Bold; controlsBody.Add(h); }
                string id = def.id; bool waiting = rebindingId == id;
                var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row;
                var bind = new Button { text = waiting ? "Press a key..." : KeyBindings.Get(id, def.defaultKey).ToString() };
                bind.clicked += () => BeginRebind(id);
                var reset = new Button(() => { KeyBindings.Reset(id); rebindMessage = null; BuildControlsRebinding(); }) { text = "Reset" };
                reset.SetEnabled(KeyBindings.IsOverridden(id));
                row.Add(bind); row.Add(reset);
                controlsBody.Add(SettingsRow.Create(def.label, "Default: " + def.defaultKey, row));
            }
            if (rebindingId != null) { var cancel = new Button(CancelRebind) { text = "Cancel rebinding (Escape)" }; cancel.AddToClassList("settings-reset"); controlsBody.Add(cancel); }
            var resetAll = new Button(() => { KeyBindings.ResetAll(); rebindMessage = null; BuildControlsRebinding(); }) { text = "Reset all controls to defaults" };
            resetAll.AddToClassList("settings-reset"); controlsBody.Add(resetAll);
            controlsBody.Add(SettingsRow.CreateNote("Key bindings are stored in their own file and never touch your character save. Developer shortcuts (F-keys) are separate and cannot be rebound."));
        }

        private void BeginRebind(string id)
        {
            rebindingId = id; rebindMessage = null; KeyBindings.Capturing = true; BuildControlsRebinding();
            rebindPoll?.Pause();
            rebindPoll = list.schedule.Execute(PollRebind).Every(30);
        }

        private void EndCapture()
        {
            rebindPoll?.Pause(); rebindPoll = null; rebindingId = null; KeyBindings.Capturing = false; BuildControlsRebinding();
        }

        private void CancelRebind()
        {
            EndCapture();
        }

        private void PollRebind()
        {
            Keyboard kb = Keyboard.current; if (kb == null || rebindingId == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { CancelRebind(); return; }
            foreach (KeyControl key in kb.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                Key k = key.keyCode;
                if (!KeyBindings.TrySet(rebindingId, k, out string reason)) { rebindMessage = reason; }
                else rebindMessage = null;
                EndCapture();
                return;
            }
        }
    }
}
