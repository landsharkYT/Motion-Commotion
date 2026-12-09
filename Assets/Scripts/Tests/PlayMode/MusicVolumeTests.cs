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
    public sealed class MusicVolumeTests
    {
        private static readonly string[] Keys = { "MotionCommotion.Audio.Master",
                                                  "MotionCommotion.Audio.Music",
                                                  "MotionCommotion.Audio.SoundEffects" };
        private readonly bool[] existed = new bool[3];
        private readonly float[] saved = new float[3];
        private GameplayScene scene;
        private MusicPlayback music;
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);
        private AudioSource MusicSource => Field<AudioSource>(music, "firstSource");

        [UnitySetUp]
        public IEnumerator Load()
        {
            for (int i = 0; i < Keys.Length; i++)
            {
                existed[i] = PlayerPrefs.HasKey(Keys[i]);
                saved[i] = PlayerPrefs.GetFloat(Keys[i]);
            }
            AudioVolumes.SetMaster(1);
            AudioVolumes.SetMusic(.5f);
            AudioVolumes.SetSoundEffects(1);
            yield return SceneManager.LoadSceneAsync("InGame");
            yield return null;
            scene = Object.FindAnyObjectByType<GameplayScene>();
            scene.Session.enabled = false;
            ConfigurationAuthoring.Set(scene.Audio, "eurekaChance", 0f);
            music = scene.GetComponentInChildren<MusicPlayback>();
        }
        [UnityTearDown]
        public IEnumerator Unload()
        {
            yield return SceneManager.LoadSceneAsync("LevelEditor");
            for (int i = 0; i < Keys.Length; i++)
            {
                if (existed[i])
                    PlayerPrefs.SetFloat(Keys[i], saved[i]);
                else
                    PlayerPrefs.DeleteKey(Keys[i]);
            }
            PlayerPrefs.Save();
        }
        private SettingsPanel OpenSettings()
        {
            scene.GetComponentsInChildren<Button>(true)
                .Single(x => x.name == "SettingsOpen")
                .onClick.Invoke();
            return scene.GetComponentInChildren<SettingsPanel>(true);
        }

        [UnityTest]
        public IEnumerator AuthoredSlidersChangeLiveCategoryGainsAndKeepClipVolumes()
        {
            var panel = OpenSettings();
            var master = Field<Slider>(panel, "master");
            var musicSlider = Field<Slider>(panel, "music");
            var effects = Field<Slider>(panel, "soundEffects");
            Assert.That(new[] { master, musicSlider, effects }.All(x => x.IsInteractable()), Is.True);
            var labels = panel.GetComponentsInChildren<Text>().Select(x => x.text).ToArray();
            Assert.That(labels, Does.Contain("Master").And.Contain("Music").And.Contain("Sound effects"));
            var buttonSound =
                Field<FeedbackSound[]>(scene.Audio, "sounds").Single(x => x.Cue == FeedbackCue.Button);
            ConfigurationAuthoring.Set(buttonSound, "volume", .3f);
            scene.Audio.PlayMenuClick();
            var sources = scene.Audio.GetComponentsInChildren<AudioSource>()
                              .Where(x => x.clip && x.clip.name == "MenuClick")
                              .ToArray();
            var click = sources.Single(x => Mathf.Approximately(x.volume, .3f));
            effects.value = .25f;
            Assert.That(click.volume, Is.EqualTo(.075f).Within(.0001));
            Assert.That(MusicSource.volume, Is.EqualTo(.5f));
            master.value = .4f;
            Assert.That(click.volume, Is.EqualTo(.03f).Within(.0001));
            Assert.That(MusicSource.volume, Is.EqualTo(.2f).Within(.0001));
            Assert.That(effects.value, Is.EqualTo(.25f));
            Assert.That(musicSlider.value, Is.EqualTo(.5f));
            musicSlider.value = 0;
            Assert.That(MusicSource.volume, Is.Zero);
            effects.value = 0;
            scene.Audio.Emit(FeedbackCue.Lost);
            Assert.That(Field<AudioSource>(scene.Audio, "gameplaySource").volume, Is.Zero);
            master.value = 0;
            Assert.That(AudioVolumes.Music, Is.Zero);
            Assert.That(buttonSound.Volume, Is.EqualTo(.3f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SavedLevelsReachTitleAndMenuTrackContinuesAcrossLevelSelect()
        {
            var panel = OpenSettings();
            Field<Slider>(panel, "master").value = .75f;
            Field<Slider>(panel, "music").value = .35f;
            Field<Slider>(panel, "soundEffects").value = .2f;
            scene.UI.CloseModal();
            panel = OpenSettings();
            Assert.That(Field<Slider>(panel, "music").value, Is.EqualTo(.35f));
            Assert.That(PlayerPrefs.GetFloat(Keys[1]), Is.EqualTo(.35f));
            yield return SceneManager.LoadSceneAsync("Title");
            yield return null;
            var title = Object.FindAnyObjectByType<TitleScreen>();
            var menuMusic = Object.FindAnyObjectByType<MusicPlayback>();
            var source = Field<AudioSource>(menuMusic, "firstSource");
            Assert.That(source.clip.name, Is.EqualTo("Menu"));
            Assert.That(source.loop, Is.True);
            Assert.That(source.volume, Is.EqualTo(.75f * .35f).Within(.0001));
            yield return new WaitForSecondsRealtime(.1f);
            int sample = source.timeSamples;
            Field<Button>(title, "play").onClick.Invoke();
            yield return new WaitForSecondsRealtime(.05f);
            Assert.That(title.IsSelection, Is.True);
            Assert.That(source.timeSamples, Is.GreaterThanOrEqualTo(sample));
            Assert.That(Object.FindObjectsByType<AudioListener>().Length, Is.EqualTo(1));
            yield return SceneManager.LoadSceneAsync("InGame");
            yield return null;
            scene = Object.FindAnyObjectByType<GameplayScene>();
            panel = OpenSettings();
            Assert.That(Field<Slider>(panel, "master").value, Is.EqualTo(.75f));
            Assert.That(Field<Slider>(panel, "soundEffects").value, Is.EqualTo(.2f));
        }

        [UnityTest]
        public IEnumerator ShortTracksAlternateOnTheAudioClockAndMutingKeepsTheirTimeline()
        {
            music.enabled = false;
            var a = AudioClip.Create("TestMusic1", 12000, 1, 48000, false);
            var b = AudioClip.Create("TestMusic2", 16800, 1, 48000, false);
            try
            {
                ConfigurationAuthoring.Set(music, "firstTrack", a);
                ConfigurationAuthoring.Set(music, "secondTrack", b);
                music.enabled = true;
                var first = MusicSource;
                var second = Field<AudioSource>(music, "secondSource");
                var initial = first.clip;
                double firstEnd = Field<double>(music, "nextStart");
                AudioVolumes.SetMusic(0);
                yield return new WaitForSecondsRealtime((float)(firstEnd - AudioSettings.dspTime) + .04f);
                Assert.That(second.clip, Is.SameAs(initial == a ? b : a));
                Assert.That(second.isPlaying, Is.True);
                Assert.That(second.timeSamples, Is.GreaterThan(0));
                Assert.That(second.volume, Is.Zero);
                double secondEnd = Field<double>(music, "nextStart");
                AudioVolumes.SetMusic(.5f);
                Assert.That(second.volume, Is.EqualTo(.5f));
                yield return new WaitForSecondsRealtime((float)(secondEnd - AudioSettings.dspTime) + .04f);
                Assert.That(first.clip, Is.SameAs(initial));
                Assert.That(first.isPlaying, Is.True);
                music.enabled = false;
                Assert.That(first.isPlaying || second.isPlaying, Is.False);
                Assert.That(first.clip, Is.Null);
            }
            finally
            {
                music.enabled = false;
                Object.Destroy(a);
                Object.Destroy(b);
            }
        }

        [UnityTest]
        public IEnumerator PauseAndRetryPreserveMusicAndSandboxHasNone()
        {
            scene.Session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait));
            Assert.That(scene.Session.Run(), Is.True);
            scene.Session.TogglePause();
            yield return new WaitForSecondsRealtime(.1f);
            var clip = MusicSource.clip;
            int sample = MusicSource.timeSamples;
            double next = Field<double>(music, "nextStart");
            scene.Session.ResetExperiment();
            yield return new WaitForSecondsRealtime(.05f);
            Assert.That(MusicSource.clip, Is.SameAs(clip));
            Assert.That(MusicSource.timeSamples, Is.GreaterThan(sample));
            Assert.That(Field<double>(music, "nextStart"), Is.EqualTo(next));
            yield return SceneManager.LoadSceneAsync("Sandbox");
            yield return null;
            var sandbox = Object.FindAnyObjectByType<MusicPlayback>();
            Assert.That(Field<AudioSource>(sandbox, "firstSource").clip, Is.Null);
            Assert.That(Field<AudioSource>(sandbox, "secondSource").clip, Is.Null);
        }

        [UnityTest]
        public IEnumerator PreferencesHaveDefaultsAndClampValuesAtTheirBoundary()
        {
            foreach (string key in Keys)
                PlayerPrefs.DeleteKey(key);
            Assert.That(AudioVolumes.Master, Is.EqualTo(1));
            Assert.That(AudioVolumes.Music, Is.EqualTo(.5f));
            Assert.That(AudioVolumes.SoundEffects, Is.EqualTo(1));
            AudioVolumes.SetMusic(-3);
            Assert.That(AudioVolumes.Music, Is.Zero);
            AudioVolumes.SetMusic(3);
            Assert.That(AudioVolumes.Music, Is.EqualTo(1));
            AudioVolumes.SetMusic(float.NaN);
            Assert.That(AudioVolumes.Music, Is.EqualTo(1));
            PlayerPrefs.SetFloat(Keys[1], float.PositiveInfinity);
            Assert.That(AudioVolumes.Music, Is.EqualTo(.5f));
            yield return null;
        }
    }
}
