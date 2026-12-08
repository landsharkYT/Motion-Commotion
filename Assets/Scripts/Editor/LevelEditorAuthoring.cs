using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static MotionCommotion.Editor.LevelEditorAuthoringKit;
using Object = UnityEngine.Object;

namespace MotionCommotion.Editor
{
    /// <summary>
    /// One-time authoring of the level editor, following docs/architecture/scene-ownership.md. It creates the editor's sprites,
    /// the LevelObject, LevelObjectRow and LevelEditorUI prefabs, and lays out LevelEditor.unity as
    /// Systems / World / Cameras / UI / Input / Audio. It refuses to run once the prefabs exist: edit them in the Inspector instead.
    /// Run with -executeMethod MotionCommotion.Editor.LevelEditorAuthoring.Run.
    /// </summary>
    public static class LevelEditorAuthoring
    {
        private const string UiPath = "Assets/Prefabs/UI/LevelEditorUI.prefab", RowPath = "Assets/Prefabs/UI/LevelObjectRow.prefab";
        private const string ObjectPath = "Assets/Prefabs/LevelEditor/LevelObject.prefab", Textures = "Assets/Textures/LevelEditor";
        private const float TopBarHeight = 64, PanelWidth = 430, LabelWidth = 96, FieldHeight = 34;
        private static readonly Color FieldColor = new Color(.97f, .975f, .98f), FieldLine = new Color(.72f, .74f, .77f);

        public static void Run()
        {
            Begin(UiPath, RowPath, ObjectPath);
            EnsureFolder(Textures); EnsureFolder("Assets/Prefabs/LevelEditor");
            var square = MakeSprite("Square", 4, 4, (x, y) => Color.white, FilterMode.Point, false, Vector4.zero);
            var grid = MakeSprite("Grid", 320, 64, GridPixel, FilterMode.Bilinear, true, Vector4.zero);
            var frame = MakeSprite("SelectionFrame", 32, 100, (x, y) => x < 4 || y < 4 || x > 27 || y > 27 ? Color.white : Color.clear, FilterMode.Bilinear, false, new Vector4(4, 4, 4, 4));

            var row = SavePrefab(BuildObjectRow(), RowPath);
            var shown = SavePrefab(BuildObjectView(square), ObjectPath);
            var ui = SavePrefab(BuildEditorUI(row.GetComponent<Button>()), UiPath);
            BuildScene("LevelEditor", ui, root => BuildWorld(root, shown.GetComponent<LevelObjectView>(), square, grid, frame), (instance, navigation, root) =>
            {
                var screen = instance.GetComponent<LevelEditorScreen>();
                Set(screen, "navigator", navigation);
                Set(screen, "world", root.Find("World").GetComponent<LevelEditorWorld>());
            });
            AssetDatabase.SaveAssets();
            Debug.Log("Level editor authored.");
        }

        // ---- Sprites ----

        /// <summary>A 5×5-unit grid tile: faint lines every unit, stronger lines every 5 units, centred on the unit boundaries.</summary>
        private static Color GridPixel(int x, int y)
        {
            bool Major(int p) => p <= 1 || p >= 318;
            bool Minor(int p) => p % 64 == 0 || p % 64 == 63;
            if (Major(x) || Major(y)) return new Color(.25f, .28f, .32f, .32f);
            if (Minor(x) || Minor(y)) return new Color(.25f, .28f, .32f, .14f);
            return Color.clear;
        }

        private static Sprite MakeSprite(string name, int size, float pixelsPerUnit, Func<int, int, Color> pixel, FilterMode filter, bool repeat, Vector4 border)
        {
            var path = $"{Textures}/{name}.png";
            if (File.Exists(path)) throw new InvalidOperationException(path + " already exists.");
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) texture.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit; importer.filterMode = filter; importer.mipmapEnabled = repeat;
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteBorder = border; settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new InvalidOperationException("Could not import " + path);
        }

        // ---- World ----

        private static GameObject BuildObjectView(Sprite square)
        {
            var go = new GameObject("LevelObject");
            var body = go.AddComponent<SpriteRenderer>(); body.sprite = square; body.sortingOrder = 10;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            Set(go.AddComponent<LevelObjectView>(), "body", body);
            return go;
        }

