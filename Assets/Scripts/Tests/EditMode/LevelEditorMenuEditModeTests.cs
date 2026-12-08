using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MotionCommotion.Tests
{
    public sealed class LevelEditorMenuEditModeTests
    {
        [TearDown] public void TearDown() => LevelEditorSession.Clear();

        [Test]
        public void LevelEditorMenuIsAnEnabledBuildScene()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.That(scenes.Select(x => x.path), Is.EqualTo(new[]
            {
                "Assets/Scenes/Application/Title.unity", "Assets/Scenes/Application/InGame.unity", "Assets/Scenes/Application/LevelEditor.unity",
                "Assets/Scenes/Testing/Sandbox.unity", "Assets/Scenes/Application/LevelEditorMenu.unity",
            }));
            Assert.That(scenes.All(x => x.enabled), Is.True);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Application/LevelEditorMenu.unity"), Is.Not.Null);
        }

        [Test]
        public void LevelSelectOffersAnEnabledLevelEditorButton()
        {
            var ui = PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/TitleUI.prefab");
            try
            {
                var button = ui.transform.Find("SelectionView/OpenLevelEditorMenu").GetComponent<Button>();
                Assert.That(button.interactable, Is.True, "Players must be able to open the Level Editor menu");
            }
            finally { PrefabUtility.UnloadPrefabContents(ui); }
        }

        [TestCase("LevelEditorMenu", typeof(LevelEditorMenuScreen), "Assets/Prefabs/UI/LevelEditorMenuUI.prefab")]
        [TestCase("LevelEditor", typeof(LevelEditorScreen), "Assets/Prefabs/UI/LevelEditorUI.prefab")]
        public void ScenesFollowTheOwnershipLayout(string sceneName, Type screenType, string uiPrefab)
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Application/" + sceneName + ".unity", OpenSceneMode.Additive);
            try
            {
                var root = scene.GetRootGameObjects().Single(x => x.name == sceneName);
                Assert.That(root.GetComponents<MonoBehaviour>(), Is.Empty, "The scene root holds no scripts");
                Assert.That(root.transform.Find("Systems/Navigation").GetComponent<SceneNavigator>(), Is.Not.Null);
                var canvas = root.transform.Find("UI/Canvas").gameObject;
                Assert.That(PrefabUtility.IsAnyPrefabInstanceRoot(canvas), Is.True);
                Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(canvas), Is.EqualTo(uiPrefab));
                var screen = (MonoBehaviour)canvas.GetComponent(screenType); Assert.That(screen, Is.Not.Null);
                var data = new SerializedObject(screen); var property = data.GetIterator();
                while (property.Next(true))
                    // Only the screen's own fields: Unity's built-in m_ fields (m_Script, m_PrefabAsset, ...) are not wiring.
                    if (property.propertyType == SerializedPropertyType.ObjectReference && !property.name.StartsWith("m_") && property.depth == 0)
                        Assert.That(property.objectReferenceValue, Is.Not.Null, screenType.Name + "." + property.propertyPath);
                Assert.That(root.GetComponentsInChildren<AudioListener>(true).Length, Is.EqualTo(1));
                Assert.That(root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true).Length, Is.EqualTo(1));
                var audio = root.transform.Find("Audio").GetComponent<FeedbackAudio>(); Assert.That(audio, Is.Not.Null);
                foreach (var source in root.GetComponentsInChildren<AudioSource>(true)) { Assert.That(source.clip, Is.Null); Assert.That(source.playOnAwake, Is.False); }
                var feedback = root.GetComponentsInChildren<ButtonFeedback>(true);
                Assert.That(feedback, Is.Not.Empty);
                foreach (var button in feedback) Assert.That(new SerializedObject(button).FindProperty("audioFeedback").objectReferenceValue, Is.SameAs(audio), button.name);
                Assert.That(root.GetComponentsInChildren<Button>(true).All(x => x.GetComponent<ButtonFeedback>()), Is.True, "Every button gives audio feedback");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ListRowsComeFromTheAuthoredRowPrefab()
        {
            var row = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelListRow.prefab");
            Assert.That(row.GetComponent<Button>(), Is.Not.Null); Assert.That(row.GetComponent<ButtonFeedback>(), Is.Not.Null);
            Assert.That(row.transform.Find("Number").GetComponent<Text>(), Is.Not.Null); Assert.That(row.transform.Find("Name").GetComponent<Text>(), Is.Not.Null);
            var menu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelEditorMenuUI.prefab");
            Assert.That(new SerializedObject(menu.GetComponent<LevelEditorMenuScreen>()).FindProperty("rowTemplate").objectReferenceValue, Is.SameAs(row.GetComponent<Button>()));
            Assert.That(menu.GetComponent<UiTemplateScope>().Templates, Is.Not.Null);
        }

        [Test]
        public void SessionRecordsEditAndNewRequests()
        {
            Assert.That(LevelEditorSession.HasRequest, Is.False);
            LevelEditorSession.Edit("ramp");
            Assert.That(LevelEditorSession.HasRequest, Is.True); Assert.That(LevelEditorSession.IsNewLevel, Is.False); Assert.That(LevelEditorSession.FileName, Is.EqualTo("ramp"));
            LevelEditorSession.New();
            Assert.That(LevelEditorSession.IsNewLevel, Is.True); Assert.That(LevelEditorSession.FileName, Is.Null);
            LevelEditorSession.Clear();
            Assert.That(LevelEditorSession.HasRequest, Is.False);
            Assert.Throws<ArgumentException>(() => LevelEditorSession.Edit(" "));
            Assert.Throws<ArgumentException>(() => LevelEditorSession.Edit(null));
        }

        [Test]
        public void CreatorTextSkipsEmptyFields()
        {
            var level = new LevelFile();
            Assert.That(LevelEditorMenuScreen.CreatorText(level), Is.EqualTo("Unknown creator"));
            level.Creator = " Ada "; level.Updated = "2026-12-07";
            Assert.That(LevelEditorMenuScreen.CreatorText(level), Is.EqualTo("Ada\nUpdated: 2026-12-07"));
            level.Created = "2026-12-01"; level.Notes = "Uses ramps.";
            Assert.That(LevelEditorMenuScreen.CreatorText(level), Is.EqualTo("Ada\nCreated: 2026-12-01\nUpdated: 2026-12-07\n\nUses ramps."));
        }
    }
}
