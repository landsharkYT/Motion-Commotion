using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MotionCommotion.Editor
{
    /// <summary>Shared building blocks for the one-time Level Editor authoring steps. Not a UI generator: nothing calls it after authoring.</summary>
    internal static class LevelEditorAuthoringKit
    {
        public static readonly Color Ink = new Color(.12f, .13f, .14f), Muted = new Color(.45f, .47f, .5f), Rule = new Color(.85f, .86f, .87f);
        public static Font UiFont { get; private set; }

        public static void Begin(params string[] mustNotExist)
        {
            foreach (var path in mustNotExist)
                if (AssetDatabase.LoadMainAssetAtPath(path)) throw new InvalidOperationException(path + " already exists. Edit it in the Inspector instead of re-running this one-time authoring step.");
            UiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/DejaVuSans.ttf") ?? throw new InvalidOperationException("Assets/Fonts/DejaVuSans.ttf is missing.");
            // Prefab contents are assembled in a throwaway scene and destroyed once saved as prefabs.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>
        /// Builds Assets/Scenes/Application/{name}.unity as Systems / [content] / UI / Input / Audio, copying Input and Audio from Title.
        /// Unity refuses to create a scene next to an unsaved one, so the scene is created on its own and Title is opened beside it
        /// only to copy those two objects; Title is closed without saving.
        /// </summary>
        public static void BuildScene(string name, GameObject uiPrefab, Action<Transform> addContent, Action<GameObject, SceneNavigator, Transform> bind)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject(name);
            var navigation = Child("Navigation", Child("Systems", root.transform)).gameObject.AddComponent<SceneNavigator>();
            addContent?.Invoke(root.transform);
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab, Child("UI", root.transform)); ui.name = "Canvas";
            var title = EditorSceneManager.OpenScene("Assets/Scenes/Application/Title.unity", OpenSceneMode.Additive);
            var titleRoot = title.GetRootGameObjects().Single(x => x.name == "Title").transform;
            var inputCopy = Object.Instantiate(titleRoot.Find("Input").gameObject, root.transform); inputCopy.name = "Input";
            var audioCopy = Object.Instantiate(titleRoot.Find("Audio").gameObject, root.transform); audioCopy.name = "Audio";
            if (title.isDirty) throw new InvalidOperationException("Title was modified during authoring; it has not been saved.");
            EditorSceneManager.CloseScene(title, true);
            if (root.scene != scene || inputCopy.scene != scene) throw new InvalidOperationException(name + " objects were created outside the new scene.");
            var feedback = audioCopy.GetComponent<FeedbackAudio>();
            bind(ui, navigation, root.transform);
            var scope = ui.GetComponent<UiTemplateScope>(); if (scope) Set(scope, "Audio", feedback);
            foreach (var button in ui.GetComponentsInChildren<ButtonFeedback>(true)) Set(button, "audioFeedback", feedback);
            if (!EditorSceneManager.SaveScene(scene, "Assets/Scenes/Application/" + name + ".unity")) throw new InvalidOperationException("Could not save " + name);
        }

        public static GameObject SavePrefab(GameObject root, string path)
        {
            var asset = PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
            Object.DestroyImmediate(root);
            if (!saved || !asset) throw new InvalidOperationException("Could not save " + path);
            return asset;
        }

        public static RectTransform CanvasRoot(string name)
        {
            var root = UiFactory.Rect(name, null);
            root.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1440, 900); scaler.matchWidthOrHeight = .5f;
            root.gameObject.AddComponent<GraphicRaycaster>();
            root.gameObject.AddComponent<UiTemplateScope>().Templates = AssetDatabase.LoadAssetAtPath<UiTemplates>("Assets/Settings/Gameplay/UITemplates.asset");
            return root;
        }
        public static Transform Child(string name, Transform parent) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
        public static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max)
        { var rect = UiFactory.Rect(name, parent); Anchor(rect, min, max); rect.gameObject.AddComponent<Image>().color = Color.white; return rect; }
        public static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var box = Panel(name, parent, min, max);
            var outline = box.gameObject.AddComponent<Outline>(); outline.effectColor = Color.black; outline.effectDistance = new Vector2(2, -2); return box;
        }
        public static Text Label(string name, Transform parent, string text, int size, TextAnchor alignment)
        { var label = UiFactory.Text(name, parent, UiFont, text, size); label.alignment = alignment; return label; }
        public static void Heading(Transform view)
        { Anchor(Label("Heading", view, "Level Editor", 42, TextAnchor.MiddleCenter).rectTransform, new Vector2(.2f, .89f), new Vector2(.8f, .99f)); }
        /// <summary>The chevron Back button, centred <paramref name="fromTopLeft"/> pixels from its parent's top-left corner.</summary>
        public static Button BackButton(Transform parent, Vector2 fromTopLeft)
        {
            var back = UiFactory.Button("Back", parent, UiFont, "", null); back.GetComponent<Image>().color = Color.clear; back.transition = Selectable.Transition.None;
            var rect = (RectTransform)back.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = fromTopLeft; rect.sizeDelta = new Vector2(50, 50);
            var icon = UiFactory.Rect("Icon", back.transform); UiFactory.Stretch(icon); icon.offsetMin = new Vector2(8, 8); icon.offsetMax = new Vector2(-8, -8);
            var graphic = icon.gameObject.AddComponent<ControlIcon>(); graphic.Kind = IconKind.Chevron; graphic.color = Ink; graphic.raycastTarget = false;
            back.gameObject.AddComponent<ButtonFeedback>(); return back;
        }
        public static Button TextButton(string name, Transform parent, string text, float height = 58, int fontSize = 20)
        {
            var button = UiFactory.Button(name, parent, UiFont, text, null); UiFactory.Height(button.gameObject, height);
            button.GetComponentInChildren<Text>().fontSize = fontSize; button.gameObject.AddComponent<ButtonFeedback>(); return button;
        }
        public static void Line(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var line = UiFactory.Rect(name, parent); line.anchorMin = anchorMin; line.anchorMax = anchorMax; line.offsetMin = offsetMin; line.offsetMax = offsetMax;
            var image = line.gameObject.AddComponent<Image>(); image.color = Color.black; image.raycastTarget = false;
        }
        public static void Anchor(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        public static void Set(Object target, string field, Object value)
        {
            var data = new SerializedObject(target); var property = data.FindProperty(field) ?? throw new InvalidOperationException($"{target.GetType().Name} has no field {field}");
            property.objectReferenceValue = value; data.ApplyModifiedPropertiesWithoutUndo();
            if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
