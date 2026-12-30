using System;
using System.IO;
using UnityEngine;

namespace InfinityForge.Presentation
{
    /// <summary>How floating damage numbers are shown (V2.6).</summary>
    public enum DamageNumberMode
    {
        /// <summary>Every damage event gets its own number (overflow is merged automatically when too many are on screen).</summary>
        All = 0,
        /// <summary>Rapid hits on the same target are added together into one number.</summary>
        Combined = 1,
        /// <summary>Only critical hits. (The combat system has no critical hits yet, so nothing is shown until it does.)</summary>
        CriticalOnly = 2,
        /// <summary>Few, small numbers: one per target about once a second, damage dealt only.</summary>
        Minimal = 3,
        Disabled = 4
    }

    /// <summary>
    /// Visual and accessibility preferences (V2.6). A plain serializable data class stored in its OWN file
    /// (<see cref="VisualPreferencesStore"/>), never in the character save. Every value is clamped by <see cref="Clamp"/>;
    /// <see cref="version"/> allows later migrations. Presentation reads these; gameplay never does.
    /// </summary>
    [Serializable]
    public class VisualPreferences
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;

        // Graphics
        public float particleDensity = 1f;

        // Visual effects (0 = off, 1 = full)
        public float muzzleFlashIntensity = 1f;
        public float projectileTrailVisibility = 1f;
        public float impactIntensity = 1f;
        public float deathEffectIntensity = 1f;
        public float lootEffectIntensity = 1f;
        /// <summary>V6-V8: wind sway of vegetation and the ambient particles of an environment (pollen, dust, sparks). 0 = off.</summary>
        public float environmentEffects = 1f;

        // Combat presentation
        public DamageNumberMode damageNumberMode = DamageNumberMode.Combined;
        public float damageNumberSize = 1f;
        public float damageNumberOpacity = 1f;
        public float screenShake = 1f;

        // Accessibility
        public bool reducedFlashes;
        public bool reducedMotion;

        // Camera (the approved C1 Tactical defaults are unchanged: zoom 1.0 = 20 m)
        public float cameraDefaultZoom = 1f;
        public bool mouseWheelZoom = true;
        public bool groundRingVisible = true;
        public float groundRingOpacity = 0.5f;
        public float groundRingSize = 2.4f;

        public const float ZoomMin = 0.75f, ZoomMax = 1.5f;
        public const float RingSizeMin = 0.5f, RingSizeMax = 6f;

        public void ResetToDefaults()
        {
            CopyFrom(new VisualPreferences());
        }

        public void CopyFrom(VisualPreferences o)
        {
            version = o.version;
            particleDensity = o.particleDensity;
            muzzleFlashIntensity = o.muzzleFlashIntensity;
            projectileTrailVisibility = o.projectileTrailVisibility;
            impactIntensity = o.impactIntensity;
            deathEffectIntensity = o.deathEffectIntensity;
            lootEffectIntensity = o.lootEffectIntensity;
            environmentEffects = o.environmentEffects;
            damageNumberMode = o.damageNumberMode;
            damageNumberSize = o.damageNumberSize;
            damageNumberOpacity = o.damageNumberOpacity;
            screenShake = o.screenShake;
            reducedFlashes = o.reducedFlashes;
            reducedMotion = o.reducedMotion;
            cameraDefaultZoom = o.cameraDefaultZoom;
            mouseWheelZoom = o.mouseWheelZoom;
            groundRingVisible = o.groundRingVisible;
            groundRingOpacity = o.groundRingOpacity;
            groundRingSize = o.groundRingSize;
        }

        public VisualPreferences Clone()
        {
            var c = new VisualPreferences();
            c.CopyFrom(this);
            return c;
        }

