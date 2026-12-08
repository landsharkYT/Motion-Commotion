using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    public sealed class LevelEditorTests
    {
        private string folder;
        private LevelEditorScreen screen;
        private LevelEditorWorld world;

        private static T Named<T>(string name) where T : Component
        {
            var found = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(x => x.name == name).ToArray();
            Assert.That(found.Length, Is.EqualTo(1), $"Expected exactly one {typeof(T).Name} named {name}");
            return found[0];
        }
        private static Text Label(string name) => Named<Text>(name);
        private static InputField Field(string name) => Named<InputField>(name);
        private static bool Shown(string name) => Named<RectTransform>(name).gameObject.activeInHierarchy;

        /// <summary>A real pointer click: ignored, like a player's click, when the button is disabled or hidden.</summary>
        private static void Click(Button button)
        { ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler); }
        private static void Click(string button) => Click(Named<Button>(button));

        /// <summary>Types into a field and leaves it, as a player does: onValueChanged for each edit, then onEndEdit.</summary>
        private static void Type(string field, string text) { var input = Field(field); input.text = text; input.onEndEdit.Invoke(text); }

        private static PointerEventData Pointer(Vector2 screen, PointerEventData.InputButton button = PointerEventData.InputButton.Left) =>
            new PointerEventData(EventSystem.current) { position = screen, pressPosition = screen, button = button };

        /// <summary>What the EventSystem would send pointer input to at this screen point: the topmost raycast hit.</summary>
        private static GameObject HitAt(Vector2 screen)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Pointer(screen), hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        private static void DragFrom(GameObject target, Vector2 from, Vector2 to, PointerEventData.InputButton button = PointerEventData.InputButton.Left)
        {
            var pointer = Pointer(from, button);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.beginDragHandler);
            pointer.delta = to - from; pointer.position = to;
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.endDragHandler);
        }

        private Vector2 VisibleCentre()
        {
            var corners = new Vector3[4]; Named<RectTransform>("WorldViewport").GetWorldCorners(corners);
            return (corners[0] + corners[2]) / 2;
        }

        private static IEnumerator WaitForScene(string name)
        {
            for (int i = 0; i < 600 && SceneManager.GetActiveScene().name != name; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            yield return null; yield return null;
        }

        private IEnumerator OpenEditor()
        {
            yield return SceneManager.LoadSceneAsync("LevelEditor"); yield return null; yield return null;
            screen = Object.FindFirstObjectByType<LevelEditorScreen>(); world = Object.FindFirstObjectByType<LevelEditorWorld>();
            Assert.That(screen, Is.Not.Null); Assert.That(world, Is.Not.Null);
        }

        [UnitySetUp] public IEnumerator SetUp()
        {
            folder = Path.Combine(Application.temporaryCachePath, "LevelEditorTests", Guid.NewGuid().ToString("N"));
            LevelStorage.Folder = folder;
            LevelEditorSession.New();
            yield return OpenEditor();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            LevelStorage.Folder = null; LevelEditorSession.Clear();
            yield return SceneManager.LoadSceneAsync("LevelEditorMenu");
            // Opening the menu asks Title to show Level Select next time; later tests expect Title's first view.
            SceneNavigator.SelectOnEntry = false;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [UnityTest] public IEnumerator NewLevelStartsEmpty()
        {
            Assert.That(screen.Model.IsNew, Is.True); Assert.That(screen.Model.Dirty, Is.False);
            Assert.That(Label("FileName").text, Is.EqualTo("New level (not saved yet)"));
            Assert.That(Label("Status").text, Does.StartWith("New level"));
            Assert.That(Field("NameField").text, Is.Empty);
            Assert.That(Shown("ObjectsEmpty"), Is.True); Assert.That(Shown("SelectionEmpty"), Is.True); Assert.That(Shown("SelectionFields"), Is.False);
            Assert.That(world.Views, Is.Empty); Assert.That(world.SelectionFrame.gameObject.activeSelf, Is.False);
            Assert.That(world.View.orthographicSize, Is.EqualTo(LevelEditorWorld.DefaultZoom));
            var origin = world.WorldToScreen(Vector2.zero);
            Assert.That((origin - VisibleCentre()).magnitude, Is.LessThan(1), "the origin starts in the middle of the visible area");
            yield return null;
        }

        [UnityTest] public IEnumerator AddObjectAppearsInTheViewListAndFields()
        {
            Click("AddObject"); yield return null;
            var item = screen.Model.Level.Objects.Single();
            Assert.That(item.Id, Is.Zero); Assert.That(screen.Model.SelectedId, Is.Zero); Assert.That(screen.Model.Dirty, Is.True);
            Assert.That(item.Position, Is.EqualTo(LevelEditorModel.SnapPoint(world.ScreenToWorld(VisibleCentre()))), "added at the centre of the visible area");
            var shown = world.Views[0];
            Assert.That((Vector2)shown.transform.position, Is.EqualTo(item.Position));
            Assert.That((Vector2)shown.transform.localScale, Is.EqualTo(LevelEditorModel.DefaultScale));
            Assert.That((Color32)shown.Body.color, Is.EqualTo(LevelEditorModel.DefaultColour));
            Assert.That(world.SelectionFrame.gameObject.activeSelf, Is.True);
            Assert.That(Shown("ObjectsEmpty"), Is.False); Assert.That(Shown("SelectionFields"), Is.True);
            Assert.That(Label("ObjectTitle").text, Is.EqualTo("Object #0"));
            Assert.That(Field("WidthField").text, Is.EqualTo("2")); Assert.That(Field("HeightField").text, Is.EqualTo("1"));
            Assert.That(Field("ColourField").text, Is.EqualTo("#4A4F54"));
            var row = Named<Button>("ObjectRow0");
            Assert.That(row.transform.Find("Label").GetComponent<Text>().text, Is.EqualTo(LevelEditorScreen.RowText(item)));
            Assert.That(row.targetGraphic.color, Is.Not.EqualTo(Color.white), "the selected object's row is highlighted");
            Click("AddObject"); yield return null;
            Assert.That(screen.Model.Level.Objects.Select(x => x.Id), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(screen.Model.SelectedId, Is.EqualTo(1)); Assert.That(row.targetGraphic.color, Is.EqualTo(Color.white));
            Assert.That(world.Views[1].Body.sortingOrder, Is.GreaterThan(world.Views[0].Body.sortingOrder), "newer objects draw on top");
        }

        [UnityTest] public IEnumerator PointerInputReachesObjectsEmptySpaceAndThePanel()
        {
            Click("AddObject"); yield return null;
            var item = screen.Model.Level.Objects.Single();
            Assert.That(HitAt(world.WorldToScreen(item.Position)), Is.SameAs(world.Views[0].gameObject), "an object under the pointer receives it");
            Assert.That(HitAt(world.WorldToScreen(item.Position + new Vector2(2.5f, 1.5f))), Is.SameAs(Named<LevelEditorBackdrop>("Backdrop").gameObject), "empty space receives it");
            var panel = new Vector3[4]; Named<RectTransform>("SidePanel").GetWorldCorners(panel);
            var overPanel = HitAt((panel[0] + panel[2]) / 2);
            Assert.That(overPanel, Is.Not.Null); Assert.That(overPanel.transform.IsChildOf(Named<RectTransform>("SidePanel")), Is.True, "the side panel blocks the level behind it");
            Type("XField", "40"); yield return null;
            world.View.transform.position = new Vector3(40, item.Position.y, world.View.transform.position.z); yield return null;
            Assert.That(HitAt(world.WorldToScreen(new Vector2(40, item.Position.y))), Is.SameAs(world.Views[0].gameObject), "a moved object is hit at its new position");
        }

        [UnityTest] public IEnumerator PressingSelectsAndClickingEmptySpaceDeselects()
        {
            Click("AddObject"); Click("AddObject"); yield return null;
            Type("XField", "6"); yield return null;
            var first = world.Views[0].gameObject;
            ExecuteEvents.Execute(first, Pointer(world.WorldToScreen(screen.Model.Find(0).Position)), ExecuteEvents.pointerDownHandler);
            Assert.That(screen.Model.SelectedId, Is.Zero); Assert.That(Label("ObjectTitle").text, Is.EqualTo("Object #0"));
            ExecuteEvents.Execute(first, Pointer(Vector2.zero, PointerEventData.InputButton.Right), ExecuteEvents.pointerDownHandler);
            Assert.That(screen.Model.SelectedId, Is.Zero, "only the left button selects");
            ExecuteEvents.Execute(Named<LevelEditorBackdrop>("Backdrop").gameObject, Pointer(Vector2.zero), ExecuteEvents.pointerClickHandler);
            Assert.That(screen.Model.SelectedId, Is.Null); Assert.That(Shown("SelectionEmpty"), Is.True);
            Assert.That(world.SelectionFrame.gameObject.activeSelf, Is.False);
            Click("ObjectRow1"); Assert.That(screen.Model.SelectedId, Is.EqualTo(1), "list rows select too");
            Assert.That((Vector2)world.SelectionFrame.transform.position, Is.EqualTo(screen.Model.Find(1).Position));
        }

        [UnityTest] public IEnumerator DraggingMovesTheObjectOnTheGrid()
        {
            Click("AddObject"); yield return null;
            var item = screen.Model.Level.Objects.Single(); var start = item.Position;
            var from = world.WorldToScreen(start + new Vector2(.4f, .2f));
            var to = world.WorldToScreen(start + new Vector2(.4f + 3.1f, .2f - 1.9f));
            DragFrom(world.Views[0].gameObject, from, to); yield return null;
            Assert.That(item.Position, Is.EqualTo(start + new Vector2(3, -2)), "the grab point is kept and the result snaps to 0.25");
            Assert.That((Vector2)world.Views[0].transform.position, Is.EqualTo(item.Position));
            Assert.That(Field("XField").text, Is.EqualTo(LevelEditorScreen.Format(item.Position.x)));
            Assert.That((Vector2)world.SelectionFrame.transform.position, Is.EqualTo(item.Position));
            var cameraBefore = world.View.transform.position;
            DragFrom(world.Views[0].gameObject, to, to + new Vector2(50, 0), PointerEventData.InputButton.Right); yield return null;
            Assert.That(item.Position, Is.EqualTo(start + new Vector2(3, -2)), "other buttons pan instead of moving the object");
            Assert.That(world.View.transform.position.x, Is.LessThan(cameraBefore.x));
        }

        [UnityTest] public IEnumerator FieldsEditTheSelectedObject()
        {
            Click("AddObject"); yield return null;
            var item = screen.Model.Level.Objects.Single(); var shown = world.Views[0];
            Type("XField", "3.5"); Type("YField", "-2"); Type("WidthField", "0.5"); Type("HeightField", "4");
            Assert.That(item.Position, Is.EqualTo(new Vector2(3.5f, -2))); Assert.That(item.Scale, Is.EqualTo(new Vector2(.5f, 4)));
            Assert.That((Vector2)shown.transform.position, Is.EqualTo(item.Position)); Assert.That((Vector2)shown.transform.localScale, Is.EqualTo(item.Scale));
            Assert.That(world.SelectionFrame.size.x, Is.GreaterThan(.5f));

            Type("WidthField", "0");
            Assert.That(item.Scale.x, Is.EqualTo(.5f)); Assert.That(Field("WidthField").text, Is.EqualTo("0.5"), "an invalid value is put back");
            Assert.That(Label("Status").text, Is.EqualTo("Width must be a number greater than 0."));
            Type("XField", "abc"); Assert.That(item.Position.x, Is.EqualTo(3.5f)); Assert.That(Label("Status").text, Is.EqualTo("X must be a number."));

            Type("ColourField", "ff0073");
            Assert.That(item.Colour, Is.EqualTo(new Color32(255, 0, 115, 255))); Assert.That(Field("ColourField").text, Is.EqualTo("#FF0073"));
            Assert.That((Color32)shown.Body.color, Is.EqualTo(item.Colour)); Assert.That((Color32)Named<Image>("ColourSwatch").color, Is.EqualTo(item.Colour));
            Assert.That((Color32)Named<Button>("ObjectRow0").transform.Find("Swatch").GetComponent<Image>().color, Is.EqualTo(item.Colour));
            Type("ColourField", "red");
            Assert.That(item.Colour, Is.EqualTo(new Color32(255, 0, 115, 255))); Assert.That(Label("Status").text, Does.StartWith("Colour must be a hex code"));

            Type("ArtField", "  crate_wood ");
            Assert.That(item.Art, Is.EqualTo("crate_wood")); Assert.That(Label("Status").text, Does.Contain("not in the Art Library"));
            Assert.That(Named<Button>("ObjectRow0").transform.Find("Label").GetComponent<Text>().text, Does.EndWith("art: crate_wood"));
            Type("ArtField", " "); Assert.That(item.Art, Is.Null);
            yield return null;
        }

        [UnityTest] public IEnumerator DeleteRemovesTheSelectedObject()
        {
            Click("AddObject"); Click("AddObject"); yield return null;
            Click("DeleteObject"); yield return null;
            Assert.That(screen.Model.Level.Objects.Select(x => x.Id), Is.EqualTo(new[] { 0 }));
            Assert.That(world.Views.Keys, Is.EqualTo(new[] { 0 })); Assert.That(Object.FindObjectsByType<LevelObjectView>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Count(x => x.name.StartsWith("ObjectRow")), Is.EqualTo(1));
            Assert.That(screen.Model.SelectedId, Is.Null); Assert.That(Shown("SelectionFields"), Is.False);
            Click("ObjectRow0"); Click("DeleteObject"); yield return null;
            Assert.That(screen.Model.Level.Objects, Is.Empty); Assert.That(Shown("ObjectsEmpty"), Is.True);
        }

        [UnityTest] public IEnumerator SavingNeedsAName()
        {
            Click("AddObject"); Click("Save"); yield return null;
            Assert.That(Label("Status").text, Is.EqualTo("Give the level a name before saving."));
            Assert.That(Directory.Exists(folder) && Directory.GetFiles(folder).Length > 0, Is.False);
            Type("NameField", "   "); Click("Save");
            Assert.That(Directory.Exists(folder) && Directory.GetFiles(folder).Length > 0, Is.False);
        }

        [UnityTest] public IEnumerator SaveWritesAFileTheGameCanRead()
        {
            Type("NameField", " Test Ramp "); Type("CreatorField", "Ada"); Type("DescriptionField", "Jump the gap.\nThen land."); Type("NotesField", "Uses ramps.");
            Click("AddObject"); Type("XField", "1.5"); Type("ColourField", "#11223380");
            Click("AddObject"); Type("ArtField", "crate");
            Assert.That(screen.Save(), Is.True);
            var path = Path.Combine(folder, "Test-Ramp.json");
            Assert.That(File.Exists(path), Is.True);
            Assert.That(LevelFileReader.TryRead(File.ReadAllText(path), out var saved, out var errors), Is.True, string.Join("\n", errors));
            var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Assert.That(saved.Name, Is.EqualTo("Test Ramp")); Assert.That(saved.Creator, Is.EqualTo("Ada"));
            Assert.That(saved.Description, Is.EqualTo("Jump the gap.\nThen land.")); Assert.That(saved.Notes, Is.EqualTo("Uses ramps."));
            Assert.That(saved.Created, Is.EqualTo(today)); Assert.That(saved.Updated, Is.EqualTo(today));
            Assert.That(saved.Objects.Count, Is.EqualTo(2));
            Assert.That(saved.Objects[0].Position.x, Is.EqualTo(1.5f)); Assert.That(saved.Objects[0].Colour, Is.EqualTo(new Color32(0x11, 0x22, 0x33, 0x80)));
            Assert.That(saved.Objects[1].Art, Is.EqualTo("crate"));
            Assert.That(Label("FileName").text, Is.EqualTo("Test-Ramp.json")); Assert.That(Label("Status").text, Is.EqualTo("Saved Test-Ramp.json."));
            Assert.That(screen.Model.Dirty, Is.False); Assert.That(LevelEditorSession.FileName, Is.EqualTo("Test-Ramp"));

            Type("NameField", "Renamed"); Assert.That(Label("FileName").text, Does.Contain("unsaved changes"));
            Click("Save"); yield return null;
            Assert.That(Directory.GetFiles(folder).Select(Path.GetFileName), Is.EqualTo(new[] { "Test-Ramp.json" }), "later saves keep the same file");
            Assert.That(LevelStorage.TryLoad("Test-Ramp", out var renamed, out _), Is.True); Assert.That(renamed.Name, Is.EqualTo("Renamed"));
        }

        [UnityTest] public IEnumerator OpensAnExistingLevelAndKeepsItsCreatedDate()
        {
            var level = new LevelFile
            {
                FormatVersion = 1, Name = "Existing", Description = "Old", Creator = "Bo", Created = "2025-01-02", Updated = "2025-01-03", Preview = "pic",
                Objects = { new LevelObject { Id = 4, Position = new Vector2(-10, 2), Scale = new Vector2(3, 1), Colour = new Color32(1, 2, 3, 255) },
                            new LevelObject { Id = 9, Position = new Vector2(20, -4), Scale = new Vector2(1, 6), Colour = new Color32(9, 9, 9, 255), Art = "a" } },
            };
            LevelStorage.Save("existing", LevelFileWriter.ToJson(level));
            LevelEditorSession.Edit("existing");
            yield return OpenEditor();
            Assert.That(screen.Model.IsNew, Is.False); Assert.That(screen.Model.Dirty, Is.False);
            Assert.That(Label("FileName").text, Is.EqualTo("existing.json")); Assert.That(Label("Status").text, Is.EqualTo("Opened existing.json."));
            Assert.That(Field("NameField").text, Is.EqualTo("Existing")); Assert.That(Field("CreatorField").text, Is.EqualTo("Bo"));
            Assert.That(Field("DescriptionField").text, Is.EqualTo("Old")); Assert.That(Field("PreviewField").text, Is.EqualTo("pic"));
            Assert.That(world.Views.Keys.OrderBy(x => x), Is.EqualTo(new[] { 4, 9 }));
            Assert.That((Vector2)world.Views[9].transform.position, Is.EqualTo(new Vector2(20, -4)));
            Assert.That(Named<Button>("ObjectRow4"), Is.Not.Null); Assert.That(Shown("ObjectsEmpty"), Is.False);
            foreach (var shown in world.Views.Values)
            {
                var point = world.WorldToScreen(shown.transform.position);
                var visible = new Vector3[4]; Named<RectTransform>("WorldViewport").GetWorldCorners(visible);
                Assert.That(point.x, Is.InRange(visible[0].x, visible[2].x)); Assert.That(point.y, Is.InRange(visible[0].y, visible[2].y));
            }
            Click("AddObject"); Assert.That(screen.Model.SelectedId, Is.EqualTo(10));
            Click("Save"); yield return null;
            Assert.That(LevelStorage.TryLoad("existing", out var saved, out _), Is.True);
            Assert.That(saved.Created, Is.EqualTo("2025-01-02")); Assert.That(saved.Updated, Is.EqualTo(DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            Assert.That(saved.Objects.Select(x => x.Id), Is.EqualTo(new[] { 4, 9, 10 }));
        }

        [UnityTest] public IEnumerator AMissingFileStartsANewLevel()
        {
            LevelEditorSession.Edit("gone");
            yield return OpenEditor();
            Assert.That(screen.Model.IsNew, Is.True);
            Assert.That(Label("Status").text, Is.EqualTo("Couldn't open gone.json: the file was not found. Started a new level instead."));
            Assert.That(Label("FileName").text, Is.EqualTo("New level (not saved yet)"));
        }

        [UnityTest] public IEnumerator BackAsksBeforeDroppingUnsavedChanges()
        {
            Click("AddObject"); Click("Back"); yield return null; yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("LevelEditor"));
            Assert.That(Label("Status").text, Does.Contain("Press Back again"));
            Type("NameField", "Changed again"); Click("Back"); yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("LevelEditor"), "a new change asks again");
            Click("Back");
            yield return WaitForScene("LevelEditorMenu");
        }

        [UnityTest] public IEnumerator BackLeavesStraightAwayWhenEverythingIsSaved()
        {
            Click("Back");
            yield return WaitForScene("LevelEditorMenu");
        }

        [UnityTest] public IEnumerator SavedLevelsAppearInTheMenuAndReopenUnchanged()
        {
            Type("NameField", "Round Trip ✓"); Type("CreatorField", "Cy");
            Click("AddObject"); Type("XField", "-3.75"); Type("ColourField", "#20C05A");
            Click("AddObject"); Type("YField", "4"); Type("WidthField", "6"); Type("ArtField", "rock");
            var expected = LevelFileWriter.ToJson(screen.Model.Level);
            Click("Save"); yield return null;
            Assert.That(screen.Model.Dirty, Is.False);
            Click("Back");
            yield return WaitForScene("LevelEditorMenu");
            var rows = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Row")).ToArray();
            Assert.That(rows.Length, Is.EqualTo(1), "the menu lists the folder the editor saved into");
            Assert.That(rows[0].transform.Find("Name").GetComponent<Text>().text, Is.EqualTo("Round Trip ✓"));
            Assert.That(Label("CreatorText").text, Does.StartWith("Cy"));
            Click(rows[0]); Click("EditSelected");
            yield return WaitForScene("LevelEditor");
            screen = Object.FindFirstObjectByType<LevelEditorScreen>(); world = Object.FindFirstObjectByType<LevelEditorWorld>();
            Assert.That(Label("FileName").text, Is.EqualTo("Round-Trip.json"));
            Assert.That(screen.Model.Level.Objects.Count, Is.EqualTo(2));
            var reopened = screen.Model.Level;
            Assert.That(reopened.Objects[0].Position.x, Is.EqualTo(-3.75f)); Assert.That(reopened.Objects[0].Colour, Is.EqualTo(new Color32(0x20, 0xC0, 0x5A, 255)));
            Assert.That(reopened.Objects[1].Position.y, Is.EqualTo(4)); Assert.That(reopened.Objects[1].Scale.x, Is.EqualTo(6)); Assert.That(reopened.Objects[1].Art, Is.EqualTo("rock"));
            reopened.Created = reopened.Updated = "";
            Assert.That(LevelFileWriter.ToJson(reopened), Is.EqualTo(expected), "nothing is lost or changed by saving and reopening");
        }

        [UnityTest] public IEnumerator ANameAlreadyInUseGetsItsOwnFile()
        {
            var other = new LevelFile { FormatVersion = 1, Name = "Someone else's" };
            LevelStorage.Save("Clash", LevelFileWriter.ToJson(other));
            Type("NameField", "Clash"); Click("Save"); yield return null;
            Assert.That(Label("Status").text, Is.EqualTo("Saved Clash-2.json."));
            Assert.That(LevelStorage.TryLoad("Clash", out var untouched, out _), Is.True); Assert.That(untouched.Name, Is.EqualTo("Someone else's"));
        }

        [UnityTest] public IEnumerator SaveReportsAFolderItCannotWriteTo()
        {
            Directory.CreateDirectory(folder);
            var blocker = Path.Combine(folder, "not-a-folder");
            File.WriteAllText(blocker, "a file where the level folder should be");
            LevelStorage.Folder = Path.Combine(blocker, "levels");
            Type("NameField", "Blocked"); Click("AddObject");
            Assert.That(screen.Save(), Is.False);
            Assert.That(Label("Status").text, Does.StartWith("Couldn't save Blocked.json"));
            Assert.That(screen.Model.Dirty, Is.True); Assert.That(screen.Model.IsNew, Is.True);
            Assert.That(Label("FileName").text, Is.EqualTo("New level (not saved yet)"));
            LevelStorage.Folder = folder;
            Assert.That(screen.Save(), Is.True, "saving works once the folder can be written");
            yield return null;
        }

        [UnityTest] public IEnumerator ABrokenFileSaysWhatIsWrongAndStartsANewLevel()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "broken.json"), "{\"formatVersion\":1,\"objects\":[{\"id\":0}]}");
            LevelEditorSession.Edit("broken");
            yield return OpenEditor();
            Assert.That(screen.Model.IsNew, Is.True);
            Assert.That(Label("Status").text, Does.StartWith("Couldn't open broken.json: \"name\" is required"));
            Assert.That(Label("Status").text, Does.Contain("more)").And.EndWith("Started a new level instead."));
        }

        [UnityTest] public IEnumerator SelectingAnotherObjectShowsItsValues()
        {
            Click("AddObject"); Type("XField", "-2"); Type("ColourField", "#112233");
            Click("AddObject"); Type("XField", "5"); Type("HeightField", "2.5");
            Click("ObjectRow0"); yield return null;
            Assert.That(Label("ObjectTitle").text, Is.EqualTo("Object #0"));
            Assert.That(Field("XField").text, Is.EqualTo("-2")); Assert.That(Field("HeightField").text, Is.EqualTo("1")); Assert.That(Field("ColourField").text, Is.EqualTo("#112233"));
            Assert.That((Vector2)world.SelectionFrame.transform.position, Is.EqualTo(new Vector2(-2, screen.Model.Find(0).Position.y)));
            Click("ObjectRow1"); yield return null;
            Assert.That(Field("XField").text, Is.EqualTo("5")); Assert.That(Field("HeightField").text, Is.EqualTo("2.5")); Assert.That(Field("ColourField").text, Is.EqualTo("#4A4F54"));
            Assert.That(world.SelectionFrame.size.y, Is.EqualTo(2.5f + .16f).Within(1e-5f), "the outline fits the selected object");
        }

        [UnityTest] public IEnumerator TheNewestOverlappingObjectIsTheOnePressed()
        {
            Click("AddObject"); Click("AddObject"); yield return null;
            Assert.That(screen.Model.Find(0).Position, Is.EqualTo(screen.Model.Find(1).Position));
            var hit = HitAt(world.WorldToScreen(screen.Model.Find(0).Position));
            Assert.That(hit, Is.SameAs(world.Views[1].gameObject), "the object drawn on top receives the press");
            Click("ObjectRow0");
            ExecuteEvents.Execute(hit, Pointer(world.WorldToScreen(screen.Model.Find(1).Position)), ExecuteEvents.pointerDownHandler);
            Assert.That(screen.Model.SelectedId, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator HeaderTracksUnsavedChanges()
        {
            Type("NameField", "Tracked"); Click("Save"); yield return null;
            Assert.That(Label("FileName").text, Is.EqualTo("Tracked.json"));
            Click("AddObject"); Assert.That(Label("FileName").text, Is.EqualTo("Tracked.json  ·  unsaved changes"));
            Click("Save"); Assert.That(Label("FileName").text, Is.EqualTo("Tracked.json"));
            DragFrom(world.Views[0].gameObject, world.WorldToScreen(screen.Model.Find(0).Position), world.WorldToScreen(screen.Model.Find(0).Position + new Vector2(2, 0)));
            Assert.That(Label("FileName").text, Does.EndWith("unsaved changes"), "dragging is a change");
            Click("Save"); Click("Back");
            yield return WaitForScene("LevelEditorMenu");
        }

        [UnityTest] public IEnumerator ZoomStopsAtTheClosestLimit()
        {
            var backdrop = Named<LevelEditorBackdrop>("Backdrop").gameObject;
            var scroll = Pointer(VisibleCentre()); scroll.scrollDelta = new Vector2(0, 120);
            for (int i = 0; i < 60; i++) ExecuteEvents.Execute(backdrop, scroll, ExecuteEvents.scrollHandler);
            Assert.That(world.View.orthographicSize, Is.EqualTo(LevelEditorWorld.MinZoom));
            Click("AddObject"); yield return null;
            ExecuteEvents.Execute(world.Views[0].gameObject, scroll, ExecuteEvents.scrollHandler);
            Assert.That(world.View.orthographicSize, Is.EqualTo(LevelEditorWorld.MinZoom), "scrolling over an object zooms too");
            scroll.scrollDelta = new Vector2(0, -120);
            ExecuteEvents.Execute(world.Views[0].gameObject, scroll, ExecuteEvents.scrollHandler);
            Assert.That(world.View.orthographicSize, Is.GreaterThan(LevelEditorWorld.MinZoom));
        }

        [UnityTest] public IEnumerator ScrollZoomsAndDraggingEmptySpacePans()
        {
            var backdrop = Named<LevelEditorBackdrop>("Backdrop").gameObject;
            var point = VisibleCentre() + new Vector2(40, 30);
            var under = world.ScreenToWorld(point);
            var scroll = Pointer(point); scroll.scrollDelta = new Vector2(0, 1);
            ExecuteEvents.Execute(backdrop, scroll, ExecuteEvents.scrollHandler);
            Assert.That(world.View.orthographicSize, Is.LessThan(LevelEditorWorld.DefaultZoom), "scrolling up zooms in");
            Assert.That((world.ScreenToWorld(point) - under).magnitude, Is.LessThan(.001f), "the point under the pointer stays put");
            scroll.scrollDelta = new Vector2(0, -1);
            for (int i = 0; i < 60; i++) ExecuteEvents.Execute(backdrop, scroll, ExecuteEvents.scrollHandler);
            Assert.That(world.View.orthographicSize, Is.EqualTo(LevelEditorWorld.MaxZoom), "zoom is limited");

            Click("FitView"); var before = world.ScreenToWorld(point);
            DragFrom(backdrop, point, point + new Vector2(100, -40)); yield return null;
            Assert.That((world.ScreenToWorld(point + new Vector2(100, -40)) - before).magnitude, Is.LessThan(.001f), "the level follows the pointer");
            Assert.That(screen.Model.Dirty, Is.False, "moving the view is not a change to the level");
        }
    }
}
