using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SCPSLModStudio.Core
{
    public class ModManager
    {
        private static readonly string[] TextureExtensions = { ".png", ".jpg", ".jpeg", ".tga" };
        private static readonly string[] AudioExtensions = { ".wav", ".ogg", ".mp3" };

        private const string BackupFolderName = ".scpsl_backup";

        public List<ModEntry> Entries { get; private set; } = new();

        public static bool IsSupportedExtension(string filePath, AssetKind kind)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            return kind == AssetKind.Texture
                ? TextureExtensions.Contains(ext)
                : AudioExtensions.Contains(ext);
        }

        public ModEntry AddEntry(string name, AssetKind kind, string sourceFilePath, string targetRelativePath)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Укажите название мода.", nameof(name));

            if (!File.Exists(sourceFilePath))
                throw new FileNotFoundException("Исходный файл не найден.", sourceFilePath);

            if (!IsSupportedExtension(sourceFilePath, kind))
                throw new InvalidOperationException("Неподдерживаемый формат файла для выбранного типа ресурса.");

            if (string.IsNullOrWhiteSpace(targetRelativePath))
                throw new ArgumentException("Укажите относительный путь в папке игры.", nameof(targetRelativePath));

            var entry = new ModEntry
            {
                Name = name.Trim(),
                Kind = kind,
                SourceFilePath = Path.GetFullPath(sourceFilePath),
                TargetRelativePath = targetRelativePath.Trim().TrimStart('\\', '/')
            };

            Entries.Add(entry);
            return entry;
        }

        public bool RemoveEntry(string id)
        {
            var item = Entries.FirstOrDefault(x => x.Id == id);
            if (item == null)
                return false;

            Entries.Remove(item);
            return true;
        }

        public void SaveProfile(string profilePath)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(Entries, options);
            string? dir = Path.GetDirectoryName(profilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(profilePath, json);
        }

        public void LoadProfile(string profilePath)
        {
            if (!File.Exists(profilePath))
            {
                Entries = new List<ModEntry>();
                return;
            }

            string json = File.ReadAllText(profilePath);
            Entries = JsonSerializer.Deserialize<List<ModEntry>>(json) ?? new List<ModEntry>();
        }

        public int ApplyMods(string gameDirectory)
        {
            if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
                throw new DirectoryNotFoundException("Папка игры не найдена.");

            string backupRoot = Path.Combine(gameDirectory, BackupFolderName);
            Directory.CreateDirectory(backupRoot);

            int applied = 0;
            foreach (var entry in Entries.Where(e => e.Enabled))
            {
                if (!File.Exists(entry.SourceFilePath))
                    continue;

                string targetPath = Path.Combine(gameDirectory, entry.TargetRelativePath);
                string? targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir))
                    Directory.CreateDirectory(targetDir);

                if (File.Exists(targetPath))
                {
                    string backupPath = Path.Combine(backupRoot, entry.TargetRelativePath);
                    string? backupDir = Path.GetDirectoryName(backupPath);
                    if (!string.IsNullOrEmpty(backupDir))
                        Directory.CreateDirectory(backupDir);

                    if (!File.Exists(backupPath))
                        File.Copy(targetPath, backupPath);
                }

                File.Copy(entry.SourceFilePath, targetPath, overwrite: true);
                applied++;
            }

            return applied;
        }

        public int RestoreBackups(string gameDirectory)
        {
            if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
                throw new DirectoryNotFoundException("Папка игры не найдена.");

            string backupRoot = Path.Combine(gameDirectory, BackupFolderName);
            if (!Directory.Exists(backupRoot))
                return 0;

            int restored = 0;
            foreach (string backupFile in Directory.GetFiles(backupRoot, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(backupRoot, backupFile);
                string targetPath = Path.Combine(gameDirectory, relative);
                string? targetDir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDir))
                    Directory.CreateDirectory(targetDir);

                File.Copy(backupFile, targetPath, overwrite: true);
                restored++;
            }

            return restored;
        }
    }
}
