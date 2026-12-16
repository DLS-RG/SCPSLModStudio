using System;
using System.IO;
using SCPSLModStudio.Core;
using Xunit;

namespace SCPSLModStudio.Tests
{
    public class ModManagerTests : IDisposable
    {
        private readonly string _tempRoot;

        public ModManagerTests()
        {
            _tempRoot = Path.Combine(Path.GetTempPath(), "scpsl_mod_tests_" + Guid.NewGuid().ToString("N")[..6]);
            Directory.CreateDirectory(_tempRoot);
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
        }

        [Fact]
        public void IsSupportedExtension_ValidatesTexturesAndAudio()
        {
            Assert.True(ModManager.IsSupportedExtension("wall.png", AssetKind.Texture));
            Assert.True(ModManager.IsSupportedExtension("sound.ogg", AssetKind.Audio));
            Assert.False(ModManager.IsSupportedExtension("sound.ogg", AssetKind.Texture));
            Assert.False(ModManager.IsSupportedExtension("script.exe", AssetKind.Audio));
        }

        [Fact]
        public void AddAndRemoveEntry_WorksCorrectly()
        {
            string src = Path.Combine(_tempRoot, "door.ogg");
            File.WriteAllText(src, "mod-audio");

            var manager = new ModManager();
            var entry = manager.AddEntry("Звук двери", AssetKind.Audio, src, "Assets/Audio/door.ogg");

            Assert.Single(manager.Entries);
            Assert.True(manager.RemoveEntry(entry.Id));
            Assert.Empty(manager.Entries);
        }

        [Fact]
        public void SaveAndLoadProfile_PreservesEntries()
        {
            string src = Path.Combine(_tempRoot, "poster.png");
            File.WriteAllText(src, "png-bytes");

            var manager = new ModManager();
            manager.AddEntry("Постер", AssetKind.Texture, src, "Assets/Textures/poster.png");

            string profile = Path.Combine(_tempRoot, "mods.json");
            manager.SaveProfile(profile);

            var loaded = new ModManager();
            loaded.LoadProfile(profile);

            Assert.Single(loaded.Entries);
            Assert.Equal("Постер", loaded.Entries[0].Name);
            Assert.Equal(AssetKind.Texture, loaded.Entries[0].Kind);
        }

        [Fact]
        public void ApplyAndRestoreMods_CreatesBackupAndRestoresOriginal()
        {
            string gameDir = Path.Combine(_tempRoot, "game");
            string targetFile = Path.Combine(gameDir, "Assets", "Textures", "wall.png");
            Directory.CreateDirectory(Path.GetDirectoryName(targetFile)!);
            File.WriteAllText(targetFile, "original-texture");

            string modFile = Path.Combine(_tempRoot, "custom_wall.png");
            File.WriteAllText(modFile, "custom-texture");

            var manager = new ModManager();
            manager.AddEntry("Стена", AssetKind.Texture, modFile, "Assets/Textures/wall.png");

            int applied = manager.ApplyMods(gameDir);
            Assert.Equal(1, applied);
            Assert.Equal("custom-texture", File.ReadAllText(targetFile));

            int restored = manager.RestoreBackups(gameDir);
            Assert.Equal(1, restored);
            Assert.Equal("original-texture", File.ReadAllText(targetFile));
        }

        [Fact]
        public void ApplyMods_ThrowsWhenGameDirectoryMissing()
        {
            var manager = new ModManager();
            Assert.Throws<DirectoryNotFoundException>(() => manager.ApplyMods(Path.Combine(_tempRoot, "missing")));
        }
    }
}
