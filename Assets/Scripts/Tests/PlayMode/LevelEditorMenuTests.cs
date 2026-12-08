using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class LevelEditorMenuTests
    {
        private LevelEditorMenuScreen screen;

        private static T Named<T>(string name) where T : Component
        {
            var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name == name).ToArray();
            Assert.That(found.Length, Is.EqualTo(1), $"Expected exactly one {typeof(T).Name} named {name}");
            return found[0];
        }
        private static Text Label(string name) => Named<Text>(name);
        private static Button[] Rows() => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Row")).OrderBy(x => x.transform.GetSiblingIndex()).ToArray();

        /// <summary>A real pointer click: ignored, like a player's click, when the button is disabled or hidden.</summary>
        private static void Click(Button button)
        { ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler); }

        private static IEnumerator WaitForScene(string name)
        {
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            yield return null; yield return null;
        }

        private static LoadedLevelFile Level(string fileName, string json)
        {
            Assert.That(LevelFileReader.TryRead(json, out var level, out var errors), Is.True, string.Join("\n", errors));
            return new LoadedLevelFile { FileName = fileName, Level = level, Errors = errors };
        }
        private static string Json(string name, string extra = "") => "{\"formatVersion\":1,\"name\":\"" + name + "\"," + extra + "\"objects\":[]}";
        private static LoadedLevelFile Broken(string fileName, params string[] errors) => new LoadedLevelFile { FileName = fileName, Level = null, Errors = errors };

        [UnitySetUp] public IEnumerator SetUp()
        {
            LevelEditorSession.Clear();
            yield return SceneManager.LoadSceneAsync("LevelEditorMenu"); yield return null;
            screen = Object.FindFirstObjectByType<LevelEditorMenuScreen>();
            Assert.That(screen, Is.Not.Null);
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            LevelEditorSession.Clear(); SceneNavigator.SelectOnEntry = false;
            yield return SceneManager.LoadSceneAsync("LevelEditor");
        }

        [UnityTest] public IEnumerator ListsEveryProjectLevelFileAndSelectsTheFirst()
        {
            var files = LevelFileReader.LoadAll();
            Assert.That(files, Is.Not.Empty);
            Assert.That(screen.Levels.Select(x => x.FileName), Is.EqualTo(files.Select(x => x.FileName)));
            var rows = Rows();
            Assert.That(rows.Length, Is.EqualTo(files.Count));
            for (int i = 0; i < rows.Length; i++)
            {
                Assert.That(rows[i].transform.Find("Number").GetComponent<Text>().text, Is.EqualTo((i + 1).ToString()));
                Assert.That(rows[i].transform.Find("Name").GetComponent<Text>().text, Is.EqualTo(files[i].Level.Name));
            }
            Assert.That(screen.SelectedIndex, Is.Zero);
            Assert.That(Label("LevelName").text, Is.EqualTo(files[0].Level.Name));
            Assert.That(Named<Button>("EditSelected").interactable, Is.True);
            Assert.That(Label("EmptyList").gameObject.activeInHierarchy, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(rows[0].gameObject));
            yield return null;
        }

        [UnityTest] public IEnumerator RowsShowDescriptionPreviewCreatorAndErrors()
        {
            screen.Show(new[]
            {
                Level("alpha", Json("Alpha", "\"description\":\"First level\",\"creator\":\"Ada\",\"created\":\"2026-01-01\",\"notes\":\"Hi\",")),
                Level("beta", Json("Beta", "\"preview\":\"missing_art\",")),
                Broken("Broken", "objects[0]: \"id\" is required."),
            });
            yield return null;
            var rows = Rows();
            Assert.That(rows.Length, Is.EqualTo(3), "Old rows must be removed when the list is replaced");
            Assert.That(rows[2].transform.Find("Name").GetComponent<Text>().text, Does.Contain("Broken.json").And.Contain("can't be read"));

            Click(rows[1]);
            Assert.That(screen.SelectedIndex, Is.EqualTo(1));
            Assert.That(Label("LevelName").text, Is.EqualTo("Beta"));
            Assert.That(Label("DescriptionText").text, Is.EqualTo("No description."));
            Assert.That(Label("CreatorText").text, Is.EqualTo("Unknown creator"));
            Assert.That(Named<Image>("Preview").enabled, Is.False);
            Assert.That(Label("PreviewEmpty").gameObject.activeInHierarchy, Is.True);
            Assert.That(Label("PreviewEmpty").text, Does.Contain("missing_art"));
            Assert.That(rows[1].targetGraphic.color, Is.Not.EqualTo(Color.white), "Selected row is highlighted");
            Assert.That(rows[0].targetGraphic.color, Is.EqualTo(Color.white));

            Click(rows[0]);
            Assert.That(Label("DescriptionText").text, Is.EqualTo("First level"));
            Assert.That(Label("CreatorText").text, Is.EqualTo("Ada\nCreated: 2026-01-01\n\nHi"));
            Assert.That(Label("PreviewEmpty").text, Is.EqualTo("No preview"));
            Assert.That(Named<Button>("EditSelected").interactable, Is.True);

            Click(rows[2]);
            Assert.That(Label("LevelName").text, Is.EqualTo("Broken.json"));
            Assert.That(Label("DescriptionText").text, Does.Contain("can't be read").And.Contain("objects[0]: \"id\" is required."));
            Assert.That(Named<Button>("EditSelected").interactable, Is.False, "A broken file cannot be opened in the editor");
            Click(Named<Button>("EditSelected")); yield return null;
            Assert.That(LevelEditorSession.HasRequest, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("LevelEditorMenu"));
        }

        [UnityTest] public IEnumerator PreviewShowsArtLibrarySprite()
        {
            var texture = new Texture2D(4, 4); var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.one * .5f); sprite.name = "test_preview";
            var library = ScriptableObject.CreateInstance<ArtLibrary>(); library.Sprites = new[] { sprite };
            typeof(LevelEditorMenuScreen).GetField("art", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(screen, library);
            try
            {
                screen.Show(new[] { Level("art", Json("Art", "\"preview\":\"test_preview\",")) }); yield return null;
                Assert.That(Named<Image>("Preview").enabled, Is.True);
                Assert.That(Named<Image>("Preview").sprite, Is.SameAs(sprite));
                Assert.That(Label("PreviewEmpty").gameObject.activeInHierarchy, Is.False);
            }
            finally { Object.Destroy(sprite); Object.Destroy(texture); Object.Destroy(library); }
        }

        [UnityTest] public IEnumerator EmptyListOffersOnlyNewLevel()
        {
            screen.Show(new LoadedLevelFile[0]); yield return null;
            Assert.That(Rows(), Is.Empty);
            Assert.That(Label("EmptyList").gameObject.activeInHierarchy, Is.True);
            Assert.That(Label("LevelName").text, Is.EqualTo("No level selected"));
            Assert.That(Named<Button>("EditSelected").interactable, Is.False);
            Assert.That(Named<Button>("NewLevel").interactable, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(Named<Button>("NewLevel").gameObject));
        }

        [UnityTest] public IEnumerator EditSelectedOpensEditorWithThatFileAndBackReturns()
        {
            screen.Show(new[] { Level("first", Json("First")), Level("second", Json("Second")) }); yield return null;
            Click(Rows()[1]); Click(Named<Button>("EditSelected"));
            yield return WaitForScene("LevelEditor");
            Assert.That(LevelEditorSession.HasRequest, Is.True); Assert.That(LevelEditorSession.IsNewLevel, Is.False);
            Assert.That(LevelEditorSession.FileName, Is.EqualTo("second"));
            Assert.That(Label("Status").text, Does.Contain("second.json"), "the editor reports the requested file, which this test never wrote");
            Click(Named<Button>("Back"));
            yield return WaitForScene("LevelEditorMenu");
            Assert.That(Object.FindFirstObjectByType<LevelEditorMenuScreen>(), Is.Not.Null);
        }

        [UnityTest] public IEnumerator NewLevelOpensEditorForANewLevel()
        {
            Click(Named<Button>("NewLevel"));
            yield return WaitForScene("LevelEditor");
            Assert.That(LevelEditorSession.HasRequest, Is.True); Assert.That(LevelEditorSession.IsNewLevel, Is.True);
            Assert.That(LevelEditorSession.FileName, Is.Null);
            Assert.That(Label("FileName").text, Is.EqualTo("New level (not saved yet)"));
        }

        [UnityTest] public IEnumerator BackReturnsToLevelSelect()
        {
            Click(Named<Button>("Back"));
            yield return WaitForScene("Title");
            Assert.That(Object.FindFirstObjectByType<TitleScreen>().IsSelection, Is.True);
        }

        [UnityTest] public IEnumerator LevelSelectButtonOpensThisMenu()
        {
            SceneNavigator.SelectOnEntry = false;
            yield return SceneManager.LoadSceneAsync("Title"); yield return null;
            Click(Named<Button>("Play")); yield return null;
            var open = Named<Button>("OpenLevelEditorMenu");
            Assert.That(open.interactable, Is.True); Assert.That(open.gameObject.activeInHierarchy, Is.True);
            Click(open);
            yield return WaitForScene("LevelEditorMenu");
        }

        [UnityTest] public IEnumerator LayoutFollowsTheWireframe()
        {
            screen.Show(Enumerable.Range(1, 30).Select(i => Level("level" + i, Json("Level " + i))).ToList());
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            Rect Box(string name)
            {
                var corners = new Vector3[4]; Named<RectTransform>(name).GetWorldCorners(corners);
                return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }
            Rect list = Box("LevelList"), details = Box("Description"), creator = Box("CreatorInfo"), editor = Box("LevelEditorAccess");
            Assert.That(list.xMax, Is.LessThan(details.xMin), "List is left of the description");
            Assert.That(details.yMin, Is.GreaterThan(creator.yMax), "Description is above creator info");
            Assert.That(details.yMin, Is.GreaterThan(editor.yMax), "Description is above editor access");
            Assert.That(creator.xMax, Is.LessThan(editor.xMin), "Creator info is left of editor access");
            Assert.That(list.yMax, Is.EqualTo(details.yMax).Within(1), "List and description tops align");
            Assert.That(list.yMin, Is.EqualTo(creator.yMin).Within(1), "List and bottom boxes align");
            Assert.That(editor.yMin, Is.EqualTo(creator.yMin).Within(1)); Assert.That(editor.yMax, Is.EqualTo(creator.yMax).Within(1));
            Assert.That(list.height, Is.GreaterThan(details.height));
            var number = Rows()[0].transform.Find("Number") as RectTransform;
            Assert.That(number.rect.width, Is.EqualTo(LevelEditorMenuScreen.NumberColumnWidth).Within(.5f), "Row numbers line up with the # column");
            var scroll = Named<ScrollRect>("Rows");
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height), "30 levels overflow and scroll");
            Assert.That(scroll.horizontal, Is.False);
        }
    }
}
