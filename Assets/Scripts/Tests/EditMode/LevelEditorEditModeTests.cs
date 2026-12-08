using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    public sealed class LevelEditorEditModeTests
    {
        private string folder;

        [SetUp] public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "MotionCommotionLevelTests", System.Guid.NewGuid().ToString("N"));
            LevelStorage.Folder = folder;
        }

        [TearDown] public void TearDown()
        {
            LevelStorage.Folder = null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private static LevelFile Sample() => new LevelFile
        {
            FormatVersion = 1, Name = "Ramp \"Launch\"", Description = "Line one\nLine two — ünïcode", Creator = "Ada", Created = "2026-12-01",
            Updated = "2026-12-07", Notes = "Back\\slash", Preview = "ramp_preview",
            Objects =
            {
                new LevelObject { Id = 0, Position = new Vector2(0, -0.5f), Scale = new Vector2(4, 1), Colour = new Color32(74, 79, 84, 255) },
                new LevelObject { Id = 7, Position = new Vector2(8.25f, 0.1f), Scale = new Vector2(0.3f, 2), Colour = new Color32(255, 0, 115, 128), Art = "crate_wood" },
            },
        };

        [Test]
        public void WrittenLevelsReadBackUnchanged()
        {
            var level = Sample();
            Assert.That(LevelFileReader.TryRead(LevelFileWriter.ToJson(level), out var read, out var errors), Is.True, string.Join("\n", errors));
            Assert.That(read.Name, Is.EqualTo(level.Name)); Assert.That(read.Description, Is.EqualTo(level.Description));
            Assert.That(read.Creator, Is.EqualTo("Ada")); Assert.That(read.Created, Is.EqualTo("2026-12-01")); Assert.That(read.Updated, Is.EqualTo("2026-12-07"));
            Assert.That(read.Notes, Is.EqualTo("Back\\slash")); Assert.That(read.Preview, Is.EqualTo("ramp_preview"));
            Assert.That(read.Objects.Count, Is.EqualTo(2));
            for (int i = 0; i < 2; i++)
            {
                Assert.That(read.Objects[i].Id, Is.EqualTo(level.Objects[i].Id));
                Assert.That(read.Objects[i].Position, Is.EqualTo(level.Objects[i].Position), "positions must round-trip exactly");
                Assert.That(read.Objects[i].Scale, Is.EqualTo(level.Objects[i].Scale));
                Assert.That(read.Objects[i].Colour, Is.EqualTo(level.Objects[i].Colour));
                Assert.That(read.Objects[i].Art, Is.EqualTo(level.Objects[i].Art));
            }
        }

        [Test]
        public void WriterUsesTheDocumentedShape()
        {
            var json = LevelFileWriter.ToJson(Sample());
            StringAssert.Contains("\"formatVersion\": 1,", json);
            StringAssert.Contains("{ \"id\": 0, \"coords\": [[0, -0.5]], \"scale\": [4, 1], \"colour\": \"#4A4F54\", \"art\": null }", json);
            StringAssert.Contains("{ \"id\": 7, \"coords\": [[8.25, 0.1]], \"scale\": [0.3, 2], \"colour\": \"#FF007380\", \"art\": \"crate_wood\" }", json);
            var empty = LevelFileWriter.ToJson(new LevelFile { FormatVersion = 1, Name = "Empty" });
            StringAssert.Contains("\"objects\": []", empty); StringAssert.Contains("\"preview\": null", empty);
            Assert.That(LevelFileReader.TryRead(empty, out _, out var errors), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void AwkwardTextSurvivesSavingAndLoading()
        {
            var level = Sample();
            level.Name = "Tab\there \"quoted\" back\\slash \u0001 🚀 </script>"; level.Notes = "\r\nWindows line\r\n"; level.Creator = "  spaced  ";
            level.Objects[1].Art = "art with spaces";
            Assert.That(LevelFileReader.TryRead(LevelFileWriter.ToJson(level), out var read, out var errors), Is.True, string.Join("\n", errors));
            Assert.That(read.Name, Is.EqualTo(level.Name)); Assert.That(read.Notes, Is.EqualTo(level.Notes));
            Assert.That(read.Creator, Is.EqualTo("  spaced  "), "the reader keeps the creator exactly as written");
            Assert.That(read.Objects[1].Art, Is.EqualTo("art with spaces"));
        }

        [Test]
        public void ExtremeNumbersStayExact()
        {
            var level = Sample();
            level.Objects[0].Position = new Vector2(-123456.78f, 1e-7f); level.Objects[0].Scale = new Vector2(float.Epsilon, 3.4e38f);
            Assert.That(LevelFileReader.TryRead(LevelFileWriter.ToJson(level), out var read, out var errors), Is.True, string.Join("\n", errors));
            Assert.That(read.Objects[0].Position, Is.EqualTo(level.Objects[0].Position)); Assert.That(read.Objects[0].Scale, Is.EqualTo(level.Objects[0].Scale));
        }

        [Test]
        public void LoadAllListsTheFolderInNameOrder()
        {
            Assert.That(LevelStorage.LoadAll(), Is.Empty, "a folder that does not exist yet has no levels");
            LevelStorage.Save("b-level", LevelFileWriter.ToJson(Sample()));
            File.WriteAllText(Path.Combine(folder, "A-broken.json"), "{ not json");
            File.WriteAllText(Path.Combine(folder, "notes.txt"), "not a level");
            File.WriteAllText(Path.Combine(folder, "c.jsonx"), "{}");
            var files = LevelFileReader.LoadAll();
            Assert.That(files.Select(x => x.FileName), Is.EqualTo(new[] { "A-broken", "b-level" }));
            Assert.That(files[0].IsValid, Is.False); Assert.That(files[0].Errors[0], Does.StartWith("Not valid JSON"));
            Assert.That(files[1].IsValid, Is.True); Assert.That(files[1].Level.Name, Is.EqualTo("Ramp \"Launch\""));
        }

        [Test]
        public void ABrokenFileReportsWhy()
        {
            File.WriteAllText(Path.Combine(Directory.CreateDirectory(folder).FullName, "broken.json"), "{\"formatVersion\":1,\"objects\":[{\"id\":0}]}");
            Assert.That(LevelStorage.TryLoad("broken", out var level, out var errors), Is.False);
            Assert.That(level, Is.Null); Assert.That(errors.Count, Is.GreaterThan(1));
        }

        [TestCase(0.1f, "0.1")] [TestCase(2f, "2")] [TestCase(-3.25f, "-3.25")] [TestCase(1234.5f, "1234.5")]
        public void NumbersUseTheShortestExactText(float value, string expected) => Assert.That(LevelFileWriter.Number(value), Is.EqualTo(expected));

        [TestCase("Ramp Launch", "Ramp-Launch")] [TestCase("  a/b\\c?:*  ", "abc")] [TestCase("", "Level")] [TestCase("!!!", "Level")]
        [TestCase("CON", "CON-level")] [TestCase("Big  -  gap", "Big-gap")] [TestCase("Été 2", "t-2")] [TestCase("under_score", "under_score")]
        public void FileNamesComeFromTheLevelName(string levelName, string expected) => Assert.That(LevelStorage.NewFileName(levelName), Is.EqualTo(expected));

        [Test]
        public void FileNamesNeverOverwriteAnotherLevel()
        {
            Assert.That(LevelStorage.NewFileName(new string('x', 80)).Length, Is.EqualTo(60));
            LevelStorage.Save("Ramp-Launch", LevelFileWriter.ToJson(Sample()));
            Assert.That(LevelStorage.NewFileName("Ramp Launch"), Is.EqualTo("Ramp-Launch-2"));
            LevelStorage.Save("Ramp-Launch-2", LevelFileWriter.ToJson(Sample()));
            Assert.That(LevelStorage.NewFileName("ramp launch"), Is.EqualTo("ramp-launch-3"), "file names are compared without case, as Windows does");
        }

        [Test]
        public void StorageSavesAndLoads()
        {
            Assert.That(LevelStorage.CanSave, Is.True);
            Assert.That(LevelStorage.TryLoad("missing", out var none, out var errors), Is.False);
            Assert.That(none, Is.Null); Assert.That(errors, Is.EqualTo(new[] { "the file was not found." }));
            LevelStorage.Save("saved", LevelFileWriter.ToJson(Sample()));
            Assert.That(File.Exists(Path.Combine(folder, "saved.json")), Is.True);
            Assert.That(LevelStorage.TryLoad("saved", out var level, out errors), Is.True, string.Join("\n", errors));
            Assert.That(level.Name, Is.EqualTo("Ramp \"Launch\""));
            Assert.That(File.ReadAllBytes(Path.Combine(folder, "saved.json")).Take(3), Is.Not.EqualTo(new byte[] { 0xEF, 0xBB, 0xBF }), "no byte-order mark");
        }

        [Test]
        public void ModelGivesNewObjectsUnusedIdsOnTheGrid()
        {
            var model = new LevelEditorModel(LevelEditorModel.Blank(), null);
            Assert.That(model.IsNew, Is.True); Assert.That(model.Dirty, Is.False); Assert.That(model.Bounds(), Is.Null);
            var first = model.Add(new Vector2(1.1f, -0.6f));
            Assert.That(first.Id, Is.Zero); Assert.That(first.Position, Is.EqualTo(new Vector2(1, -0.5f)));
            Assert.That(first.Scale, Is.EqualTo(LevelEditorModel.DefaultScale)); Assert.That(model.SelectedId, Is.Zero); Assert.That(model.Dirty, Is.True);
            model.Add(Vector2.zero); model.Add(Vector2.zero);
            Assert.That(model.Remove(1), Is.True); Assert.That(model.Remove(1), Is.False);
            Assert.That(model.Add(Vector2.zero).Id, Is.EqualTo(3), "ids are one more than the highest in use");
            model.Select(0); Assert.That(model.Remove(0), Is.True); Assert.That(model.SelectedId, Is.Null, "removing the selected object clears the selection");
            model.Select(99); Assert.That(model.SelectedId, Is.Null);
            model.MarkSaved("file"); Assert.That(model.Dirty, Is.False); Assert.That(model.FileName, Is.EqualTo("file")); Assert.That(model.IsNew, Is.False);
        }

        [Test]
        public void ModelBoundsCoverEveryObject()
        {
            var level = LevelEditorModel.Blank();
            level.Objects.Add(new LevelObject { Id = 0, Position = new Vector2(0, 0), Scale = new Vector2(2, 2) });
            level.Objects.Add(new LevelObject { Id = 1, Position = new Vector2(10, 5), Scale = new Vector2(4, 1) });
            var bounds = new LevelEditorModel(level, "x").Bounds().Value;
            Assert.That(bounds.xMin, Is.EqualTo(-1)); Assert.That(bounds.yMin, Is.EqualTo(-1));
            Assert.That(bounds.xMax, Is.EqualTo(12)); Assert.That(bounds.yMax, Is.EqualTo(5.5f));
        }

        [Test]
        public void EditorSceneWorldIsWired()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Application/LevelEditor.unity", OpenSceneMode.Additive);
            try
            {
                var root = scene.GetRootGameObjects().Single(x => x.name == "LevelEditor").transform;
                Assert.That(root.Cast<Transform>().Select(x => x.name), Is.EqualTo(new[] { "Systems", "World", "Cameras", "UI", "Input", "Audio" }));
                var world = root.Find("World").GetComponent<LevelEditorWorld>(); Assert.That(world, Is.Not.Null);
                var data = new SerializedObject(world);
                var camera = (Camera)data.FindProperty("view").objectReferenceValue;
                Assert.That(camera, Is.SameAs(root.Find("Cameras/EditorCamera").GetComponent<Camera>()));
                Assert.That(camera.orthographic, Is.True); Assert.That(camera.GetComponent<Physics2DRaycaster>(), Is.Not.Null, "objects need a raycaster to receive pointer input");
                Assert.That(camera.GetComponent<AudioListener>(), Is.Null, "the scene's one listener is on Audio");
                var template = (LevelObjectView)data.FindProperty("objectTemplate").objectReferenceValue;
                Assert.That(AssetDatabase.GetAssetPath(template), Is.EqualTo("Assets/Prefabs/LevelEditor/LevelObject.prefab"));
                Assert.That(template.GetComponent<BoxCollider2D>(), Is.Not.Null);
                Assert.That(new SerializedObject(template).FindProperty("body").objectReferenceValue, Is.SameAs(template.GetComponent<SpriteRenderer>()));
                Assert.That(data.FindProperty("objects").objectReferenceValue, Is.SameAs(root.Find("World/Objects")));
                var frame = (SpriteRenderer)data.FindProperty("selectionFrame").objectReferenceValue;
                Assert.That(frame, Is.Not.Null); Assert.That(frame.gameObject.activeSelf, Is.False); Assert.That(frame.GetComponent<Collider2D>(), Is.Null);
                var backdrop = root.Find("World/Backdrop").GetComponent<LevelEditorBackdrop>();
                Assert.That(new SerializedObject(backdrop).FindProperty("world").objectReferenceValue, Is.SameAs(world));
                Assert.That(backdrop.GetComponent<BoxCollider2D>().size.x, Is.GreaterThan(1000));
                Assert.That(backdrop.transform.position.z, Is.GreaterThan(0), "empty space is behind every object");
                Assert.That(root.Find("World/Objects").childCount, Is.Zero, "objects are created from the level file");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ObjectRowsComeFromTheAuthoredRowPrefab()
        {
            var row = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelObjectRow.prefab");
            Assert.That(row.GetComponent<Button>(), Is.Not.Null); Assert.That(row.GetComponent<ButtonFeedback>(), Is.Not.Null);
            Assert.That(row.transform.Find("Swatch").GetComponent<Image>(), Is.Not.Null); Assert.That(row.transform.Find("Label").GetComponent<Text>(), Is.Not.Null);
            var ui = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/LevelEditorUI.prefab");
            Assert.That(new SerializedObject(ui.GetComponent<LevelEditorScreen>()).FindProperty("rowTemplate").objectReferenceValue, Is.SameAs(row.GetComponent<Button>()));
            Assert.That(ui.GetComponent<UiTemplateScope>().Templates, Is.Not.Null, "runtime rows find the scene's audio through the template scope");
        }

        [Test]
        public void RowTextShowsPositionSizeAndArt()
        {
            var item = new LevelObject { Id = 3, Position = new Vector2(2, -0.5f), Scale = new Vector2(4, 1) };
            Assert.That(LevelEditorScreen.RowText(item), Is.EqualTo("#3   at (2, -0.5)   size 4 × 1"));
            item.Art = "crate"; Assert.That(LevelEditorScreen.RowText(item), Does.EndWith("   art: crate"));
            Assert.That(LevelEditorScreen.TryNumber(" 1.5 ", out var value) && value == 1.5f, Is.True);
            Assert.That(LevelEditorScreen.TryNumber("1,5", out _), Is.False); Assert.That(LevelEditorScreen.TryNumber("NaN", out _), Is.False);
            Assert.That(LevelEditorScreen.TryNumber("1e40", out _), Is.False); Assert.That(LevelEditorScreen.TryNumber("", out _), Is.False);
        }
    }
}
