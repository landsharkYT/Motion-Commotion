using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MotionCommotion.Tests
{
    public sealed class LevelFileTests
    {
        private const string Valid = @"{
  ""formatVersion"": 1, ""name"": ""  Ramp Launch  "", ""description"": ""Launch the orb."",
  ""creator"": ""Jonathan"", ""created"": ""2026-12-06"", ""updated"": ""2026-12-07T10:00:00Z"", ""notes"": ""n"",
  ""preview"": ""ramp_preview"",
  ""objects"": [
    { ""id"": 0, ""coords"": [[1.5, -2]], ""scale"": [4, 1], ""colour"": [10, 20, 30], ""art"": null },
    { ""id"": 7, ""coords"": [[8, 0]], ""scale"": [2, 0.5], ""colour"": ""#FF007380"", ""art"": ""crate_wood"" },
    { ""id"": 9, ""coords"": [[0, 0]], ""scale"": [1, 1], ""colour"": [""#00ff00""] },
    { ""id"": 10, ""coords"": [[0, 0]], ""scale"": [1, 1], ""colour"": [1.0, 2, 3, 4], ""art"": ""  "" }
  ]
}";

        private static List<string> Errors(string json)
        {
            Assert.That(LevelFileReader.TryRead(json, out var level, out var errors), Is.False, "File should be rejected");
            Assert.That(level, Is.Null); Assert.That(errors, Is.Not.Empty); return errors;
        }
        private static void ExpectError(List<string> errors, string expected)
        { Assert.That(errors.Exists(e => e.Contains(expected)), Is.True, $"Expected an error containing '{expected}'. Got:\n" + string.Join("\n", errors)); }
        private static string WithObject(string obj) => "{\"formatVersion\":1,\"name\":\"L\",\"objects\":[" + obj + "]}";

        [Test]
        public void ValidFileReadsEveryField()
        {
            Assert.That(LevelFileReader.TryRead(Valid, out var level, out var errors), Is.True, string.Join("\n", errors));
            Assert.That(level.FormatVersion, Is.EqualTo(1));
            Assert.That(level.Name, Is.EqualTo("Ramp Launch"));
            Assert.That(level.Description, Is.EqualTo("Launch the orb."));
            Assert.That(level.Creator, Is.EqualTo("Jonathan"));
            Assert.That(level.Created, Is.EqualTo("2026-12-06"), "Dates must stay exactly as written");
            Assert.That(level.Updated, Is.EqualTo("2026-12-07T10:00:00Z"), "Dates must stay exactly as written");
            Assert.That(level.Notes, Is.EqualTo("n"));
            Assert.That(level.Preview, Is.EqualTo("ramp_preview"));
            Assert.That(level.Objects.Count, Is.EqualTo(4));
            var first = level.Objects[0];
            Assert.That(first.Id, Is.EqualTo(0)); Assert.That(first.Position, Is.EqualTo(new Vector2(1.5f, -2)));
            Assert.That(first.Scale, Is.EqualTo(new Vector2(4, 1))); Assert.That(first.Colour, Is.EqualTo(new Color32(10, 20, 30, 255)));
            Assert.That(first.Art, Is.Null);
            Assert.That(level.Objects[1].Colour, Is.EqualTo(new Color32(255, 0, 115, 128)));
            Assert.That(level.Objects[1].Art, Is.EqualTo("crate_wood"));
            Assert.That(level.Objects[2].Colour, Is.EqualTo(new Color32(0, 255, 0, 255)));
            Assert.That(level.Objects[2].Art, Is.Null, "Missing art means no art");
            Assert.That(level.Objects[3].Colour, Is.EqualTo(new Color32(1, 2, 3, 4)));
            Assert.That(level.Objects[3].Art, Is.Null, "Blank art means no art");
        }

        [Test]
        public void OptionalTextDefaultsToEmpty()
        {
            Assert.That(LevelFileReader.TryRead("{\"formatVersion\":1,\"name\":\"L\",\"objects\":[]}", out var level, out var errors), Is.True, string.Join("\n", errors));
            Assert.That(level.Description, Is.Empty); Assert.That(level.Creator, Is.Empty); Assert.That(level.Created, Is.Empty);
            Assert.That(level.Updated, Is.Empty); Assert.That(level.Notes, Is.Empty); Assert.That(level.Preview, Is.Null);
            Assert.That(level.Objects, Is.Empty);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"formatVersion\":1,")]
        [TestCase("[]")]
        [TestCase("{\"formatVersion\":1,\"name\":\"L\",\"objects\":[]} {}")]
        public void MalformedFilesAreRejected(string json) => Errors(json);

        [TestCase("{\"name\":\"L\",\"objects\":[]}", "\"formatVersion\" is required")]
        [TestCase("{\"formatVersion\":2,\"name\":\"L\",\"objects\":[]}", "newer level editor")]
        [TestCase("{\"formatVersion\":0,\"name\":\"L\",\"objects\":[]}", "1 or more")]
        [TestCase("{\"formatVersion\":\"1\",\"name\":\"L\",\"objects\":[]}", "whole number")]
        [TestCase("{\"formatVersion\":1,\"objects\":[]}", "\"name\" is required")]
        [TestCase("{\"formatVersion\":1,\"name\":\"   \",\"objects\":[]}", "\"name\" is required")]
        [TestCase("{\"formatVersion\":1,\"name\":5,\"objects\":[]}", "\"name\" must be text")]
        [TestCase("{\"formatVersion\":1,\"name\":\"L\",\"creator\":[],\"objects\":[]}", "\"creator\" must be text")]
        [TestCase("{\"formatVersion\":1,\"name\":\"L\"}", "\"objects\" is required")]
        [TestCase("{\"formatVersion\":1,\"name\":\"L\",\"objects\":{}}", "\"objects\" must be a list")]
        public void HeaderProblemsAreExplained(string json, string expected)
        { ExpectError(Errors(json), expected); }

        [TestCase("5", "must be an object")]
        [TestCase("{\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,0]}", "\"id\" is required")]
        [TestCase("{\"id\":1.5,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,0]}", "\"id\" must be a whole number")]
        [TestCase("{\"id\":0,\"scale\":[1,1],\"colour\":[0,0,0]}", "\"coords\" is required")]
        [TestCase("{\"id\":0,\"coords\":[0,0],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[0,0],[1,1]],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[0]],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[0,\"1\"]],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[NaN,0]],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[Infinity,0]],\"scale\":[1,1],\"colour\":[0,0,0]}", "exactly one [x, y]")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"colour\":[0,0,0]}", "\"scale\" is required")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1],\"colour\":[0,0,0]}", "greater than 0")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,0],\"colour\":[0,0,0]}", "greater than 0")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[-1,1],\"colour\":[0,0,0]}", "greater than 0")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1]}", "\"colour\" is required")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0]}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,256]}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,-1]}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,1.5]}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":\"FF0073\"}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":\"#FF007\"}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":\"#GG0073\"}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":\"red\"}", "\"colour\" must be")]
        [TestCase("{\"id\":0,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,0],\"art\":3}", "\"art\" must be text")]
        public void ObjectProblemsNameTheObject(string obj, string expected)
        {
            var errors = Errors(WithObject(obj));
            ExpectError(errors, expected);
            Assert.That(errors.TrueForAll(e => e.StartsWith("objects[0]")), Is.True, string.Join("\n", errors));
        }

        [Test]
        public void DuplicateIdsAreRejected()
        {
            const string item = "{\"id\":3,\"coords\":[[0,0]],\"scale\":[1,1],\"colour\":[0,0,0]}";
            ExpectError(Errors(WithObject(item + "," + item)), "objects[1]: id 3 is already used");
        }

        [Test]
        public void EveryErrorIsReportedAtOnce()
        {
            var errors = Errors("{\"formatVersion\":1,\"objects\":[{\"id\":0},{\"id\":\"x\"}]}");
            ExpectError(errors, "\"name\" is required");
            ExpectError(errors, "objects[0]: \"coords\" is required");
            ExpectError(errors, "objects[1]: \"id\" must be a whole number");
        }

        [Test]
        public void EveryShippedLevelFileIsValid()
        {
            var files = LevelFileReader.LoadAll();
            Assert.That(files, Is.Not.Empty, "Expected level files in Assets/Scenes/Application/Resources/LevelFiles");
            foreach (var file in files)
                Assert.That(file.IsValid, Is.True, $"{file.FileName}.json: " + string.Join("; ", file.Errors));
            for (int i = 1; i < files.Count; i++)
                Assert.That(System.StringComparer.OrdinalIgnoreCase.Compare(files[i - 1].FileName, files[i].FileName), Is.LessThanOrEqualTo(0), "Files must be ordered by name");
        }

        [Test]
        public void ArtLibraryFindsSpritesByName()
        {
            var texture = new Texture2D(2, 2); var library = ScriptableObject.CreateInstance<ArtLibrary>();
            var crate = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * .5f); crate.name = "crate_wood";
            var rock = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.one * .5f); rock.name = "rock";
            try
            {
                library.Sprites = new[] { null, crate, rock };
                Assert.That(library.TryGet("rock", out var found), Is.True); Assert.That(found, Is.SameAs(rock));
                Assert.That(library.TryGet("crate_wood", out found), Is.True); Assert.That(found, Is.SameAs(crate));
                Assert.That(library.TryGet("Rock", out found), Is.False, "Keys are case-sensitive"); Assert.That(found, Is.Null);
                Assert.That(library.TryGet(null, out _), Is.False); Assert.That(library.TryGet("", out _), Is.False);
            }
            finally { Object.DestroyImmediate(crate); Object.DestroyImmediate(rock); Object.DestroyImmediate(texture); Object.DestroyImmediate(library); }
        }
    }
}