        private static void BuildWorld(Transform root, LevelObjectView objectTemplate, Sprite square, Sprite grid, Sprite frame)
        {
            var world = Child("World", root).gameObject.AddComponent<LevelEditorWorld>();
            var backdrop = Child("Backdrop", world.transform); backdrop.localPosition = new Vector3(0, 0, 1);
            backdrop.gameObject.AddComponent<BoxCollider2D>().size = new Vector2(100000, 100000);
            Set(backdrop.gameObject.AddComponent<LevelEditorBackdrop>(), "world", world);
            var gridRenderer = Child("Grid", world.transform).gameObject.AddComponent<SpriteRenderer>();
            gridRenderer.transform.localPosition = new Vector3(0, 0, .5f); gridRenderer.sprite = grid; gridRenderer.drawMode = SpriteDrawMode.Tiled;
            gridRenderer.tileMode = SpriteTileMode.Continuous; gridRenderer.size = new Vector2(400, 400); gridRenderer.sortingOrder = -10;
            Axis("XAxis", world.transform, square, new Vector3(400, .05f, 1));
            Axis("YAxis", world.transform, square, new Vector3(.05f, 400, 1));
            var objects = Child("Objects", world.transform);
            var selection = Child("SelectionFrame", world.transform).gameObject.AddComponent<SpriteRenderer>();
            selection.transform.localPosition = new Vector3(0, 0, -.5f); selection.sprite = frame; selection.drawMode = SpriteDrawMode.Sliced;
            selection.size = Vector2.one; selection.color = new Color(.1f, .55f, .95f); selection.sortingOrder = 30000; selection.gameObject.SetActive(false);

            var cameraObject = Child("EditorCamera", Child("Cameras", root)).gameObject;
            cameraObject.tag = "MainCamera"; cameraObject.transform.localPosition = new Vector3(0, 0, -10);
            var view = cameraObject.AddComponent<Camera>();
            view.orthographic = true; view.orthographicSize = LevelEditorWorld.DefaultZoom; view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.965f, .97f, .975f); view.nearClipPlane = .3f; view.farClipPlane = 100;
            cameraObject.AddComponent<Physics2DRaycaster>();

