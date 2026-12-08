using System.Linq;
using UnityEngine;

namespace MotionCommotion
{
    /// <summary>The level being edited: its contents, the selected object, and whether there are unsaved changes.</summary>
    public sealed class LevelEditorModel
    {
        /// <summary>Grid step that dragged and newly added objects snap to, in world units.</summary>
        public const float Snap = .25f;
        public static readonly Vector2 DefaultScale = new Vector2(2, 1);
        public static readonly Color32 DefaultColour = new Color32(74, 79, 84, 255);

        public LevelFile Level { get; }
        /// <summary>File name without ".json"; null until a new level is first saved.</summary>
        public string FileName { get; private set; }
        public bool IsNew => FileName == null;
        public bool Dirty { get; private set; }
        public int? SelectedId { get; private set; }
        public LevelObject Selected => SelectedId.HasValue ? Find(SelectedId.Value) : null;

        public LevelEditorModel(LevelFile level, string fileName)
        {
            Level = level ?? throw new System.ArgumentNullException(nameof(level));
            FileName = fileName;
        }

        public static LevelFile Blank() => new LevelFile { FormatVersion = LevelFile.CurrentFormatVersion };

        public LevelObject Find(int id) => Level.Objects.Find(x => x.Id == id);
        public int IndexOf(int id) => Level.Objects.FindIndex(x => x.Id == id);

        /// <summary>One more than the highest id in use, so a new object never shares an id with an existing one.</summary>
        public int NextId()
        {
            if (Level.Objects.Count == 0) return 0;
            int highest = Level.Objects.Max(x => x.Id);
            if (highest < int.MaxValue) return highest + 1;
            int id = 0; while (Find(id) != null) id++; return id;
        }

        /// <summary>Adds a default object centred on the grid point nearest <paramref name="at"/> and selects it.</summary>
        public LevelObject Add(Vector2 at)
        {
            var item = new LevelObject { Id = NextId(), Position = SnapPoint(at), Scale = DefaultScale, Colour = DefaultColour };
            Level.Objects.Add(item);
            SelectedId = item.Id; Dirty = true;
            return item;
        }

        public bool Remove(int id)
        {
            int index = IndexOf(id);
            if (index < 0) return false;
            Level.Objects.RemoveAt(index);
            if (SelectedId == id) SelectedId = null;
            Dirty = true; return true;
        }

        public void Select(int? id) => SelectedId = id.HasValue && Find(id.Value) != null ? id : null;
        public void MarkChanged() => Dirty = true;
        public void MarkSaved(string fileName) { FileName = fileName; Dirty = false; }

        /// <summary>The area every object covers, or null when the level has no objects.</summary>
        public Rect? Bounds()
        {
            if (Level.Objects.Count == 0) return null;
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (var item in Level.Objects)
            {
                var half = item.Scale / 2;
                xMin = Mathf.Min(xMin, item.Position.x - half.x); yMin = Mathf.Min(yMin, item.Position.y - half.y);
                xMax = Mathf.Max(xMax, item.Position.x + half.x); yMax = Mathf.Max(yMax, item.Position.y + half.y);
            }
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        public static float SnapValue(float value) => Mathf.Round(value / Snap) * Snap;
        public static Vector2 SnapPoint(Vector2 point) => new Vector2(SnapValue(point.x), SnapValue(point.y));
    }
}
