using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static MotionCommotion.Editor.LevelEditorAuthoringKit;

namespace MotionCommotion.Editor
{
    /// <summary>
    /// One-time authoring of the Level Editor menu, following docs/architecture/scene-ownership.md. It creates the LevelListRow and
    /// LevelEditorMenuUI prefabs and lays out LevelEditorMenu.unity as Systems / UI / Input / Audio, copying Input and Audio from Title.
    /// It refuses to run once the prefabs exist: edit the prefabs and scene in the Inspector instead.
    /// Run with -executeMethod MotionCommotion.Editor.LevelEditorMenuAuthoring.Run.
    /// </summary>
    public static class LevelEditorMenuAuthoring
    {
        private const string RowPath = "Assets/Prefabs/UI/LevelListRow.prefab", MenuPath = "Assets/Prefabs/UI/LevelEditorMenuUI.prefab";

        public static void Run()
        {
            Begin(RowPath, MenuPath);
            var row = SavePrefab(BuildRow(), RowPath);
            var menu = SavePrefab(BuildMenu(row.GetComponent<Button>()), MenuPath);
            BuildScene("LevelEditorMenu", menu, null, (ui, navigation, root) => Set(ui.GetComponent<LevelEditorMenuScreen>(), "navigator", navigation));
            AssetDatabase.SaveAssets();
            Debug.Log("Level Editor menu authored.");
        }

        private static GameObject BuildRow()
        {
            var row = UiFactory.Rect("LevelListRow", null);
            var image = row.gameObject.AddComponent<Image>(); image.color = Color.white;
            var button = row.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            var layout = UiFactory.Horizontal(row, 14); layout.childAlignment = TextAnchor.MiddleLeft; layout.padding = new RectOffset(0, 12, 0, 0);
            UiFactory.Height(row.gameObject, LevelEditorMenuScreen.RowHeight);
            var number = UiFactory.Text("Number", row, UiFont, "1", 20); number.alignment = TextAnchor.MiddleCenter;
            var numberLayout = number.gameObject.AddComponent<LayoutElement>(); numberLayout.minWidth = numberLayout.preferredWidth = LevelEditorMenuScreen.NumberColumnWidth; numberLayout.flexibleWidth = 0;
            var title = UiFactory.Text("Name", row, UiFont, "Level name", 20); title.alignment = TextAnchor.MiddleLeft; title.verticalOverflow = VerticalWrapMode.Truncate;
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var line = UiFactory.Rect("Separator", row); line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            line.anchorMin = Vector2.zero; line.anchorMax = new Vector2(1, 0); line.pivot = new Vector2(.5f, 0); line.offsetMin = Vector2.zero; line.offsetMax = new Vector2(0, 1);
            var lineImage = line.gameObject.AddComponent<Image>(); lineImage.color = Rule; lineImage.raycastTarget = false;
            row.gameObject.AddComponent<ButtonFeedback>();
            return row.gameObject;
        }

        private static GameObject BuildMenu(Button rowTemplate)
        {
            var root = CanvasRoot("LevelEditorMenuUI");
            var view = Panel("MenuView", root, Vector2.zero, Vector2.one);
            Heading(view);
            var back = BackButton(view, new Vector2(50, -48));

            // Left: level list with a narrow number column and a header row.
            const float number = LevelEditorMenuScreen.NumberColumnWidth, header = 52;
            var list = Box("LevelList", view, new Vector2(.06f, .05f), new Vector2(.47f, .87f));
            var head = UiFactory.Rect("Header", list); head.anchorMin = new Vector2(0, 1); head.anchorMax = Vector2.one; head.pivot = new Vector2(.5f, 1); head.anchoredPosition = Vector2.zero; head.sizeDelta = new Vector2(0, header);
            var hash = Label("NumberHeading", head, "#", 22, TextAnchor.MiddleCenter);
            hash.rectTransform.anchorMin = Vector2.zero; hash.rectTransform.anchorMax = new Vector2(0, 1); hash.rectTransform.pivot = new Vector2(0, .5f); hash.rectTransform.anchoredPosition = Vector2.zero; hash.rectTransform.sizeDelta = new Vector2(number, 0);
            var levelHeading = Label("LevelHeading", head, "Level", 22, TextAnchor.MiddleLeft); Anchor(levelHeading.rectTransform, Vector2.zero, Vector2.one); levelHeading.rectTransform.offsetMin = new Vector2(number + 14, 0);
            Line("HeaderLine", list, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -header - 2), new Vector2(0, -header));
            var scrollRect = UiFactory.Rect("Rows", list); Anchor(scrollRect, Vector2.zero, Vector2.one); scrollRect.offsetMax = new Vector2(0, -header - 2);
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28;
            var viewport = UiFactory.Rect("Viewport", scrollRect); Anchor(viewport, Vector2.zero, Vector2.one); viewport.gameObject.AddComponent<RectMask2D>(); viewport.gameObject.AddComponent<Image>().color = Color.clear;
            var content = UiFactory.Rect("Content", viewport); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            UiFactory.Vertical(content, 0, 0); content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content;
            var empty = Label("EmptyList", scrollRect, "No levels yet", 20, TextAnchor.UpperLeft); empty.color = Muted;
            Anchor(empty.rectTransform, Vector2.zero, Vector2.one); empty.rectTransform.offsetMin = new Vector2(number + 14, 0); empty.rectTransform.offsetMax = new Vector2(-12, -16); empty.gameObject.SetActive(false);
            Line("NumberColumnLine", list, Vector2.zero, new Vector2(0, 1), new Vector2(number, 0), new Vector2(number + 2, 0));

