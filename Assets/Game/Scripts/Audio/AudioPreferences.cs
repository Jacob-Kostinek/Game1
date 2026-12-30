using System;
using System.IO;
using UnityEngine;

namespace InfinityForge.Audio
{
    /// <summary>
    /// The player's audio settings (V6-V8). Stored in their own file (audio_preferences.json in the persistent data folder), never in the character save.
    /// Only controls that do something exist: Master, Combat SFX, Interface SFX and Ambient. There is no Music control because the game has no music
    /// tracks yet; it will be added together with the first track.
    /// </summary>
    [Serializable]
    public sealed class AudioPreferences
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public float master = 0.8f;
        public float combatSfx = 1f;
        public float interfaceSfx = 0.8f;
        public float ambient = 0.6f;

        public void ResetToDefaults()
        {
            var d = new AudioPreferences();
            master = d.master; combatSfx = d.combatSfx; interfaceSfx = d.interfaceSfx; ambient = d.ambient;
            version = CurrentVersion;
        }

        /// <summary>Forces every value into 0..1 (NaN and infinity fall back to the default).</summary>
        public void Clamp()
        {
            var d = new AudioPreferences();
            master = Fix(master, d.master);
            combatSfx = Fix(combatSfx, d.combatSfx);
            interfaceSfx = Fix(interfaceSfx, d.interfaceSfx);
            ambient = Fix(ambient, d.ambient);
        }

        /// <summary>The volume factor of a bus (0..1), master included.</summary>
        public float BusVolume(AudioBus bus)
        {
            float b = bus == AudioBus.Combat ? combatSfx : bus == AudioBus.Interface ? interfaceSfx : ambient;
            return Mathf.Clamp01(master) * Mathf.Clamp01(b);
        }

        private static float Fix(float v, float fallback)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) return fallback;
            return Mathf.Clamp01(v);
        }
    }

    /// <summary>Loads and saves <see cref="AudioPreferences"/> (same safety rules as the visual preferences: broken file kept as .invalid, atomic write).</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class AudioPreferencesStore
    {
        public const string FileName = "audio_preferences.json";

        private static AudioPreferences current;

        public static event Action Changed;

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static AudioPreferences Current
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

        public static AudioPreferences LoadFrom(string path)
        {
            var prefs = new AudioPreferences();
            try
            {
                if (!File.Exists(path)) return prefs;
                if (!TryParse(File.ReadAllText(path), out AudioPreferences parsed))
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

        public static bool TryParse(string json, out AudioPreferences result)
        {
            result = new AudioPreferences();
            if (string.IsNullOrWhiteSpace(json)) return false;
            try { JsonUtility.FromJsonOverwrite(json, result); }
            catch (Exception) { result = new AudioPreferences(); return false; }
            return result.version >= 0 && result.version <= 1000;
        }

        public static bool SaveTo(string path, AudioPreferences prefs)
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
                Debug.LogWarning("[Audio] Could not save audio preferences: " + e.Message);
                return false;
            }
        }

        /// <summary>Test helper: replaces the in-memory values without touching the file.</summary>
        public static void SetForTest(AudioPreferences prefs) { current = prefs; }
    }
}
