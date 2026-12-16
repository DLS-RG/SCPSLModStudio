using System;

namespace SCPSLModStudio.Core
{
    public enum AssetKind
    {
        Texture,
        Audio
    }

    public class ModEntry
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string Name { get; set; } = string.Empty;
        public AssetKind Kind { get; set; }
        public string SourceFilePath { get; set; } = string.Empty;
        public string TargetRelativePath { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
    }
}
