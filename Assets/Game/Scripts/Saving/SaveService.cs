using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InfinityForge.Saving
{
    public enum LoadStatus
    {
        NoSave,
        Loaded,
        LoadedFromBackup,
        Corrupt,
        NewerVersion
    }

    public class LoadResult
    {
        public LoadStatus Status;
        public SaveData Data;
        public string Message;
    }

    /// <summary>
    /// Reads and writes the save file. Plain C# (no scene code).
    /// Writes go to a temporary file first and are then swapped in, so a crash mid-write cannot destroy the save.
    /// Rotating backups (.bak1, .bak2, ...) are kept, and loading falls back to them if the main file is damaged.
    /// </summary>
    public class SaveService
    {
        private enum ReadOutcome { Ok, Missing, Corrupt, Newer }

        private readonly string mainPath;
        private readonly int backupCount;
        private readonly double backupMinIntervalSeconds;

        public string MainPath => mainPath;

        public SaveService(string directory, string fileName, int backupCount, double backupMinIntervalSeconds)
        {
            Directory.CreateDirectory(directory);
            mainPath = Path.Combine(directory, fileName);
            this.backupCount = Math.Max(0, backupCount);
            this.backupMinIntervalSeconds = Math.Max(0d, backupMinIntervalSeconds);
        }

        private string TempPath => mainPath + ".tmp";
        private string BackupPath(int index) => mainPath + ".bak" + index;

        public void Save(SaveData data)
        {
            data.version = SaveData.CurrentVersion;
            data.lastSavedUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(TempPath, json);

            // Make sure what we just wrote can be read back before it replaces anything.
            if (TryRead(TempPath, out _) != ReadOutcome.Ok)
            {
                throw new IOException("Save verification failed; the existing save was left untouched.");
            }

            RotateBackupsIfDue();

            if (File.Exists(mainPath)) File.Replace(TempPath, mainPath, null);
            else File.Move(TempPath, mainPath);
        }

        public LoadResult Load()
        {
            bool anyFileExisted = false;

            ReadOutcome main = TryRead(mainPath, out SaveData data);
            if (main == ReadOutcome.Ok) return Result(LoadStatus.Loaded, data, "Loaded save.");
            if (main == ReadOutcome.Newer) return Result(LoadStatus.NewerVersion, null, "The save was made by a newer version of the game.");
            if (main == ReadOutcome.Corrupt) anyFileExisted = true;

            for (int i = 1; i <= backupCount; i++)
            {
                ReadOutcome outcome = TryRead(BackupPath(i), out data);
                if (outcome == ReadOutcome.Ok) return Result(LoadStatus.LoadedFromBackup, data, $"Main save unreadable; loaded backup {i}.");
                if (outcome == ReadOutcome.Newer) return Result(LoadStatus.NewerVersion, null, "A backup was made by a newer version of the game.");
                if (outcome == ReadOutcome.Corrupt) anyFileExisted = true;
            }

            return anyFileExisted
                ? Result(LoadStatus.Corrupt, null, "Save files exist but none could be read.")
                : Result(LoadStatus.NoSave, null, "No save found.");
        }

        /// <summary>Moves an unreadable main save aside (never deletes it) so a fresh save can be started.</summary>
        public string QuarantineMainFile()
        {
            if (!File.Exists(mainPath)) return null;

            string target = mainPath + ".corrupt-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            File.Move(mainPath, target);
            return target;
        }

        /// <summary>Developer tool: deletes the main save, temp file and backups.</summary>
        public void DeleteAll()
        {
            TryDelete(mainPath);
            TryDelete(TempPath);
            for (int i = 1; i <= backupCount; i++) TryDelete(BackupPath(i));
        }

        private void RotateBackupsIfDue()
        {
            if (backupCount <= 0 || !File.Exists(mainPath)) return;
            if (TryRead(mainPath, out _) != ReadOutcome.Ok) return; // never copy a damaged file over good backups

            string first = BackupPath(1);
            if (File.Exists(first))
            {
                double age = (DateTime.UtcNow - File.GetLastWriteTimeUtc(first)).TotalSeconds;
                if (age < backupMinIntervalSeconds) return;
            }

            for (int i = backupCount; i >= 2; i--)
            {
                if (File.Exists(BackupPath(i - 1))) File.Copy(BackupPath(i - 1), BackupPath(i), true);
            }
            File.Copy(mainPath, first, true);
        }

        private static ReadOutcome TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return ReadOutcome.Missing;

            try
            {
                JObject root = JObject.Parse(File.ReadAllText(path));
                int version = root.Value<int?>("version") ?? 0;
                if (version > SaveData.CurrentVersion) return ReadOutcome.Newer;
                if (version >= 1 && version < SaveData.CurrentVersion && !path.EndsWith(".tmp")) BackupBeforeMigration(path, version);
                if (!SaveMigration.TryMigrate(root)) return ReadOutcome.Corrupt;

                data = root.ToObject<SaveData>();
                return data != null ? ReadOutcome.Ok : ReadOutcome.Corrupt;
            }
            catch (Exception)
            {
                data = null;
                return ReadOutcome.Corrupt;
            }
        }

        /// <summary>Copies an older-version save file once, untouched, before it is ever migrated and overwritten (never replaces an existing backup).</summary>
        private static void BackupBeforeMigration(string path, int version)
        {
            try
            {
                string target = path + ".premigration-v" + version;
                if (!File.Exists(target)) File.Copy(path, target, false);
            }
            catch (Exception) { /* a failed extra backup must never stop loading */ }
        }

        private static LoadResult Result(LoadStatus status, SaveData data, string message)
        {
            return new LoadResult { Status = status, Data = data, Message = message };
        }

        private static void TryDelete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