        /// <summary>Forces every value into its valid range (NaN/Infinity fall back to the default). Idempotent.</summary>
        public void Clamp()
        {
            var d = new VisualPreferences();
            version = CurrentVersion;
            particleDensity = Fix(particleDensity, 0f, 1f, d.particleDensity);
            muzzleFlashIntensity = Fix(muzzleFlashIntensity, 0f, 1f, d.muzzleFlashIntensity);
            projectileTrailVisibility = Fix(projectileTrailVisibility, 0f, 1f, d.projectileTrailVisibility);
            impactIntensity = Fix(impactIntensity, 0f, 1f, d.impactIntensity);
            deathEffectIntensity = Fix(deathEffectIntensity, 0f, 1f, d.deathEffectIntensity);
            lootEffectIntensity = Fix(lootEffectIntensity, 0f, 1f, d.lootEffectIntensity);
            environmentEffects = Fix(environmentEffects, 0f, 1f, d.environmentEffects);
            damageNumberSize = Fix(damageNumberSize, 0.5f, 2f, d.damageNumberSize);
            damageNumberOpacity = Fix(damageNumberOpacity, 0.2f, 1f, d.damageNumberOpacity);
            screenShake = Fix(screenShake, 0f, 1f, d.screenShake);
            cameraDefaultZoom = Fix(cameraDefaultZoom, ZoomMin, ZoomMax, d.cameraDefaultZoom);
            groundRingOpacity = Fix(groundRingOpacity, 0f, 1f, d.groundRingOpacity);
            groundRingSize = Fix(groundRingSize, RingSizeMin, RingSizeMax, d.groundRingSize);
            if (!Enum.IsDefined(typeof(DamageNumberMode), damageNumberMode)) damageNumberMode = d.damageNumberMode;
        }

        private static float Fix(float v, float min, float max, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            return Mathf.Clamp(v, min, max);
        }
    }

    /// <summary>
    /// Loads and saves <see cref="VisualPreferences"/> as JSON in Application.persistentDataPath/visual_preferences.json.
    /// Missing file: defaults. Unreadable or invalid file: the broken file is kept as ".invalid" and defaults are used (nothing is
    /// ever thrown at the player). Saving writes a temporary file first so a crash cannot leave a half-written file.
    /// The cleanup attribute makes every Play Mode start read the file again (Unity 6.7 keeps statics between runs).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class VisualPreferencesStore
    {
        public const string FileName = "visual_preferences.json";

        private static VisualPreferences current;
        private static string lastLoadStatus;

        /// <summary>Raised after the values changed (slider moved, reset, loaded). Presentation systems re-read <see cref="Current"/>.</summary>
        public static event Action Changed;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        public static string LastLoadStatus { get { return lastLoadStatus ?? "not loaded"; } }

        public static VisualPreferences Current
        {
            get
            {
                if (current == null) current = LoadFrom(FilePath, out lastLoadStatus);
                return current;
            }
        }

        /// <summary>Tells listeners the current values changed (live preview while a slider is dragged). Does not write the file.</summary>
        public static void NotifyChanged()
        {
            Current.Clamp();
            Changed?.Invoke();
        }

        /// <summary>Clamps, writes the file and notifies listeners.</summary>
        public static bool Save()
        {
            Current.Clamp();
            bool ok = SaveTo(FilePath, current);
            Changed?.Invoke();
            return ok;
        }

        public static void ResetToDefaults()
        {
            Current.ResetToDefaults();
            Save();
        }

        public static VisualPreferences LoadFrom(string path, out string status)
        {
            var prefs = new VisualPreferences();
            try
            {
                if (!File.Exists(path)) { status = "no file yet: defaults"; return prefs; }
                string json = File.ReadAllText(path);
                if (!TryParse(json, out VisualPreferences parsed, out string problem))
                {
                    TryKeepInvalid(path);
                    status = "invalid file (" + problem + "): defaults used, broken file kept as .invalid";
                    return prefs;
                }
                status = parsed.version < VisualPreferences.CurrentVersion ? "loaded (migrated from version " + parsed.version + ")"
                       : parsed.version > VisualPreferences.CurrentVersion ? "loaded (file is from a newer version; unknown values ignored)"
                       : "loaded";
                parsed.Clamp();
                return parsed;
            }
            catch (Exception e)
            {
                status = "could not read file (" + e.Message + "): defaults used";
                return prefs;
            }
        }

        public static bool TryParse(string json, out VisualPreferences result, out string problem)
        {
            result = new VisualPreferences();
            problem = null;
            if (string.IsNullOrWhiteSpace(json)) { problem = "empty"; return false; }
            try
            {
                JsonUtility.FromJsonOverwrite(json, result);
            }
            catch (Exception e)
            {
                problem = e.Message;
                result = new VisualPreferences();
                return false;
            }
            if (result.version < 0 || result.version > 1000) { problem = "version out of range"; result = new VisualPreferences(); return false; }
            return true;
        }

        public static bool SaveTo(string path, VisualPreferences prefs)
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
                Debug.LogWarning("[Presentation] Could not save visual preferences: " + e.Message);
                return false;
            }
        }

        private static void TryKeepInvalid(string path)
        {
            try { File.Copy(path, path + ".invalid", true); } catch { /* best effort */ }
        }

        /// <summary>Test helper: replaces the in-memory values without touching the file.</summary>
        public static void SetForTest(VisualPreferences prefs) { current = prefs; }
    }
}
