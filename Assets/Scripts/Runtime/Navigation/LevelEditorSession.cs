using System;

namespace MotionCommotion
{
    /// <summary>What the Level Editor menu asked the level editor to open. Read it when the LevelEditor scene starts.</summary>
    public static class LevelEditorSession
    {
        public static bool HasRequest { get; private set; }
        public static bool IsNewLevel { get; private set; }
        /// <summary>Level file name without ".json"; null for a new level.</summary>
        public static string FileName { get; private set; }

        public static void Edit(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("A level file name is required.", nameof(fileName));
            HasRequest = true; IsNewLevel = false; FileName = fileName;
        }
        public static void New() { HasRequest = true; IsNewLevel = true; FileName = null; }
        public static void Clear() { HasRequest = false; IsNewLevel = false; FileName = null; }
    }
}
