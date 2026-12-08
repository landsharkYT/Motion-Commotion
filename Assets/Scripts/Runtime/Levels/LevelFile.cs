using System.Collections.Generic;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>One level as saved by the level editor. See docs/design/level-json-format.md.</summary>
    public sealed class LevelFile
    {
        public const int CurrentFormatVersion = 1;

        public int FormatVersion;
        public string Name = "";
        public string Description = "";
        public string Creator = "";
        public string Created = "";
        public string Updated = "";
        public string Notes = "";
        /// <summary>Optional Art Library key for the menu preview; null when the level has none.</summary>
        public string Preview;
        public List<LevelObject> Objects = new List<LevelObject>();
    }

    public sealed class LevelObject
    {
        public int Id;
        public Vector2 Position;
        public Vector2 Scale;
        public Color32 Colour;
        /// <summary>Optional Art Library key; null when the object has no art.</summary>
        public string Art;
    }

    /// <summary>A level file found in the project: its parsed contents, or the reasons it could not be read.</summary>
    public sealed class LoadedLevelFile
    {
        public string FileName;
        public LevelFile Level;
        public IReadOnlyList<string> Errors;
        public bool IsValid => Level != null;
    }
}
