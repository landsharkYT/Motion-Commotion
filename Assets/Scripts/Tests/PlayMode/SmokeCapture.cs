// TEMPORARY smoke-test capture. Runs only when MC_SMOKE_DIR is set. Delete after review.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MotionCommotion.Tests
{
    public sealed class SmokeCapture
    {
        private static void Click(string name)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(x => x.name == name);
            Assert.That(button.interactable, Is.True, name + " should be clickable");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }
        private static void Type(string field, string text)
        {
            var input = Object.FindObjectsByType<InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(x => x.name == field);
            input.text = text; input.onEndEdit.Invoke(text);
        }
        private static IEnumerator WaitForScene(string name)
        {
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name)); yield return null; yield return null;
        }

        /// <summary>Renders the scene at 1440×900. In the level editor the world camera draws both the level and the interface.</summary>
        private static IEnumerator Capture(string dir, string name)
        {
            yield return null;
            var world = Object.FindFirstObjectByType<LevelEditorWorld>();
            var editor = Object.FindFirstObjectByType<LevelEditorScreen>();
            var camera = world ? world.View : new GameObject("SmokeCamera").AddComponent<Camera>();
            if (!world) { camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.magenta; camera.orthographic = true; }
            var target = new RenderTexture(1440, 900, 24); camera.targetTexture = target;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1; canvas.sortingOrder = 32000; }
            Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();
            if (editor) { editor.FitView(); yield return null; Canvas.ForceUpdateCanvases(); }
            // Batch mode's window is small; redraw every text at the capture's 1440×900 scale rather than enlarging small glyphs.
            foreach (var text in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) text.SetAllDirty();
            Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(1440, 900, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0); image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
            foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; canvas.sortingOrder = 0; }
            camera.targetTexture = null; Object.Destroy(target); Object.Destroy(image);
            if (!world) Object.Destroy(camera.gameObject);
            if (editor) { yield return null; editor.FitView(); }
        }

        [UnityTest] public IEnumerator CaptureLevelEditorFlow()
        {
            var dir = Environment.GetEnvironmentVariable("MC_SMOKE_DIR");
            if (string.IsNullOrEmpty(dir)) { Assert.Ignore("Set MC_SMOKE_DIR to capture smoke screenshots."); yield break; }
            Directory.CreateDirectory(dir);
            var saves = Path.Combine(dir, "saved-levels");
            if (Directory.Exists(saves)) Directory.Delete(saves, true);
            SceneNavigator.SelectOnEntry = false; LevelEditorSession.Clear();
            try
            {
                yield return SceneManager.LoadSceneAsync("Title"); yield return null;
                Click("Play"); yield return null;
                yield return Capture(dir, "1-level-select");
                Click("OpenLevelEditorMenu"); yield return WaitForScene("LevelEditorMenu");
                yield return Capture(dir, "2-level-editor-menu");

                var screen = Object.FindFirstObjectByType<LevelEditorMenuScreen>();
                var files = LevelFileReader.LoadAll();
                for (int i = 2; i <= 18; i++)
                {
                    LevelFileReader.TryRead("{\"formatVersion\":1,\"name\":\"Generated level " + i + "\",\"description\":\"Smoke-test level number " + i + ". This description is long enough to wrap onto several lines inside the description panel so wrapping can be checked.\",\"creator\":\"Smoke test\",\"created\":\"2026-12-07\",\"updated\":\"2026-12-07\",\"notes\":\"Generated for the smoke capture only.\",\"objects\":[]}", out var level, out var errors);
                    files.Add(new LoadedLevelFile { FileName = "generated" + i, Level = level, Errors = errors });
                }
                LevelFileReader.TryRead("{\"formatVersion\":1,\"objects\":[{\"id\":0,\"coords\":[[0,0],[1,1]],\"scale\":[0,1],\"colour\":\"red\"}]}", out var broken, out var brokenErrors);
                files.Insert(1, new LoadedLevelFile { FileName = "BrokenExample", Level = broken, Errors = brokenErrors });
                screen.Show(files); yield return null;
                Click("Row3"); yield return null;
                yield return Capture(dir, "3-long-list-selected-level");
                Click("Row2"); yield return null;
                yield return Capture(dir, "4-broken-file-selected");

                // A new level, built and saved into a temporary folder so the project's level files are untouched.
                LevelStorage.Folder = saves;
                Click("NewLevel"); yield return WaitForScene("LevelEditor");
                yield return Capture(dir, "5-editor-new-level");
                Type("NameField", "Smoke Ramp"); Type("CreatorField", "Smoke test");
                Type("DescriptionField", "Roll down the ramp and land on the pink platform.");
                Click("AddObject"); Type("XField", "-4"); Type("YField", "-1"); Type("WidthField", "8"); Type("HeightField", "0.5");
                Click("AddObject"); Type("XField", "1"); Type("YField", "0.5"); Type("WidthField", "1"); Type("HeightField", "3"); Type("ColourField", "#3C8CE6");
                Click("AddObject"); Type("XField", "6"); Type("YField", "-2"); Type("WidthField", "3"); Type("HeightField", "0.5"); Type("ColourField", "#FF0073"); Type("ArtField", "crate_wood");
                yield return Capture(dir, "6-editor-objects-selected");
                Click("Save"); yield return null;
                Assert.That(File.Exists(Path.Combine(saves, "Smoke-Ramp.json")), Is.True);
                yield return Capture(dir, "7-editor-saved");
                // The menu lists the saved level at once, and it reopens unchanged.
                Click("Back"); yield return WaitForScene("LevelEditorMenu");
                yield return Capture(dir, "8-menu-lists-saved-level");
                Click("Row1"); Click("EditSelected"); yield return WaitForScene("LevelEditor");
                Assert.That(Object.FindFirstObjectByType<LevelEditorScreen>().Model.Level.Objects.Count, Is.EqualTo(3));
                yield return Capture(dir, "9-editor-reopened-saved-level");
                Click("Back"); yield return WaitForScene("LevelEditorMenu");

                // The project's example level, opened from the menu.
                LevelStorage.Folder = null;
                yield return SceneManager.LoadSceneAsync("LevelEditorMenu"); yield return null; yield return null;
                Click("Row1"); Click("EditSelected"); yield return WaitForScene("LevelEditor");
                Assert.That(Object.FindFirstObjectByType<LevelEditorScreen>().Model.FileName, Is.EqualTo("ExampleLevel"));
                yield return Capture(dir, "10-editor-example-level");
                Click("Back"); yield return WaitForScene("LevelEditorMenu");
                Click("Back"); yield return WaitForScene("Title");
                Assert.That(Object.FindFirstObjectByType<TitleScreen>().IsSelection, Is.True);
            }
            finally { LevelStorage.Folder = null; LevelEditorSession.Clear(); SceneNavigator.SelectOnEntry = false; }
            yield return SceneManager.LoadSceneAsync("LevelEditor");
        }
    }
}
