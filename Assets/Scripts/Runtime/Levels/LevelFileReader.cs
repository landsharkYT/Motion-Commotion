using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>Reads and validates level JSON written by the level editor. See docs/design/level-json-format.md.</summary>
    public static class LevelFileReader
    {
        /// <summary>Folder name under any Resources folder; the project keeps it at Assets/Scenes/Application/Resources/LevelFiles.</summary>
        public const string ResourcesFolder = "LevelFiles";
        private static readonly Regex HexColour = new Regex("^#([0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$");

        /// <summary>Every level file, ordered by file name. Files that fail validation are included with their errors. See LevelStorage.LoadAll.</summary>
        public static List<LoadedLevelFile> LoadAll() => LevelStorage.LoadAll();

        /// <summary>Parses one file and records its name, its level or the reasons it could not be read.</summary>
        public static LoadedLevelFile Load(string fileName, string json)
        {
            TryRead(json, out var level, out var errors);
            return new LoadedLevelFile { FileName = fileName, Level = level, Errors = errors };
        }

        /// <summary>Parses one level. Returns false, with a null level and at least one error, when the file is invalid.</summary>
        public static bool TryRead(string json, out LevelFile level, out List<string> errors)
        {
            level = null; errors = new List<string>();
            JToken root;
            try
            {
                using var reader = new JsonTextReader(new StringReader(json ?? ""))
                { DateParseHandling = DateParseHandling.None, FloatParseHandling = FloatParseHandling.Double };
                root = JToken.ReadFrom(reader);
                while (reader.Read())
                    if (reader.TokenType != JsonToken.Comment) { errors.Add("The file has extra content after the level object."); return false; }
            }
            catch (JsonReaderException e) { errors.Add("Not valid JSON: " + e.Message); return false; }

            if (!(root is JObject obj)) { errors.Add("The file must contain one JSON object: { ... }."); return false; }
            var file = new LevelFile();

            var version = Field(obj, "formatVersion");
            if (IsMissing(version)) errors.Add("\"formatVersion\" is required.");
            else if (!TryInt(version, out file.FormatVersion) || file.FormatVersion < 1) errors.Add("\"formatVersion\" must be a whole number of 1 or more.");
            else if (file.FormatVersion > LevelFile.CurrentFormatVersion)
                errors.Add($"This file uses formatVersion {file.FormatVersion}, made by a newer level editor. This game reads version {LevelFile.CurrentFormatVersion}.");

            file.Name = Text(obj, "name", "", errors);
            if (file.Name.Trim().Length == 0 && !errors.Exists(e => e.StartsWith("\"name\""))) errors.Add("\"name\" is required and cannot be blank.");
            file.Name = file.Name.Trim();
            file.Description = Text(obj, "description", "", errors);
            file.Creator = Text(obj, "creator", "", errors);
            file.Created = Text(obj, "created", "", errors);
            file.Updated = Text(obj, "updated", "", errors);
            file.Notes = Text(obj, "notes", "", errors);
            file.Preview = ArtKey(obj, "preview", "", errors);

            var objects = Field(obj, "objects");
            if (IsMissing(objects)) errors.Add("\"objects\" is required (use [] for a level with no objects).");
            else if (!(objects is JArray list)) errors.Add("\"objects\" must be a list: [ ... ].");
            else
            {
                var ids = new HashSet<int>();
                for (int i = 0; i < list.Count; i++)
                {
                    var item = ReadObject(list[i], $"objects[{i}]", errors);
                    if (item == null) continue;
                    if (!ids.Add(item.Id)) errors.Add($"objects[{i}]: id {item.Id} is already used by another object.");
                    file.Objects.Add(item);
                }
            }

            if (errors.Count > 0) return false;
            level = file; return true;
        }

        private static LevelObject ReadObject(JToken token, string where, List<string> errors)
        {
            if (!(token is JObject obj)) { errors.Add(where + " must be an object: { ... }."); return null; }
            int before = errors.Count; var item = new LevelObject();

            var id = Field(obj, "id");
            if (IsMissing(id)) errors.Add(where + ": \"id\" is required.");
            else if (!TryInt(id, out item.Id)) errors.Add(where + ": \"id\" must be a whole number.");

            var coords = Field(obj, "coords");
            if (IsMissing(coords)) errors.Add(where + ": \"coords\" is required, for example [[0, 0]].");
            else if (!(coords is JArray outer) || outer.Count != 1 || !TryPair(outer[0], out item.Position))
                errors.Add(where + ": \"coords\" must hold exactly one [x, y] position, for example [[0, 0]].");

            var scale = Field(obj, "scale");
            if (IsMissing(scale)) errors.Add(where + ": \"scale\" is required, for example [1, 1].");
            else if (!TryPair(scale, out item.Scale) || item.Scale.x <= 0 || item.Scale.y <= 0)
                errors.Add(where + ": \"scale\" must be two numbers greater than 0, for example [1, 1].");

            var colour = Field(obj, "colour");
            if (IsMissing(colour)) errors.Add(where + ": \"colour\" is required, for example [255, 0, 115] or \"#FF0073\".");
            else if (!TryColour(colour, out item.Colour))
                errors.Add(where + ": \"colour\" must be [r, g, b] or [r, g, b, a] with whole numbers 0-255, or a hex string \"#RRGGBB\" / \"#RRGGBBAA\".");

            item.Art = ArtKey(obj, "art", where + ": ", errors);
            return errors.Count == before ? item : null;
        }

        private static JToken Field(JObject obj, string name) => obj.TryGetValue(name, StringComparison.Ordinal, out var value) ? value : null;
        private static bool IsMissing(JToken token) => token == null || token.Type == JTokenType.Null;

        private static string Text(JObject obj, string name, string where, List<string> errors)
        {
            var token = Field(obj, name);
            if (IsMissing(token)) return "";
            if (token.Type != JTokenType.String) { errors.Add($"{where}\"{name}\" must be text in quotes."); return ""; }
            return (string)token;
        }

        private static string ArtKey(JObject obj, string name, string where, List<string> errors)
        {
            var key = Text(obj, name, where, errors).Trim();
            return key.Length == 0 ? null : key;
        }

        private static bool TryInt(JToken token, out int value)
        {
            value = 0;
            if (!(token is JValue v)) return false;
            if (v.Value is long whole && whole >= int.MinValue && whole <= int.MaxValue) { value = (int)whole; return true; }
            if (v.Value is double real && Math.Floor(real) == real && real >= int.MinValue && real <= int.MaxValue) { value = (int)real; return true; }
            return false;
        }

        private static bool TryNumber(JToken token, out float value)
        {
            value = 0;
            if (!(token is JValue v)) return false;
            double number;
            if (v.Value is long whole) number = whole;
            else if (v.Value is double real) number = real;
            else return false;
            if (double.IsNaN(number) || double.IsInfinity(number) || Math.Abs(number) > float.MaxValue) return false;
            value = (float)number; return true;
        }

        private static bool TryPair(JToken token, out Vector2 value)
        {
            value = default;
            if (!(token is JArray pair) || pair.Count != 2 || !TryNumber(pair[0], out var x) || !TryNumber(pair[1], out var y)) return false;
            value = new Vector2(x, y); return true;
        }

        private static bool TryColour(JToken token, out Color32 value)
        {
            value = default;
            if (token.Type == JTokenType.String) return TryHex((string)token, out value);
            if (!(token is JArray parts)) return false;
            if (parts.Count == 1 && parts[0].Type == JTokenType.String) return TryHex((string)parts[0], out value);
            if (parts.Count != 3 && parts.Count != 4) return false;
            var channels = new byte[] { 0, 0, 0, 255 };
            for (int i = 0; i < parts.Count; i++)
            {
                if (!TryInt(parts[i], out var channel) || channel < 0 || channel > 255) return false;
                channels[i] = (byte)channel;
            }
            value = new Color32(channels[0], channels[1], channels[2], channels[3]); return true;
        }

        /// <summary>Parses "#RRGGBB" or "#RRGGBBAA", the hex forms a level file's "colour" accepts.</summary>
        public static bool TryParseHex(string text, out Color32 value) => TryHex(text, out value);

        private static bool TryHex(string text, out Color32 value)
        {
            value = default;
            if (text == null || !HexColour.IsMatch(text)) return false;
            byte Channel(int index) => Convert.ToByte(text.Substring(1 + index * 2, 2), 16);
            value = new Color32(Channel(0), Channel(1), Channel(2), text.Length == 9 ? Channel(3) : (byte)255);
            return true;
        }
    }
}
