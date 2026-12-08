using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>
    /// Where level files live. In the Unity Editor the level editor reads and writes the project folder
    /// Assets/Scenes/Application/Resources/LevelFiles directly. A built game can only read the files that were built into it.
    /// </summary>
    public static class LevelStorage
    {
        private static readonly HashSet<string> ReservedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
        private static string folder;

        public static string ProjectFolder => Path.Combine(Application.dataPath, "Scenes", "Application", "Resources", LevelFileReader.ResourcesFolder);

        /// <summary>The folder the editor reads and writes. Defaults to the project folder; tests point it at a temporary folder.</summary>
        public static string Folder { get => folder ?? ProjectFolder; set => folder = value; }

        /// <summary>Saving writes into the project, which only exists in the Unity Editor.</summary>
        public static bool CanSave => Application.isEditor;

        public static string PathOf(string fileName) => Path.Combine(Folder, fileName + ".json");

        public static bool Exists(string fileName) => Application.isEditor
            ? File.Exists(PathOf(fileName))
            : Resources.Load<TextAsset>(LevelFileReader.ResourcesFolder + "/" + fileName) != null;

        /// <summary>
        /// Every level file, ordered by file name, invalid ones included with their errors. In the Unity Editor this reads
        /// <see cref="Folder"/> directly, so a level appears as soon as it is saved; a built game reads the files built into it.
        /// </summary>
        public static List<LoadedLevelFile> LoadAll()
        {
            var result = new List<LoadedLevelFile>();
            if (Application.isEditor)
            {
                if (Directory.Exists(Folder))
                    foreach (var path in Directory.GetFiles(Folder, "*.json"))
                        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                            result.Add(LevelFileReader.Load(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path, Encoding.UTF8)));
            }
            else
                foreach (var asset in Resources.LoadAll<TextAsset>(LevelFileReader.ResourcesFolder))
                    result.Add(LevelFileReader.Load(asset.name, asset.text));
            result.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.FileName, b.FileName));
            return result;
        }

        /// <summary>Reads one level file by name (without ".json"). On failure the first error explains why.</summary>
        public static bool TryLoad(string fileName, out LevelFile level, out List<string> errors)
        {
            string json = null;
            if (Application.isEditor) { if (File.Exists(PathOf(fileName))) json = File.ReadAllText(PathOf(fileName), Encoding.UTF8); }
            else
            {
                var asset = Resources.Load<TextAsset>(LevelFileReader.ResourcesFolder + "/" + fileName);
                if (asset) json = asset.text;
            }
            if (json == null) { level = null; errors = new List<string> { "the file was not found." }; return false; }
            return LevelFileReader.TryRead(json, out level, out errors);
        }

        /// <summary>Writes the file and, inside the project, imports it so the Level Editor menu lists it straight away.</summary>
        public static void Save(string fileName, string json)
        {
            if (!CanSave) throw new InvalidOperationException("Levels can only be saved in the Unity Editor.");
            Directory.CreateDirectory(Folder);
            var path = PathOf(fileName);
            File.WriteAllText(path, json, new UTF8Encoding(false));
#if UNITY_EDITOR
            var full = Path.GetFullPath(path).Replace('\\', '/');
            var assets = Path.GetFullPath(Application.dataPath).Replace('\\', '/') + "/";
            if (full.StartsWith(assets, StringComparison.OrdinalIgnoreCase))
                UnityEditor.AssetDatabase.ImportAsset("Assets/" + full.Substring(assets.Length), UnityEditor.ImportAssetOptions.ForceSynchronousImport);
#endif
        }

        /// <summary>A file name made from the level name that no existing file uses: "Ramp Launch" becomes "Ramp-Launch", then "Ramp-Launch-2".</summary>
        public static string NewFileName(string levelName)
        {
            var slug = new StringBuilder();
            foreach (var c in (levelName ?? "").Trim())
            {
                char next = c < 128 && char.IsLetterOrDigit(c) || c == '_' ? c : c == '-' || char.IsWhiteSpace(c) ? '-' : '\0';
                if (next == '\0' || next == '-' && (slug.Length == 0 || slug[slug.Length - 1] == '-')) continue;
                slug.Append(next);
            }
            var name = slug.ToString().TrimEnd('-');
            if (name.Length > 60) name = name.Substring(0, 60).TrimEnd('-');
            if (name.Length == 0) name = "Level";
            if (ReservedNames.Contains(name)) name += "-level";
            var candidate = name;
            for (int i = 2; Exists(candidate); i++) candidate = name + "-" + i;
            return candidate;
        }
    }
}
