using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    /// <summary>
    /// The level editor: edits one level file's header and objects and saves it as JSON into the project.
    /// The fixed interface is authored in Assets/Prefabs/UI/LevelEditorUI.prefab; each object-list row is an instance of
    /// LevelObjectRow.prefab, and LevelEditorWorld draws the objects in the scene.
    /// </summary>
    public sealed class LevelEditorScreen : MonoBehaviour
    {
        private static readonly Color MutedColor = new Color(.38f, .4f, .43f), ErrorColor = new Color(.65f, .08f, .08f);
        private static readonly Color RowColor = Color.white, SelectedRowColor = new Color(.80f, .97f, 1f);

        [SerializeField] private SceneNavigator navigator;
        [SerializeField] private LevelEditorWorld world;
        [SerializeField] private ArtLibrary art;
        [Tooltip("The part of the screen not covered by the top bar and side panel. New objects appear at its centre.")]
        [SerializeField] private RectTransform worldViewport;
        [SerializeField] private Button back, save, fitView, addObject, deleteObject;
        [SerializeField] private Text fileName, status, selectionEmpty, objectTitle, objectsEmpty;
        [SerializeField] private InputField nameField, creatorField, descriptionField, notesField, previewField;
        [SerializeField] private InputField xField, yField, widthField, heightField, colourField, artField;
        [SerializeField] private Image colourSwatch;
        [SerializeField] private GameObject selectionFields;
        [SerializeField] private RectTransform objectRows;
        [Tooltip("Row prefab with child Swatch (Image) and Label (Text).")]
        [SerializeField] private Button rowTemplate;

        private readonly Dictionary<int, Button> rows = new Dictionary<int, Button>();
        private bool leaveRequested;

        public LevelEditorModel Model { get; private set; }
        private LevelFile Level => Model.Level;

        private void Start()
        {
            back.onClick.AddListener(Back);
            save.onClick.AddListener(() => Save());
            fitView.onClick.AddListener(FitView);
            addObject.onClick.AddListener(AddObject);
            deleteObject.onClick.AddListener(DeleteSelected);

            LevelText(nameField, value => Level.Name = value);
            LevelText(creatorField, value => Level.Creator = value);
            LevelText(descriptionField, value => Level.Description = value);
            LevelText(notesField, value => Level.Notes = value);
            LevelText(previewField, value => Level.Preview = Key(value));
            previewField.onEndEdit.AddListener(_ => WarnIfMissingArt(Level.Preview));

            ObjectNumber(xField, "X", false, item => item.Position.x, (item, value) => item.Position.x = value);
            ObjectNumber(yField, "Y", false, item => item.Position.y, (item, value) => item.Position.y = value);
            ObjectNumber(widthField, "Width", true, item => item.Scale.x, (item, value) => item.Scale.x = value);
            ObjectNumber(heightField, "Height", true, item => item.Scale.y, (item, value) => item.Scale.y = value);
            colourField.onEndEdit.AddListener(EditColour);
            artField.onEndEdit.AddListener(EditArt);

            world.ObjectPressed += OnObjectPressed;
            world.ObjectDragged += OnObjectDragged;
            world.BackgroundClicked += OnBackgroundClicked;
            Open();
        }

        private void OnDestroy()
        {
            if (!world) return;
            world.ObjectPressed -= OnObjectPressed;
            world.ObjectDragged -= OnObjectDragged;
            world.BackgroundClicked -= OnBackgroundClicked;
        }

        /// <summary>Opens the level the Level Editor menu asked for, or a new level.</summary>
        private void Open()
        {
            LevelFile level = null; string file = null, problem = null;
            if (LevelEditorSession.HasRequest && !LevelEditorSession.IsNewLevel)
            {
                var requested = LevelEditorSession.FileName;
                if (LevelStorage.TryLoad(requested, out level, out var errors)) file = requested;
                else problem = $"Couldn't open {requested}.json: {errors[0]}{(errors.Count > 1 ? $" (and {errors.Count - 1} more)" : "")} Started a new level instead.";
            }
            Model = new LevelEditorModel(level ?? LevelEditorModel.Blank(), file);

            nameField.SetTextWithoutNotify(Level.Name);
            creatorField.SetTextWithoutNotify(Level.Creator);
            descriptionField.SetTextWithoutNotify(Level.Description);
            notesField.SetTextWithoutNotify(Level.Notes);
            previewField.SetTextWithoutNotify(Level.Preview ?? "");
            world.Show(Level.Objects);
            RebuildRows();
            ShowSelection();
            RefreshHeader();
            FitView();
            if (problem != null) SetStatus(problem, true);
            else SetStatus(Model.IsNew ? "New level: add objects, give it a name, then Save." : $"Opened {file}.json.", false);
        }

        // ---- Level fields ----

        private void LevelText(InputField field, Action<string> apply) => field.onValueChanged.AddListener(value => { apply(value); Changed(); });

        private void WarnIfMissingArt(string key)
        {
            if (key != null && (!art || !art.TryGet(key, out _)))
                SetStatus($"\"{key}\" is not in the Art Library yet. It is saved with the level but not drawn.", false);
        }

        // ---- Objects ----

        public void AddObject()
        {
            var item = Model.Add(world.ScreenToWorld(VisibleScreenRect().center));
            world.Refresh(item, Level.Objects.Count - 1);
            AddRow(item);
            Select(item.Id);
            Changed();
            SetStatus($"Added object #{item.Id}. Drag it, or type its position and size.", false);
        }

        public void DeleteSelected()
        {
            var item = Model.Selected;
            if (item == null) return;
            Model.Remove(item.Id);
            world.Remove(item.Id);
            if (rows.TryGetValue(item.Id, out var row)) { rows.Remove(item.Id); row.gameObject.SetActive(false); Destroy(row.gameObject); }
            objectsEmpty.gameObject.SetActive(Level.Objects.Count == 0);
            Select(null);
            Changed();
            SetStatus($"Deleted object #{item.Id}.", false);
        }

        public void Select(int? id)
        {
            Model.Select(id);
            world.Select(Model.Selected);
            ShowSelection();
            foreach (var pair in rows) pair.Value.targetGraphic.color = pair.Key == Model.SelectedId ? SelectedRowColor : RowColor;
        }

        private void OnObjectPressed(int id) => Select(id);
        private void OnBackgroundClicked() => Select(null);

        private void OnObjectDragged(int id, Vector2 position)
        {
            var item = Model.Find(id);
            if (item == null || item.Position == position) return;
            item.Position = position;
            ObjectChanged(item);
        }

        private void ObjectNumber(InputField field, string label, bool positive, Func<LevelObject, float> read, Action<LevelObject, float> write)
        {
            field.onEndEdit.AddListener(text =>
            {
                var item = Model.Selected;
                if (item == null) return;
                if (!TryNumber(text, out var value) || positive && value <= 0)
                {
                    SetStatus(positive ? $"{label} must be a number greater than 0." : $"{label} must be a number.", true);
                    field.SetTextWithoutNotify(Format(read(item)));
                    return;
                }
                field.SetTextWithoutNotify(Format(value));
                if (value == read(item)) return;
                write(item, value);
                ObjectChanged(item);
            });
        }

        private void EditColour(string text)
        {
            var item = Model.Selected;
            if (item == null) return;
            var hex = text.Trim();
            if (hex.Length > 0 && hex[0] != '#') hex = "#" + hex;
            if (!LevelFileReader.TryParseHex(hex, out var colour))
            {
                SetStatus("Colour must be a hex code such as #FF0073, or #FF007380 to make it see-through.", true);
                colourField.SetTextWithoutNotify(LevelFileWriter.Hex(item.Colour));
                return;
            }
            colourField.SetTextWithoutNotify(LevelFileWriter.Hex(colour));
            if (LevelFileWriter.Hex(colour) == LevelFileWriter.Hex(item.Colour)) return;
            item.Colour = colour;
            ObjectChanged(item);
        }

        private void EditArt(string text)
        {
            var item = Model.Selected;
            if (item == null) return;
            var key = Key(text);
            artField.SetTextWithoutNotify(key ?? "");
            if (key == item.Art) return;
            item.Art = key;
            ObjectChanged(item);
            WarnIfMissingArt(key);
        }

        private void ObjectChanged(LevelObject item)
        {
            world.Refresh(item, Model.IndexOf(item.Id));
            if (item.Id == Model.SelectedId) { world.Select(item); ShowSelection(); }
            UpdateRow(item);
            Changed();
        }

        private void ShowSelection()
        {
            var item = Model.Selected;
            selectionEmpty.gameObject.SetActive(item == null);
            selectionFields.SetActive(item != null);
            if (item == null) return;
            objectTitle.text = $"Object #{item.Id}";
            xField.SetTextWithoutNotify(Format(item.Position.x));
            yField.SetTextWithoutNotify(Format(item.Position.y));
            widthField.SetTextWithoutNotify(Format(item.Scale.x));
            heightField.SetTextWithoutNotify(Format(item.Scale.y));
            colourField.SetTextWithoutNotify(LevelFileWriter.Hex(item.Colour));
            colourSwatch.color = item.Colour;
            artField.SetTextWithoutNotify(item.Art ?? "");
        }

        // ---- Object list ----

        private void RebuildRows()
        {
            foreach (var row in rows.Values) { row.gameObject.SetActive(false); Destroy(row.gameObject); }
            rows.Clear();
            foreach (var item in Level.Objects) AddRow(item);
            objectsEmpty.gameObject.SetActive(Level.Objects.Count == 0);
        }

        private void AddRow(LevelObject item)
        {
            var row = Instantiate(rowTemplate, objectRows);
            int id = item.Id;
            row.onClick.AddListener(() => Select(id));
            row.targetGraphic.color = RowColor;
            rows[id] = row;
            UpdateRow(item);
            objectsEmpty.gameObject.SetActive(false);
        }

        private void UpdateRow(LevelObject item)
        {
            if (!rows.TryGetValue(item.Id, out var row)) return;
            row.name = "ObjectRow" + item.Id;
            row.transform.Find("Swatch").GetComponent<Image>().color = item.Colour;
            row.transform.Find("Label").GetComponent<Text>().text = RowText(item);
        }

        /// <summary>One object-list row: id, position, size and art key.</summary>
        public static string RowText(LevelObject item) =>
            $"#{item.Id}   at ({Format(item.Position.x)}, {Format(item.Position.y)})   size {Format(item.Scale.x)} × {Format(item.Scale.y)}"
            + (item.Art != null ? $"   art: {item.Art}" : "");

        // ---- Saving and leaving ----

        /// <summary>Checks the level, then writes it to its file. Returns false, with the reason in the status line, when nothing was saved.</summary>
        public bool Save()
        {
            var name = Level.Name.Trim();
            if (name.Length == 0) { SetStatus("Give the level a name before saving.", true); return false; }
            if (!LevelStorage.CanSave) { SetStatus("Saving works in the Unity Editor only: level files are part of the project.", true); return false; }

            var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var saved = new LevelFile
            {
                FormatVersion = LevelFile.CurrentFormatVersion, Name = name, Description = Level.Description, Creator = Level.Creator.Trim(),
                Created = Level.Created.Trim().Length > 0 ? Level.Created : today, Updated = today, Notes = Level.Notes, Preview = Level.Preview,
                Objects = Level.Objects,
            };
            var json = LevelFileWriter.ToJson(saved);
            if (!LevelFileReader.TryRead(json, out _, out var errors)) { SetStatus("Can't save: " + errors[0], true); return false; }

            var file = Model.FileName ?? LevelStorage.NewFileName(name);
            try { LevelStorage.Save(file, json); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            { SetStatus($"Couldn't save {file}.json: {e.Message}", true); return false; }

            Level.FormatVersion = saved.FormatVersion; Level.Created = saved.Created; Level.Updated = saved.Updated;
            Model.MarkSaved(file);
            LevelEditorSession.Edit(file);
            leaveRequested = false;
            RefreshHeader();
            SetStatus($"Saved {file}.json.", false);
            return true;
        }

        private void Back()
        {
            if (Model.Dirty && !leaveRequested)
            {
                leaveRequested = true;
                SetStatus("You have unsaved changes. Press Back again to leave without saving.", true);
                return;
            }
            navigator.OpenLevelEditorMenu();
        }

        private void Changed()
        {
            Model.MarkChanged();
            leaveRequested = false;
            RefreshHeader();
        }

        private void RefreshHeader() =>
            fileName.text = Model.IsNew ? "New level (not saved yet)" : Model.FileName + ".json" + (Model.Dirty ? "  ·  unsaved changes" : "");

        private void SetStatus(string text, bool error) { status.text = text; status.color = error ? ErrorColor : MutedColor; }

        // ---- View ----

        /// <summary>Fits every object into the visible part of the screen, or shows the origin when there are none.</summary>
        public void FitView()
        {
            Canvas.ForceUpdateCanvases();
            world.Frame(Model.Bounds(), VisibleScreenRect());
        }

        private Rect VisibleScreenRect()
        {
            var corners = new Vector3[4];
            worldViewport.GetWorldCorners(corners);
            var canvas = worldViewport.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // ---- Text helpers ----

        public static string Format(float value) => LevelFileWriter.Number(value);

        public static bool TryNumber(string text, out float value) =>
            float.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);

        private static string Key(string text) { var key = (text ?? "").Trim(); return key.Length == 0 ? null : key; }
    }
}