            // Top right: level description and preview.
            var details = Box("Description", view, new Vector2(.51f, .47f), new Vector2(.94f, .87f));
            var name = Label("LevelName", details, "", 30, TextAnchor.MiddleLeft); name.verticalOverflow = VerticalWrapMode.Truncate; Anchor(name.rectTransform, new Vector2(.04f, .8f), new Vector2(.96f, .96f));
            var frame = Panel("PreviewFrame", details, new Vector2(.04f, .07f), new Vector2(.42f, .76f)); frame.GetComponent<Image>().color = new Color(.94f, .95f, .96f);
            var frameLine = frame.gameObject.AddComponent<Outline>(); frameLine.effectColor = new Color(.6f, .6f, .6f); frameLine.effectDistance = new Vector2(1, -1);
            var previewRect = UiFactory.Rect("Preview", frame); Anchor(previewRect, Vector2.zero, Vector2.one); previewRect.offsetMin = new Vector2(6, 6); previewRect.offsetMax = new Vector2(-6, -6);
            var preview = previewRect.gameObject.AddComponent<Image>(); preview.preserveAspect = true; preview.raycastTarget = false; preview.enabled = false;
            var previewEmpty = Label("PreviewEmpty", frame, "No preview", 16, TextAnchor.MiddleCenter); previewEmpty.color = Muted;
            Anchor(previewEmpty.rectTransform, Vector2.zero, Vector2.one); previewEmpty.rectTransform.offsetMin = new Vector2(10, 0); previewEmpty.rectTransform.offsetMax = new Vector2(-10, 0);
            var description = Label("DescriptionText", details, "", 18, TextAnchor.UpperLeft); description.verticalOverflow = VerticalWrapMode.Truncate; Anchor(description.rectTransform, new Vector2(.46f, .07f), new Vector2(.96f, .76f));

            // Bottom right: creator info and level editor access.
            var creatorBox = Box("CreatorInfo", view, new Vector2(.51f, .05f), new Vector2(.71f, .43f));
            Anchor(Label("Heading", creatorBox, "Creator", 24, TextAnchor.MiddleLeft).rectTransform, new Vector2(.07f, .8f), new Vector2(.93f, .95f));
            var creator = Label("CreatorText", creatorBox, "", 18, TextAnchor.UpperLeft); creator.verticalOverflow = VerticalWrapMode.Truncate; Anchor(creator.rectTransform, new Vector2(.07f, .06f), new Vector2(.93f, .77f));
            var editorBox = Box("LevelEditorAccess", view, new Vector2(.74f, .05f), new Vector2(.94f, .43f));
            Anchor(Label("Heading", editorBox, "Editor", 24, TextAnchor.MiddleLeft).rectTransform, new Vector2(.07f, .8f), new Vector2(.93f, .95f));
            var actions = UiFactory.Rect("Actions", editorBox); Anchor(actions, new Vector2(.08f, .1f), new Vector2(.92f, .72f));
            UiFactory.Vertical(actions, 0, 16).childAlignment = TextAnchor.MiddleCenter;
            var edit = TextButton("EditSelected", actions, "Edit selected level"); var create = TextButton("NewLevel", actions, "New level");

            var screen = root.gameObject.AddComponent<LevelEditorMenuScreen>();
            Set(screen, "rowTemplate", rowTemplate); Set(screen, "art", AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/Data/Art/ArtLibrary.asset"));
            Set(screen, "rows", content); Set(screen, "emptyList", empty); Set(screen, "levelName", name); Set(screen, "description", description);
            Set(screen, "previewEmpty", previewEmpty); Set(screen, "creator", creator); Set(screen, "preview", preview);
            Set(screen, "back", back); Set(screen, "editSelected", edit); Set(screen, "newLevel", create);
            return root.gameObject;
        }
    }
}
