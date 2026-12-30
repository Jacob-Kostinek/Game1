using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InfinityForge.Core
{
    /// <summary>
    /// Phase 11: player key bindings. Gameplay and navigation ask this class for the key of an action instead of hard-coding it. Overrides are stored in their
    /// own file (controls_preferences.json), never in the character save. Developer shortcuts (F-keys, Ctrl combinations) are NOT part of this system.
    /// Written, not yet compiled or run by the author.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class KeyBindings
    {
        public const string FileName = "controls_preferences.json";
        public sealed class ActionDef { public string id, label, group; public Key defaultKey; }

        [Serializable] private sealed class FileData { public int version = 1; public List<string> ids = new List<string>(); public List<int> keys = new List<int>(); }

        private static readonly List<ActionDef> defs = new List<ActionDef>();
        private static readonly Dictionary<string, Key> overrides = new Dictionary<string, Key>();
        private static bool loaded;

        /// <summary>True while the Controls tab is waiting for a key press. Gameplay and shortcuts ignore the keyboard during that time.</summary>
        public static bool Capturing { get; set; }
        public static event Action Changed;
        public static IReadOnlyList<ActionDef> All { get { return defs; } }
        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        /// <summary>Registers an action (idempotent). Safe to call from any system's startup.</summary>
        public static void Define(string id, string label, string group, Key defaultKey)
        {
            for (int i = 0; i < defs.Count; i++) if (defs[i].id == id) { defs[i].label = label; defs[i].defaultKey = defaultKey; return; }
            defs.Add(new ActionDef { id = id, label = label, group = group, defaultKey = defaultKey });
        }

        private static void EnsureLoaded()
        {
            if (loaded) return; loaded = true;
            try
            {
                if (!File.Exists(FilePath)) return;
                var d = new FileData(); JsonUtility.FromJsonOverwrite(File.ReadAllText(FilePath), d);
                for (int i = 0; i < d.ids.Count && i < d.keys.Count; i++) if (Enum.IsDefined(typeof(Key), d.keys[i]) && IsBindable((Key)d.keys[i])) overrides[d.ids[i]] = (Key)d.keys[i];
            }
            catch (Exception e) { Debug.LogWarning("[Controls] Could not read key bindings (defaults used): " + e.Message); overrides.Clear(); }
        }

        public static Key Get(string id, Key fallback)
        {
            EnsureLoaded();
            return overrides.TryGetValue(id, out Key k) ? k : fallback;
        }

        public static Key Get(string id)
        {
            for (int i = 0; i < defs.Count; i++) if (defs[i].id == id) return Get(id, defs[i].defaultKey);
            return Key.None;
        }

        public static bool Pressed(string id, Key fallback)
        {
            if (Capturing) return false;
            Keyboard kb = Keyboard.current; Key k = Get(id, fallback);
            return kb != null && k != Key.None && kb[k].wasPressedThisFrame;
        }

        public static bool Held(string id, Key fallback)
        {
            if (Capturing) return false;
            Keyboard kb = Keyboard.current; Key k = Get(id, fallback);
            return kb != null && k != Key.None && kb[k].isPressed;
        }

        /// <summary>The WASD part of movement, from the bound keys (arrow keys stay as a fixed second set in PlayerController).</summary>
        public static Vector2 ReadMove()
        {
            if (Capturing) return Vector2.zero;
            Keyboard kb = Keyboard.current; if (kb == null) return Vector2.zero;
            Vector2 v = Vector2.zero;
            if (kb[Get("move_up", Key.W)].isPressed) v.y += 1f;
            if (kb[Get("move_down", Key.S)].isPressed) v.y -= 1f;
            if (kb[Get("move_left", Key.A)].isPressed) v.x -= 1f;
            if (kb[Get("move_right", Key.D)].isPressed) v.x += 1f;
            return v;
        }

        /// <summary>Keys that can never be bound: they have fixed meanings or are not real keys.</summary>
        public static bool IsBindable(Key k)
        {
            switch (k)
            {
                case Key.None: case Key.Escape: case Key.UpArrow: case Key.DownArrow: case Key.LeftArrow: case Key.RightArrow: case Key.PageUp: case Key.PageDown:
                case Key.ContextMenu: case Key.LeftWindows: case Key.RightWindows: case Key.PrintScreen: case Key.Pause:
                    return false;
            }
            if (k >= Key.F1 && k <= Key.F12) return false;     // developer shortcuts live on the F-keys
            return true;
        }

        /// <summary>The id of another action already using <paramref name="key"/>, or null.</summary>
        public static string ConflictWith(string id, Key key)
        {
            for (int i = 0; i < defs.Count; i++) if (defs[i].id != id && Get(defs[i].id, defs[i].defaultKey) == key) return defs[i].id;
            return null;
        }

        public static string LabelOf(string id) { for (int i = 0; i < defs.Count; i++) if (defs[i].id == id) return defs[i].label; return id; }

        /// <summary>Binds an action. Fails (returns false, with a reason) for unbindable keys and conflicts; nothing changes then.</summary>
        public static bool TrySet(string id, Key key, out string reason)
        {
            reason = null; EnsureLoaded();
            if (!IsBindable(key)) { reason = key + " cannot be used (reserved)."; return false; }
            string other = ConflictWith(id, key);
            if (other != null) { reason = key + " is already used for \"" + LabelOf(other) + "\". Pick another key or change that one first."; return false; }
            overrides[id] = key; Save(); Changed?.Invoke(); return true;
        }

        public static void Reset(string id) { EnsureLoaded(); if (overrides.Remove(id)) { Save(); Changed?.Invoke(); } }
        public static void ResetAll() { EnsureLoaded(); overrides.Clear(); Save(); Changed?.Invoke(); }
        public static bool IsOverridden(string id) { EnsureLoaded(); return overrides.ContainsKey(id); }

        private static void Save()
        {
            try
            {
                var d = new FileData(); foreach (var kv in overrides) { d.ids.Add(kv.Key); d.keys.Add((int)kv.Value); }
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(FilePath, JsonUtility.ToJson(d, true));
            }
            catch (Exception e) { Debug.LogWarning("[Controls] Could not save key bindings: " + e.Message); }
        }

        /// <summary>Test helper: forget in-memory state (does not touch the file).</summary>
        public static void ResetForTest() { overrides.Clear(); loaded = true; }
    }
}
