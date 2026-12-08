using System.Collections;
using System.Linq;
using System.Reflection;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MotionCommotion.Tests
{
    [Category("Audio")]
    public sealed class SoundEffectTests
    {
        private GameplayScene scene;
        private FeedbackAudio Audio => scene.Audio;
        private AudioSource Voice => Field<AudioSource>(Audio, "gameplaySource");
        private AudioSource Outcome => Field<AudioSource>(Audio, "outcomeSource");
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("InGame");
            yield return null;
            scene = Object.FindAnyObjectByType<GameplayScene>();
            scene.Session.enabled = false;
            ConfigurationAuthoring.Set(Audio, "eurekaChance", 0f);
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return SceneManager.LoadSceneAsync("LevelEditor");
        }

        private void StartWait()
        {
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait));
            Assert.That(scene.Session.Run(), Is.True);
        }

        [UnityTest]
        public IEnumerator AuthoredClipsAreClassifiedAndTitleButtonsPlayClicks()
        {
            var assigned = Field<FeedbackSound[]>(Audio, "sounds").Where(x => x.Clip).ToArray();
            Assert.That(assigned.Length, Is.EqualTo(11));
            Assert.That(assigned.All(x => x.Category == AudioCategory.SoundEffects), Is.True);
            var effectSources = Field<AudioSource[]>(Audio, "additionalClickSources")
                .Concat(new[] { Field<AudioSource>(Audio, "uiSource"), Voice, Outcome });
            Assert.That(effectSources.Distinct().Count(), Is.EqualTo(6));
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            var titleAudio = Object.FindAnyObjectByType<FeedbackAudio>();
            var button = Object.FindObjectsByType<Button>().First(x => x.interactable &&
                                                                      x.GetComponent<ButtonFeedback>());
            button.onClick.Invoke();
            var sources = titleAudio.GetComponentsInChildren<AudioSource>();
            Assert.That(sources.Any(x => x.clip && x.clip.name == "MenuClick"), Is.True);
            Assert.That(Field<bool>(titleAudio, "idleEnabled"), Is.False);
        }

        [UnityTest]
        public IEnumerator ClickPitchDoesNotRetuneEarlierVoices()
        {
            Audio.PlayMenuClick();
            var first = Field<AudioSource>(Audio, "uiSource");
            float pitch = first.pitch;
            Audio.Emit(FeedbackCue.BlockPlaced);
            Assert.That(first.clip.name, Is.EqualTo("MenuClick"));
            Assert.That(first.pitch, Is.EqualTo(pitch));
            var second = Field<AudioSource[]>(Audio, "additionalClickSources")[0];
            Assert.That(second.clip.name, Is.EqualTo("BlockClick"));
            Assert.That(first.pitch, Is.InRange(.95f, 1.05f));
            Assert.That(second.pitch, Is.InRange(.95f, 1.05f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator EurekaOnlyRollsForAcceptedRunAndDoesNotRepeatOnResume()
        {
            ConfigurationAuthoring.Set(Audio, "eurekaChance", 1f);
            Assert.That(scene.Session.Run(), Is.False);
            Assert.That(Voice.clip, Is.Null);
            StartWait();
            Assert.That(Voice.clip.name, Is.EqualTo("Eureka"));
            Voice.Stop();
            scene.Session.TogglePause();
            scene.Session.TogglePause();
            Assert.That(Voice.isPlaying, Is.False);
            scene.Session.ResetExperiment();
            Assert.That(Voice.clip, Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator TeleportSuccessInterruptsVoiceAndQueuesWinThenRetryCancelsIt()
        {
            ConfigurationAuthoring.Set(Audio, "eurekaChance", 1f);
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction));
            var position = new ProgramCommand(CommandKind.Position);
            var inputs = position.Value.Expression.Inputs;
            inputs[0].Text = "8";
            inputs[1].Text = inputs[2].Text = inputs[3].Text = "0";
            scene.Session.Program.Commands.Add(position);
            Assert.That(scene.Session.Run(), Is.True);
            Assert.That(scene.Attempt.Outcome, Is.EqualTo(AttemptOutcome.Won));
            Assert.That(Voice.clip.name, Is.EqualTo("GotIt"));
            Assert.That(Outcome.clip.name, Is.EqualTo("Win"));
            Assert.That(Voice.pitch, Is.EqualTo(1));
            Assert.That(Outcome.pitch, Is.EqualTo(1));
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(Voice.isPlaying, Is.False);
            Assert.That(Outcome.isPlaying, Is.True);
            scene.Session.ResetExperiment();
            Assert.That(Voice.isPlaying || Outcome.isPlaying, Is.False);
            Assert.That(Outcome.clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator RealCollisionAlwaysReactsAndUsesSharedCooldown()
        {
            var ball = scene.Simulation.Ball;
            ball.Body.position += Vector2.up;
            ball.transform.position = ball.Body.position;
            ball.SetVelocity(Vector2.down * 3);
            Physics2D.SyncTransforms();
            int impacts = 0;
            ball.Impact += speed =>
            {
                if (speed >= 1)
                    impacts++;
            };
            StartWait();
            for (int i = 0; i < 60 && impacts == 0; i++)
                scene.Session.AdvanceOneStep();
            Assert.That(impacts, Is.GreaterThan(0));
            Assert.That(Voice.clip.name, Does.StartWith("Hurt"));
            Assert.That(Voice.pitch, Is.InRange(.95f, 1.05f));
            float cooldown = Field<float>(Audio, "nextImpactTime");
            Audio.SendMessage("Impact", 5f);
            Assert.That(Field<float>(Audio, "nextImpactTime"), Is.EqualTo(cooldown));
            yield return null;
        }

        [UnityTest]
        public IEnumerator IdleAlternatesAndMenusAndPauseSuppressIt()
        {
            ConfigurationAuthoring.Set(Audio, "idleRemaining", 0f);
            yield return null;
            string first = Voice.clip.name;
            Assert.That(first, Is.EqualTo("Idle1").Or.EqualTo("Idle2"));
            yield return new WaitForSecondsRealtime(1f);
            ConfigurationAuthoring.Set(Audio, "idleRemaining", 0f);
            yield return null;
            Assert.That(Voice.clip.name, Is.EqualTo(first == "Idle1" ? "Idle2" : "Idle1"));
            scene.Session.ResetExperiment();
            var settings = scene.GetComponentsInChildren<Button>(true).Single(x => x.name == "SettingsOpen");
            settings.onClick.Invoke();
            ConfigurationAuthoring.Set(Audio, "idleRemaining", 0f);
            yield return null;
            Assert.That(Voice.clip, Is.Null);
            scene.UI.CloseModal();
            StartWait();
            scene.Session.TogglePause();
            ConfigurationAuthoring.Set(Audio, "idleRemaining", 0f);
            yield return null;
            Assert.That(Voice.clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator FailurePlaysLoseOnceAndBlocksFurtherReactions()
        {
            var ball = scene.Simulation.Ball;
            ball.Body.position = new Vector2(0, -100);
            ball.transform.position = ball.Body.position;
            Physics2D.SyncTransforms();
            StartWait();
            scene.Session.AdvanceOneStep();
            Assert.That(scene.Attempt.Outcome, Is.EqualTo(AttemptOutcome.Lost));
            Assert.That(Voice.clip.name, Is.EqualTo("Lose"));
            Audio.SendMessage("Impact", 10f);
            Assert.That(Voice.clip.name, Is.EqualTo("Lose"));
            Assert.That(Outcome.clip, Is.Null);
            yield return null;
        }
    }
}
