using System;
using System.IO;
using UnityEngine;

namespace InfinityForge.UI
{
    public enum UiDensity { Compact = 0, Standard = 1, Comfortable = 2 }

    /// <summary>
    /// Interface preferences (UI density phase): the interface scale and the layout density. Stored in their OWN file (ui_preferences.json), never in the character save.
    /// Scale changes the size of everything; density changes spacing, padding and row heights (it does not just shrink the text).
    /// </summary>
    [Serializable]
    public class UiPreferences
    {
        public const int CurrentVersion = 1;
        public static readonly int[] ScaleOptions = { 75, 85, 90, 100, 110, 125, 150 };
        public const int DefaultScalePercent = 100;
        public const UiDensity DefaultDensity = UiDensity.Compact;

        public int version = CurrentVersion;
        public int scalePercent = DefaultScalePercent;
        public int density = (int)DefaultDensity;
        /// <summary>UI overhaul: achievement ids pinned to the combat HUD (max 3). Older files without this field load as an empty list.</summary>
        public System.Collections.Generic.List<string> trackedAchievements = new System.Collections.Generic.List<string>();

        /// <summary>Phase 11: optional combat HUD pieces. Missing in older files, so they default to shown.</summary>
        public bool hudWeaponLines = true, hudEffects = true, hudTracker = true;

        public UiDensity Density { get { return (UiDensity)Mathf.Clamp(density, 0, 2); } }

        public void ResetToDefaults() { scalePercent = DefaultScalePercent; density = (int)DefaultDensity; hudWeaponLines = hudEffects = hudTracker = true; }

        /// <summary>Snaps the scale to the nearest allowed option and the density into range, so a hand-edited file can never break the layout.</summary>
        public void Clamp()
        {
            int best = ScaleOptions[0];
            for (int i = 0; i < ScaleOptions.Length; i++) if (Mathf.Abs(ScaleOptions[i] - scalePercent) < Mathf.Abs(best - scalePercent)) best = ScaleOptions[i];
            scalePercent = best;
            density = Mathf.Clamp(density, 0, 2);
        }

        public UiPreferences Clone() { return new UiPreferences { version = version, scalePercent = scalePercent, density = density, hudWeaponLines = hudWeaponLines, hudEffects = hudEffects, hudTracker = hudTracker, trackedAchievements = new System.Collections.Generic.List<string>(trackedAchievements ?? new System.Collections.Generic.List<string>()) }; }

        /// <summary>The CSS class that selects a density (see the Density section at the end of Theme.uss).</summary>
        public static string DensityClass(UiDensity d)
        {
            switch (d) { case UiDensity.Compact: return "density--compact"; case UiDensity.Comfortable: return "density--comfortable"; default: return "density--standard"; }
        }

        /// <summary>Reference resolution that gives the requested scale: a smaller reference makes everything larger.</summary>
        public static Vector2Int ReferenceResolutionFor(Vector2Int baseResolution, int scalePercent)
        {
            float s = Mathf.Max(0.25f, scalePercent / 100f);
            return new Vector2Int(Mathf.Max(320, Mathf.RoundToInt(baseResolution.x / s)), Mathf.Max(180, Mathf.RoundToInt(baseResolution.y / s)));
        }
    }

    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class UiPreferencesStore
    {
        public const string FileName = "ui_preferences.json";
        private static UiPreferences current;
        private static string lastStatus;
        public static event Action Changed;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        public static string LastStatus { get { return lastStatus ?? "not loaded"; } }

        public static UiPreferences Current { get { if (current == null) current = LoadFrom(FilePath, out lastStatus); return current; } }

        public static void NotifyChanged() { Changed?.Invoke(); }

        public static void Set(int scalePercent, UiDensity density)
        {
            UiPreferences p = Current;
            p.scalePercent = scalePercent; p.density = (int)density; p.Clamp();
            NotifyChanged();
            Save();
        }

        public static bool Save() { return SaveTo(FilePath, Current); }

        public static void ResetToDefaults() { Current.ResetToDefaults(); NotifyChanged(); Save(); }

        public static UiPreferences LoadFrom(string path, out string status)
        {
            var prefs = new UiPreferences();
            try
            {
                if (!File.Exists(path)) { status = "no file yet: defaults"; return prefs; }
                if (!TryParse(File.ReadAllText(path), out UiPreferences parsed, out string problem))
                {
                    try { File.Copy(path, path + ".invalid", true); } catch { /* best effort */ }
                    status = "invalid file (" + problem + "): defaults used";
                    return prefs;
                }
                parsed.Clamp();
                status = "loaded";
                return parsed;
            }
            catch (Exception e) { status = "could not read file (" + e.Message + "): defaults used"; return prefs; }
        }

        public static bool TryParse(string json, out UiPreferences result, out string problem)
        {
            result = new UiPreferences(); problem = null;
            if (string.IsNullOrWhiteSpace(json)) { problem = "empty"; return false; }
            try { JsonUtility.FromJsonOverwrite(json, result); }
            catch (Exception e) { problem = e.Message; result = new UiPreferences(); return false; }
            result.Clamp();
            return true;
        }

        public static bool SaveTo(string path, UiPreferences prefs)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(prefs, true));
                File.Copy(tmp, path, true);
                File.Delete(tmp);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[UI] Could not save interface preferences: " + e.Message); return false; }
        }

        /// <summary>Test helper: replaces the in-memory values without touching the file.</summary>
        public static void SetForTest(UiPreferences prefs) { current = prefs; }
    }
}
