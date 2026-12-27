using UnityEngine;

namespace InfinityForge.Saving
{
    /// <summary>Save settings. Create via Assets > Create > Infinity Forge > Save Config.</summary>
    [CreateAssetMenu(fileName = "SaveConfig", menuName = "Infinity Forge/Save Config")]
    public class SaveConfig : ScriptableObject
    {
        public string fileName = "save.json";

        [Tooltip("Seconds between automatic saves.")]
        [Min(1f)] public float autosaveIntervalSeconds = 30f;

        [Tooltip("How many rotating backup files to keep.")]
        [Min(0)] public int backupCount = 3;

        [Tooltip("A new backup is only made if the newest one is at least this old, so backups span a useful time range.")]
        [Min(0f)] public float backupMinIntervalSeconds = 300f;
    }
}
