using global::System;
using global::System.IO;
using Peter28.System.JsonStorageSystem;

namespace Peter28.System.SpaceIncremental
{
    public sealed class SpaceSaveRepository
    {
        public string Path { get; }
        public string BackupPath { get; }
        public bool CanWrite { get; private set; } = true;

        public SpaceSaveRepository(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("请提供星际增量存档路径。", nameof(path));
            }
            Path = global::System.IO.Path.GetFullPath(path);
            BackupPath = Path + ".bak";
        }

        public SpaceProgress Load(out string message)
        {
            if (!File.Exists(Path) && !File.Exists(BackupPath))
            {
                message = "新驾驶员档案已建立。";
                return new SpaceProgress();
            }
            if (TryLoad(Path, out SpaceProgress progress, out string primaryError))
            {
                TryLoad(BackupPath, out _, out _);
                message = "驾驶员档案已载入。";
                return progress;
            }
            if (TryLoad(BackupPath, out progress, out string backupError))
            {
                message = "主存档不可用，已从备份恢复；下次保存将修复主存档。";
                return progress;
            }
            message = "存档与备份均不可用。";
            throw new InvalidDataException(message + " 主存档：" + primaryError + " 备份：" + backupError);
        }

        public void Save(SpaceProgress progress)
        {
            if (!CanWrite)
            {
                throw new InvalidDataException("存档由更新版本创建，当前版本已禁止覆盖。");
            }
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }
            progress.Validate();
            bool primaryValid = TryLoad(Path, out SpaceProgress previous, out _);
            // Check the backup before writing either file so a future-version backup is preserved.
            TryLoad(BackupPath, out _, out _);
            if (primaryValid)
            {
                JsonStorage.Write(BackupPath, previous);
            }
            JsonStorage.Write(Path, progress);
        }

        private bool TryLoad(string path, out SpaceProgress progress, out string error)
        {
            progress = null;
            if (!File.Exists(path))
            {
                error = "文件不存在。";
                return false;
            }
            try
            {
                SpaceProgress candidate = new SpaceProgress();
                // Missing schema/state must not be mistaken for a new, valid save.
                candidate.SchemaVersion = 0;
                candidate.TreeState = null;
                UnityEngine.JsonUtility.FromJsonOverwrite(File.ReadAllText(path), candidate);
                if (candidate.SchemaVersion > SpaceProgress.CurrentSchemaVersion)
                {
                    CanWrite = false;
                    throw new InvalidDataException("存档版本 " + candidate.SchemaVersion + " 高于当前支持版本，请使用更新版本打开。");
                }
                candidate.Validate();
                progress = candidate;
                error = string.Empty;
                return true;
            }
            catch (Exception exception) when (CanWrite)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