            Set(world, "view", view); Set(world, "objectTemplate", objectTemplate); Set(world, "objects", objects); Set(world, "selectionFrame", selection);
        }

        private static void Axis(string name, Transform parent, Sprite square, Vector3 scale)
        {
            var axis = Child(name, parent).gameObject.AddComponent<SpriteRenderer>();
            axis.transform.localPosition = new Vector3(0, 0, .4f); axis.transform.localScale = scale;
            axis.sprite = square; axis.color = new Color(.3f, .35f, .4f, .55f); axis.sortingOrder = -5;
        }

        // ---- Interface ----

        private static GameObject BuildObjectRow()
        {
            var row = UiFactory.Rect("LevelObjectRow", null);
            var image = row.gameObject.AddComponent<Image>(); image.color = Color.white;
            var button = row.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var layout = UiFactory.Horizontal(row, 10); layout.childAlignment = TextAnchor.MiddleLeft; layout.padding = new RectOffset(8, 8, 7, 7);
            UiFactory.Height(row.gameObject, 36);
            var swatch = UiFactory.Rect("Swatch", row).gameObject.AddComponent<Image>(); swatch.raycastTarget = false;
            var swatchLayout = swatch.gameObject.AddComponent<LayoutElement>(); swatchLayout.minWidth = swatchLayout.preferredWidth = 22; swatchLayout.flexibleWidth = 0;
            var outline = swatch.gameObject.AddComponent<Outline>(); outline.effectColor = FieldLine; outline.effectDistance = new Vector2(1, -1);
            var label = UiFactory.Text("Label", row, UiFont, "#0", 15); label.alignment = TextAnchor.MiddleLeft; label.verticalOverflow = VerticalWrapMode.Truncate; label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var line = UiFactory.Rect("Separator", row); line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            line.anchorMin = Vector2.zero; line.anchorMax = new Vector2(1, 0); line.pivot = new Vector2(.5f, 0); line.offsetMin = Vector2.zero; line.offsetMax = new Vector2(0, 1);
            var lineImage = line.gameObject.AddComponent<Image>(); lineImage.color = Rule; lineImage.raycastTarget = false;
            row.gameObject.AddComponent<ButtonFeedback>();
            return row.gameObject;
        }

        private static GameObject BuildEditorUI(Button rowTemplate)
        {
            var root = CanvasRoot("LevelEditorUI");

            // The level shows through wherever the top bar and side panel are not.
            var viewport = UiFactory.Rect("WorldViewport", root); Anchor(viewport, Vector2.zero, Vector2.one); viewport.offsetMax = new Vector2(-PanelWidth, -TopBarHeight);

            // Top bar: Back, title, file, status, Fit view, Save.
            var bar = Panel("TopBar", root, new Vector2(0, 1), Vector2.one); bar.offsetMin = new Vector2(0, -TopBarHeight);
            Line("TopBarLine", bar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));
            var back = BackButton(bar, new Vector2(42, -TopBarHeight / 2));
            var heading = Label("Heading", bar, "Level Editor", 28, TextAnchor.MiddleLeft); Place(heading.rectTransform, 80, 300);
            var file = Label("FileName", bar, "", 17, TextAnchor.MiddleLeft); file.color = Muted; file.verticalOverflow = VerticalWrapMode.Truncate; Place(file.rectTransform, 300, 660);
            var status = Label("Status", bar, "", 15, TextAnchor.MiddleRight); status.color = Muted; status.verticalOverflow = VerticalWrapMode.Truncate;
            Anchor(status.rectTransform, Vector2.zero, Vector2.one); status.rectTransform.offsetMin = new Vector2(680, 4); status.rectTransform.offsetMax = new Vector2(-292, -4);
            var save = BarButton("Save", bar, "Save", -20);
            var fit = BarButton("FitView", bar, "Fit view", -156);

            // Side panel: one scrolling column with the level's fields, the selected object and the object list.
            var panel = Panel("SidePanel", root, new Vector2(1, 0), Vector2.one); panel.offsetMin = new Vector2(-PanelWidth, 0); panel.offsetMax = new Vector2(0, -TopBarHeight);
            Line("SidePanelLine", panel, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(2, 0));
            var scrollRect = UiFactory.Rect("Scroll", panel); Anchor(scrollRect, Vector2.zero, Vector2.one); scrollRect.offsetMin = new Vector2(2, 0);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28;
            var scrollViewport = UiFactory.Rect("Viewport", scrollRect); Anchor(scrollViewport, Vector2.zero, Vector2.one); scrollViewport.gameObject.AddComponent<RectMask2D>(); scrollViewport.gameObject.AddComponent<Image>().color = Color.clear;
            var content = UiFactory.Rect("Content", scrollViewport); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            var column = UiFactory.Vertical(content, 20, 10); column.padding = new RectOffset(20, 20, 16, 24);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = scrollViewport; scroll.content = content;

            Section("LevelHeading", content, "Level");
            var name = Field(content, "Name", "NameField", "Level name (required)", InputField.LineType.SingleLine, InputField.ContentType.Standard);
            var creator = Field(content, "Creator", "CreatorField", "Your name", InputField.LineType.SingleLine, InputField.ContentType.Standard);
            var previewArt = Field(content, "Preview art", "PreviewField", "Art Library key (optional)", InputField.LineType.SingleLine, InputField.ContentType.Standard);
            var description = Field(content, "Description", "DescriptionField", "What the player has to do", InputField.LineType.MultiLineNewline, InputField.ContentType.Standard, 76);
            var notes = Field(content, "Notes", "NotesField", "Notes for other creators", InputField.LineType.MultiLineNewline, InputField.ContentType.Standard, 58);
            Divider(content, "SelectionDivider");

            Section("SelectionHeading", content, "Selected object");
            var selectionEmpty = Label("SelectionEmpty", content, "No object selected. Click an object in the level, or add one below.", 16, TextAnchor.UpperLeft); selectionEmpty.color = Muted;
            UiFactory.Height(selectionEmpty.gameObject, 44);
            var fields = UiFactory.Rect("SelectionFields", content); UiFactory.Vertical(fields, 0, 10);
            var objectTitle = Label("ObjectTitle", fields, "Object #0", 18, TextAnchor.MiddleLeft); UiFactory.Height(objectTitle.gameObject, 24);
            var (x, y) = Pair(fields, "Position", "X", "XField", "Y", "YField");
            var (width, height) = Pair(fields, "Size", "W", "WidthField", "H", "HeightField");
            var colourRow = Row(fields, "ColourRow", "Colour");
            var colour = InputBox(colourRow, "ColourField", "#RRGGBB", InputField.LineType.SingleLine, InputField.ContentType.Standard);
            var swatch = UiFactory.Rect("ColourSwatch", colourRow).gameObject.AddComponent<Image>(); swatch.raycastTarget = false;
            var swatchLayout = swatch.gameObject.AddComponent<LayoutElement>(); swatchLayout.minWidth = swatchLayout.preferredWidth = FieldHeight; swatchLayout.flexibleWidth = 0;
            var swatchLine = swatch.gameObject.AddComponent<Outline>(); swatchLine.effectColor = FieldLine; swatchLine.effectDistance = new Vector2(1, -1);
            var artKey = Field(fields, "Art", "ArtField", "Art Library key (optional)", InputField.LineType.SingleLine, InputField.ContentType.Standard);
            var delete = TextButton("DeleteObject", fields, "Delete object", 38, 16);
            fields.gameObject.SetActive(false);
            Divider(content, "ObjectsDivider");

            var objectsHeader = UiFactory.Rect("ObjectsHeader", content); UiFactory.Horizontal(objectsHeader, 10).childForceExpandWidth = false; UiFactory.Height(objectsHeader.gameObject, 36);
            var objectsHeading = Label("Heading", objectsHeader, "Objects", 22, TextAnchor.MiddleLeft); objectsHeading.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var add = TextButton("AddObject", objectsHeader, "Add object", 36, 16); var addLayout = add.GetComponent<LayoutElement>(); addLayout.minWidth = addLayout.preferredWidth = 140; addLayout.flexibleWidth = 0;
            var objectsEmpty = Label("ObjectsEmpty", content, "No objects yet. Press Add object.", 16, TextAnchor.UpperLeft); objectsEmpty.color = Muted; UiFactory.Height(objectsEmpty.gameObject, 24);
            var rows = UiFactory.Rect("ObjectRows", content); UiFactory.Vertical(rows, 0, 0);

            var screen = root.gameObject.AddComponent<LevelEditorScreen>();
            Set(screen, "art", AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/Data/Art/ArtLibrary.asset")); Set(screen, "worldViewport", viewport);
            Set(screen, "back", back); Set(screen, "save", save); Set(screen, "fitView", fit); Set(screen, "addObject", add); Set(screen, "deleteObject", delete);
            Set(screen, "fileName", file); Set(screen, "status", status); Set(screen, "selectionEmpty", selectionEmpty); Set(screen, "objectTitle", objectTitle); Set(screen, "objectsEmpty", objectsEmpty);
            Set(screen, "nameField", name); Set(screen, "creatorField", creator); Set(screen, "descriptionField", description); Set(screen, "notesField", notes); Set(screen, "previewField", previewArt);
            Set(screen, "xField", x); Set(screen, "yField", y); Set(screen, "widthField", width); Set(screen, "heightField", height); Set(screen, "colourField", colour); Set(screen, "artField", artKey);
            Set(screen, "colourSwatch", swatch); Set(screen, "selectionFields", fields.gameObject); Set(screen, "objectRows", rows); Set(screen, "rowTemplate", rowTemplate);
            return root.gameObject;
        }

        /// <summary>Stretches a top-bar element vertically and places it between two distances from the bar's left edge.</summary>
        private static void Place(RectTransform rect, float left, float right)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = new Vector2(0, 1); rect.offsetMin = new Vector2(left, 0); rect.offsetMax = new Vector2(right, 0); }

        private static Button BarButton(string name, Transform bar, string text, float right)
        {
            var button = TextButton(name, bar, text, 42, 17);
            var rect = (RectTransform)button.transform; rect.anchorMin = rect.anchorMax = new Vector2(1, .5f); rect.pivot = new Vector2(1, .5f);
            rect.anchoredPosition = new Vector2(right, 0); rect.sizeDelta = new Vector2(124, 42);
            return button;
        }

        private static void Section(string name, Transform parent, string text) => UiFactory.Height(Label(name, parent, text, 22, TextAnchor.MiddleLeft).gameObject, 30);

        private static void Divider(Transform parent, string name)
        {
            var line = UiFactory.Rect(name, parent).gameObject.AddComponent<Image>(); line.color = Rule; line.raycastTarget = false;
            UiFactory.Height(line.gameObject, 2);
        }

        /// <summary>A row with a fixed-width label on the left; the caller adds the inputs.</summary>
        private static RectTransform Row(Transform parent, string name, string label, float height = FieldHeight)
        {
            var row = UiFactory.Rect(name, parent); var layout = UiFactory.Horizontal(row, 8); layout.childForceExpandWidth = false;
            UiFactory.Height(row.gameObject, height);
            var text = Label("Label", row, label, 16, height > FieldHeight ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            var textLayout = text.gameObject.AddComponent<LayoutElement>(); textLayout.minWidth = textLayout.preferredWidth = LabelWidth; textLayout.flexibleWidth = 0;
            if (height > FieldHeight) text.rectTransform.offsetMax = new Vector2(0, -6);
            return row;
        }

        private static InputField Field(Transform parent, string label, string name, string placeholder, InputField.LineType lines, InputField.ContentType content, float height = FieldHeight)
            => InputBox(Row(parent, name.Replace("Field", "Row"), label, height), name, placeholder, lines, content);

        private static (InputField, InputField) Pair(Transform parent, string label, string firstLabel, string firstName, string secondLabel, string secondName)
        {
            var row = Row(parent, label + "Row", label);
            InputField Number(string axis, string name)
            {
                var small = Label(axis + "Label", row, axis, 15, TextAnchor.MiddleCenter); small.color = Muted;
                var smallLayout = small.gameObject.AddComponent<LayoutElement>(); smallLayout.minWidth = smallLayout.preferredWidth = 16; smallLayout.flexibleWidth = 0;
                return InputBox(row, name, "0", InputField.LineType.SingleLine, InputField.ContentType.DecimalNumber);
            }
            return (Number(firstLabel, firstName), Number(secondLabel, secondName));
        }

        private static InputField InputBox(Transform row, string name, string placeholder, InputField.LineType lines, InputField.ContentType content)
        {
            var rect = UiFactory.Rect(name, row);
            var image = rect.gameObject.AddComponent<Image>(); image.color = FieldColor;
            var outline = rect.gameObject.AddComponent<Outline>(); outline.effectColor = FieldLine; outline.effectDistance = new Vector2(1, -1);
            rect.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            bool multiLine = lines != InputField.LineType.SingleLine;
            var anchor = multiLine ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            var text = Label("Text", rect, "", 16, anchor); text.supportRichText = false; Inset(text.rectTransform, multiLine);
            var hint = Label("Placeholder", rect, placeholder, 16, anchor); hint.color = new Color(.6f, .62f, .65f); hint.fontStyle = FontStyle.Italic; Inset(hint.rectTransform, multiLine);
            var field = rect.gameObject.AddComponent<InputField>();
            field.targetGraphic = image; field.textComponent = text; field.placeholder = hint;
            field.lineType = lines; field.contentType = content;
            return field;
        }

        private static void Inset(RectTransform rect, bool multiLine)
        { Anchor(rect, Vector2.zero, Vector2.one); rect.offsetMin = new Vector2(8, multiLine ? 6 : 2); rect.offsetMax = new Vector2(-8, multiLine ? -6 : -2); }
    }
}
