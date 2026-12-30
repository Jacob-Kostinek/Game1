using System;
using System.IO;
using UnityEngine;

namespace InfinityForge.Maps
{
    /// <summary>
    /// The player's map settings (V6-V8 revision). Stored in their own file (map_preferences.json in the persistent data folder), never in the character
    /// save, following the same rules as the visual and audio preferences. The first block is what the Settings page shows; the second block is tuning
    /// for dense combat that can be changed in the file (and by the benchmark tool).
    /// </summary>
    [Serializable]
    public sealed class MapPreferences
    {
        public const int CurrentVersion = 1;
        public const int MinSizePixels = 120, MaxSizePixels = 320;
        public const float MinZoom = 1f, MaxZoom = 4f;

        public int version = CurrentVersion;

        public bool enabled = true;
        /// <summary>Side length of the minimap in pixels.</summary>
        public int sizePixels = 200;
        /// <summary>0.3 (faint) to 1 (solid).</summary>
        public float opacity = 0.9f;
        /// <summary>1 = the whole 160 m window, 4 = a 40 m window around the player. Default 2 = 80 m, about what the Tactical camera shows.</summary>
        public float zoom = 2f;
        public bool showEnemies = true;
        public bool showLoot = true;
        /// <summary>Lowest loot rarity drawn: 0 Common, 1 Uncommon, 2 Rare, 3 Epic, 4 Legendary, 5 Mythic, 6 Divine.</summary>
        public int minLootRarity = 0;
        public bool showLandmarks = true;

        // --- tuning for dense combat (not in the Settings page) ---
        /// <summary>How often the map redraws (Hz). 2 to 30.</summary>
        public float updateHz = 10f;
        /// <summary>Most enemies the map looks at per redraw. Clustering keeps a crowd readable; the limit bounds the cost.</summary>
        public int maxEnemyMarkers = 600;
        public int maxLootMarkers = 300;
        /// <summary>Enemies and loot closer together than this on screen (pixels) are drawn as one cluster.</summary>
        public int clusterCellPixels = 4;

        public void ResetToDefaults()
        {
            var d = new MapPreferences();
            enabled = d.enabled; sizePixels = d.sizePixels; opacity = d.opacity; zoom = d.zoom;
            showEnemies = d.showEnemies; showLoot = d.showLoot; minLootRarity = d.minLootRarity; showLandmarks = d.showLandmarks;
            updateHz = d.updateHz; maxEnemyMarkers = d.maxEnemyMarkers; maxLootMarkers = d.maxLootMarkers; clusterCellPixels = d.clusterCellPixels;
            version = CurrentVersion;
        }

        /// <summary>Forces every value into its allowed range (NaN and infinity fall back to the default).</summary>
        public void Clamp()
        {
            var d = new MapPreferences();
            sizePixels = Mathf.Clamp(sizePixels, MinSizePixels, MaxSizePixels);
            opacity = Fix(opacity, d.opacity, 0.3f, 1f);
            zoom = Fix(zoom, d.zoom, MinZoom, MaxZoom);
            minLootRarity = Mathf.Clamp(minLootRarity, 0, 6);
            updateHz = Fix(updateHz, d.updateHz, 2f, 30f);
            maxEnemyMarkers = Mathf.Clamp(maxEnemyMarkers, 20, 5000);
            maxLootMarkers = Mathf.Clamp(maxLootMarkers, 20, 5000);
            clusterCellPixels = Mathf.Clamp(clusterCellPixels, 2, 12);
        }

        /// <summary>Metres across the minimap window for the current zoom (160 m at zoom 1).</summary>
        public float ViewSpanMetres { get { return 160f / Mathf.Clamp(zoom, MinZoom, MaxZoom); } }

        private static float Fix(float v, float fallback, float min, float max)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            return Mathf.Clamp(v, min, max);
        }
    }

    /// <summary>Loads and saves <see cref="MapPreferences"/> (broken file kept as .invalid, atomic write, never touches the character save).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class MapPreferencesStore
    {
        public const string FileName = "map_preferences.json";

        private static MapPreferences current;

        public static event Action Changed;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static MapPreferences Current
        {
            get
            {
                if (current == null) current = LoadFrom(FilePath);
                return current;
            }
        }

        public static void NotifyChanged() { Current.Clamp(); Changed?.Invoke(); }

        public static bool Save()
        {
            Current.Clamp();
            bool ok = SaveTo(FilePath, current);
            Changed?.Invoke();
            return ok;
        }

        public static void ResetToDefaults() { Current.ResetToDefaults(); Save(); }

        public static MapPreferences LoadFrom(string path)
        {
            var prefs = new MapPreferences();
            try
            {
                if (!File.Exists(path)) return prefs;
                if (!TryParse(File.ReadAllText(path), out MapPreferences parsed))
                {
                    try { File.Copy(path, path + ".invalid", true); } catch { /* best effort */ }
                    return prefs;
                }
                parsed.Clamp();
                return parsed;
            }
            catch (Exception)
            {
                return prefs;
            }
        }

        public static bool TryParse(string json, out MapPreferences result)
        {
            result = new MapPreferences();
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { JsonUtility.FromJsonOverwrite(json, result); }
            catch (Exception) { result = new MapPreferences(); return false; }
            return result.version >= 0 && result.version <= 1000;
        }

        public static bool SaveTo(string path, MapPreferences prefs)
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
            catch (Exception e)
            {
                Debug.LogWarning("[Map] Could not save map preferences: " + e.Message);
                return false;
            }
        }

        /// <summary>Test / benchmark helper: replaces the in-memory values without touching the file.</summary>
        public static void SetForTest(MapPreferences prefs) { current = prefs; }
    }
}
