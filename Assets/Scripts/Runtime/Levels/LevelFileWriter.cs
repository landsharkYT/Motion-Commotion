using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>Writes a level in the JSON format LevelFileReader reads. See docs/design/level-json-format.md.</summary>
    public static class LevelFileWriter
    {
        /// <summary>The level as JSON: header fields first, then one line per object.</summary>
        public static string ToJson(LevelFile level)
        {
            var json = new StringBuilder("{\n");
            json.Append("  \"formatVersion\": ").Append(level.FormatVersion.ToString(CultureInfo.InvariantCulture)).Append(",\n");
            Field(json, "name", Text(level.Name));
            Field(json, "description", Text(level.Description));
            Field(json, "creator", Text(level.Creator));
            Field(json, "created", Text(level.Created));
            Field(json, "updated", Text(level.Updated));
            Field(json, "notes", Text(level.Notes));
            Field(json, "preview", Key(level.Preview));
            json.Append("  \"objects\": [");
            for (int i = 0; i < level.Objects.Count; i++)
            {
                var item = level.Objects[i];
                json.Append(i == 0 ? "\n" : ",\n")
                    .Append("    { \"id\": ").Append(item.Id.ToString(CultureInfo.InvariantCulture))
                    .Append(", \"coords\": [[").Append(Number(item.Position.x)).Append(", ").Append(Number(item.Position.y)).Append("]]")
                    .Append(", \"scale\": [").Append(Number(item.Scale.x)).Append(", ").Append(Number(item.Scale.y)).Append(']')
                    .Append(", \"colour\": \"").Append(Hex(item.Colour)).Append('"')
                    .Append(", \"art\": ").Append(Key(item.Art)).Append(" }");
            }
            json.Append(level.Objects.Count == 0 ? "]\n" : "\n  ]\n").Append("}\n");
            return json.ToString();
        }

        /// <summary>"#RRGGBB", or "#RRGGBBAA" when the colour is not fully opaque.</summary>
        public static string Hex(Color32 colour) => colour.a == 255
            ? $"#{colour.r:X2}{colour.g:X2}{colour.b:X2}"
            : $"#{colour.r:X2}{colour.g:X2}{colour.b:X2}{colour.a:X2}";

        /// <summary>Shortest text that reads back as exactly the same float, for example 0.1 rather than 0.100000001.</summary>
        public static string Number(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static void Field(StringBuilder json, string name, string value) => json.Append("  \"").Append(name).Append("\": ").Append(value).Append(",\n");
        private static string Text(string value) => JsonConvert.ToString(value ?? "");
        private static string Key(string key) => string.IsNullOrWhiteSpace(key) ? "null" : JsonConvert.ToString(key.Trim());
    }
}
