using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    [Category("CharacterAndGoals")]
    public sealed class BallAppearanceTests
    {
        private GameplayScene scene;
        private BallBody ball;
        private BallAppearance appearance;
        private SpriteRenderer Face => appearance.transform.Find("Face").GetComponent<SpriteRenderer>();
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("InGame");
            yield return null;
            scene = Object.FindAnyObjectByType<GameplayScene>();
            scene.Session.enabled = false;
            ball = scene.Simulation.Ball;
            appearance = ball.GetComponentInChildren<BallAppearance>();
        }
        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return SceneManager.LoadSceneAsync("LevelEditor");
        }
        private void Move(Vector2 position)
        {
            ball.Body.position = position;
            ball.transform.position = position;
            Physics2D.SyncTransforms();
        }
        private void Wait(string seconds = "1")
        {
            var wait = new ProgramCommand(CommandKind.Wait);
            wait.Value.Text = seconds;
            scene.Session.Program.Commands.Add(wait);
        }

        [UnityTest]
        public IEnumerator AuthoredLayersShareCoordinatesAndLeavePhysicsUnchanged()
        {
            Assert.That(appearance, Is.Not.Null);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Neutral));
            Assert.That(Face.sprite.name, Is.EqualTo("ball_neutral_face"));
            var collider = ball.GetComponent<CircleCollider2D>();
            Assert.That(collider.radius, Is.EqualTo(.5f));
            Assert.That(collider.offset, Is.EqualTo(Vector2.zero));
            Assert.That(ball.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(ball.GetComponentsInChildren<Collider2D>().Length, Is.EqualTo(1));
            Assert.That(ball.GetComponent<MeshRenderer>().enabled, Is.False);
            var renderers = appearance.GetComponentsInChildren<SpriteRenderer>();
            Assert.That(renderers.Length, Is.EqualTo(4));
            foreach (var renderer in renderers)
            {
                Assert.That(renderer.sprite.rect.size, Is.EqualTo(new Vector2(400, 400)));
                Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(280));
                Assert.That(renderer.sprite.pivot.x, Is.EqualTo(201).Within(.01));
                Assert.That(renderer.sprite.pivot.y, Is.EqualTo(192).Within(.01));
                Assert.That(renderer.color, Is.EqualTo(Color.white));
            }
            var mask = appearance.GetComponentInChildren<SpriteMask>();
            Assert.That(
                mask.sprite,
                Is.SameAs(appearance.transform.Find("BodyFill").GetComponent<SpriteRenderer>().sprite));
            Assert.That(mask.isCustomRangeActive, Is.False);
            Assert.That(appearance.transform.Find("Shine").GetComponent<SpriteRenderer>().maskInteraction,
                        Is.EqualTo(SpriteMaskInteraction.VisibleInsideMask));
            Assert.That(appearance.GetComponent<SortingGroup>(), Is.Not.Null);
            string screenshot = Path.GetFullPath("docs/verification/screenshots/ball-character-neutral.png");
            if (File.Exists(screenshot))
                File.Delete(screenshot);
            ScreenCapture.CaptureScreenshot(screenshot);
            yield return new WaitForSecondsRealtime(.15f);
            var capture = new Texture2D(2, 2);
            try
            {
                capture.LoadImage(File.ReadAllBytes(screenshot));
                var camera = scene.GetComponentsInChildren<Camera>().Single(x => x.name == "PhysicsCamera");
                var bounds = Face.bounds;
                var low = camera.WorldToScreenPoint(bounds.min);
                var high = camera.WorldToScreenPoint(bounds.max);
                int shinePixels = 0;
                for (int y = Mathf.Max(0, (int)low.y); y < Mathf.Min(capture.height, high.y); y++)
                    for (int x = Mathf.Max(0, (int)low.x); x < Mathf.Min(capture.width, high.x); x++)
                    {
                        Color32 pixel = capture.GetPixel(x, y);
                        if (Mathf.Abs(pixel.r - 213) <= 3 && Mathf.Abs(pixel.g - 207) <= 3 &&
                            Mathf.Abs(pixel.b - 215) <= 3)
                            shinePixels++;
                    }
                Assert.That(shinePixels, Is.GreaterThan(10),
                            "Shine must actually render inside the masked body.");
            }
            finally
            {
                Object.Destroy(capture);
            }
            ball.Body.rotation = 135;
            yield return null;
            Assert.That(Quaternion.Angle(appearance.transform.rotation, ball.transform.rotation),
                        Is.LessThan(.01));
            Assert.That(ball.Body.rotation, Is.EqualTo(135));
            Assert.That(ball.Body.constraints, Is.EqualTo(RigidbodyConstraints2D.None));
        }

        [UnityTest]
        public IEnumerator SupportFlightDescentAndRealImpactSelectTheRightFaces()
        {
            ConfigurationAuthoring.Set(appearance, "minimumImpactSpeed", 1000f);
            Wait();
            Assert.That(scene.Session.Run(), Is.True);
            scene.Session.AdvanceOneStep();
            yield return null;
            Assert.That(appearance.IsGrounded, Is.True);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Neutral));
            ball.SetVelocity(Vector2.up * 4);
            yield return null;
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            Move(Vector2.up * 2);
            ball.SetVelocity(Vector2.down);
            yield return null;
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            ConfigurationAuthoring.Set(appearance, "minimumImpactSpeed", 1f);
            scene.Audio.enabled = false;
            int impacts = 0;
            ball.Impact += speed =>
            {
                if (speed >= 1)
                    impacts++;
            };
            for (int i = 0; i < 100 && impacts == 0; i++)
                scene.Session.AdvanceOneStep();
            Assert.That(impacts, Is.GreaterThan(0));
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Neutral));
        }

        [UnityTest]
        public IEnumerator HurtRetriggersAndPauseAndMenusFreezeItsRemainingDuration()
        {
            Move(Vector2.up * 2);
            Wait();
            Assert.That(scene.Session.Run(), Is.True);
            appearance.SendMessage("Impact", .5f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            appearance.SendMessage("Impact", 3f);
            yield return new WaitForSecondsRealtime(.1f);
            appearance.SendMessage("Impact", 3f);
            yield return new WaitForSecondsRealtime(.12f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            scene.Session.TogglePause();
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            scene.Session.TogglePause();
            var layout = scene.GetComponentInChildren<GameplayLayout>();
            var menu = Field<Button>(layout, "menu");
            menu.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(scene.Session.State, Is.EqualTo(SessionState.Running));
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            menu.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
        }

        [UnityTest]
        public IEnumerator TeleportWinOverridesHurtAndLossStaysHurtOffscreenUntilRetry()
        {
            Wait("0.1");
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction));
            var position = new ProgramCommand(CommandKind.Position);
            position.Value.Expression.Inputs[0].Text = "8";
            for (int i = 1; i < 4; i++)
                position.Value.Expression.Inputs[i].Text = "0";
            scene.Session.Program.Commands.Add(position);
            Assert.That(scene.Session.Run(), Is.True);
            appearance.SendMessage("Impact", 3f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            for (int i = 0; i < 10 && scene.Session.State == SessionState.Running; i++)
                scene.Session.AdvanceOneStep();
            Assert.That(scene.Attempt.Outcome, Is.EqualTo(AttemptOutcome.Won));
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            appearance.SendMessage("Impact", 3f);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            scene.Session.ResetExperiment();
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Neutral));
            scene.Session.Program.Commands.Clear();
            Move(new Vector2(0, -100));
            Wait();
            Assert.That(scene.Session.Run(), Is.True);
            scene.Session.AdvanceOneStep();
            Assert.That(scene.Attempt.Outcome, Is.EqualTo(AttemptOutcome.Lost));
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Hurt));
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Face.sprite.name, Is.EqualTo("ball_hurt_face"));
            scene.Session.ResetExperiment();
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Neutral));
        }

        [UnityTest]
        public IEnumerator WallContactDoesNotCountAsStandingAndVisualTuningDoesNotResizeCollider()
        {
            Move(Vector2.up * 3);
            ball.SetGravity(0);
            var wall = new GameObject("TestWall");
            wall.transform.position = new Vector3(.8f, 3);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(.5f, 3);
            Physics2D.SyncTransforms();
            ConfigurationAuthoring.Set(appearance, "minimumImpactSpeed", 1000f);
            Wait();
            Assert.That(scene.Session.Run(), Is.True);
            ball.SetVelocity(Vector2.right);
            for (int i = 0; i < 10; i++)
                scene.Session.AdvanceOneStep();
            yield return null;
            Assert.That(appearance.IsGrounded, Is.False);
            Assert.That(appearance.Expression, Is.EqualTo(BallExpression.Happy));
            ConfigurationAuthoring.Set(appearance, "visualScale", 1.1f);
            ConfigurationAuthoring.Set(appearance, "visualOffset", new Vector2(.1f, .2f));
            ball.Body.rotation = 90;
            yield return null;
            Assert.That(appearance.transform.localScale, Is.EqualTo(Vector3.one * 1.1f));
            Assert.That(Vector2.Distance((Vector2)appearance.transform.position,
                                         ball.transform.TransformPoint(new Vector2(.1f, .2f))),
                        Is.LessThan(.001));
            Assert.That(ball.GetComponent<CircleCollider2D>().radius, Is.EqualTo(.5f));
            Object.Destroy(wall);
        }
    }
}
