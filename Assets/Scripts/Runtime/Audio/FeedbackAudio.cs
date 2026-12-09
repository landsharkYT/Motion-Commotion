using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Events;

namespace MotionCommotion
{
    public enum FeedbackCue
    {
        None,
        Button,
        BlockPlaced,
        BlockRemoved,
        Run,
        Pause,
        Resume,
        Reset,
        Clear,
        EquationConfirmed,
        Won,
        Lost,
        GoalReached,
        IdleOne,
        IdleTwo,
        HurtOne,
        HurtTwo,
        HurtThree,
        Eureka
    }
    public enum AudioCategory
    {
        [InspectorName("Sound effects")] SoundEffects,
        Music
    }
    [Serializable]
    public sealed class FeedbackSound
    {
        [SerializeField, FormerlySerializedAs("Cue")]
        private FeedbackCue cue;
        public FeedbackCue Cue => cue;
        [SerializeField, FormerlySerializedAs("Clip")]
        private AudioClip clip;
        public AudioClip Clip => clip;
        [SerializeField]
        private AudioCategory category = AudioCategory.SoundEffects;
        public AudioCategory Category => category;
        [Range(0, 1)]
        [SerializeField, FormerlySerializedAs("Volume")]
        private float volume = 1;
        public float Volume => volume;
        [SerializeField, FormerlySerializedAs("OnTriggered")]
        private UnityEvent onTriggered = new UnityEvent();
        public UnityEvent OnTriggered => onTriggered;
    }
    public sealed class FeedbackAudio : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private AudioSource uiSource, gameplaySource;
        [SerializeField,
         Tooltip("Independent click voices keep random pitch from changing an existing click.")]
        private AudioSource[] additionalClickSources = Array.Empty<AudioSource>();
        [SerializeField, Tooltip("Dedicated source for Win, scheduled immediately after GotIt.")]
        private AudioSource outcomeSource;
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private GameplayLayout layout;
        [Header("Sound effects")]
        [SerializeField, Tooltip("Enable idle reactions in InGame. Disabled on Title and Sandbox.")]
        private bool idleEnabled;
        [SerializeField, Min(.1f)]
        private float idleMinimumSeconds = 5, idleMaximumSeconds = 60;
        [SerializeField, Min(0), Tooltip("Minimum collision relative speed, in metres per second.")]
        private float minimumImpactSpeed = 1;
        [SerializeField, Min(0), Tooltip("Real seconds between Hurt reactions, shared by all three clips.")]
        private float impactCooldownSeconds = .75f;
        [SerializeField, Range(0, 1)]
        private float eurekaChance = .5f;
        [SerializeField, Range(.5f, 2)]
        private float minimumPitch = .95f, maximumPitch = 1.05f;
        [SerializeField]
        private FeedbackSound[] sounds = Array.Empty<FeedbackSound>();
        public event Action<FeedbackCue> Triggered;
        private AudioSource[] clickSources;
        private int nextClickVoice;
        private bool nextIdleIsOne, outcomePlaying;
        private float idleRemaining, nextImpactTime;
        private double voiceEndsAt;
        private void Awake()
        {
            clickSources = new AudioSource[additionalClickSources.Length + 1];
            clickSources[0] = uiSource;
            Array.Copy(additionalClickSources, 0, clickSources, 1, additionalClickSources.Length);
        }
        private void OnEnable()
        {
            AudioVolumes.Changed += ApplyVolumes;
            nextIdleIsOne = UnityEngine.Random.value < .5f;
            ResetPlayback();
            if (workspace)
                workspace.Feedback += Emit;
            if (!session)
                return;
            session.Started += Run;
            session.Paused += Pause;
            session.Resumed += Resume;
            session.ResetCompleted += Reset;
            session.Cleared += Clear;
            session.AttemptCompleted += Outcome;
            session.Simulation.Ball.Impact += Impact;
        }
        private void OnDisable()
        {
            AudioVolumes.Changed -= ApplyVolumes;
            ResetPlayback();
            if (workspace)
                workspace.Feedback -= Emit;
            if (!session)
                return;
            session.Started -= Run;
            session.Paused -= Pause;
            session.Resumed -= Resume;
            session.ResetCompleted -= Reset;
            session.Cleared -= Clear;
            session.AttemptCompleted -= Outcome;
            session.Simulation.Ball.Impact -= Impact;
        }
        private void Run()
        {
            Emit(FeedbackCue.Run);
            if (UnityEngine.Random.value < eurekaChance)
                PlayVoice(FeedbackCue.Eureka);
        }
        private void Pause() => Emit(FeedbackCue.Pause);
        private void Resume() => Emit(FeedbackCue.Resume);
        private void Reset()
        {
            ResetPlayback();
            Emit(FeedbackCue.Reset);
        }
        private void Clear() => Emit(FeedbackCue.Clear);
        private void Outcome()
        {
            if (session.Attempt && session.Attempt.UsesLevel)
                Emit(session.Attempt.Outcome == AttemptOutcome.Won ? FeedbackCue.Won : FeedbackCue.Lost);
        }
        public void Emit(FeedbackCue cue)
        {
            if (cue == FeedbackCue.None || !isActiveAndEnabled)
                return;
            Triggered?.Invoke(cue);
            var sound = Find(cue);
            if (sound != null)
                sound.OnTriggered.Invoke();
            if (cue == FeedbackCue.Won || cue == FeedbackCue.Lost)
            {
                PlayOutcome(cue);
                return;
            }
            if (cue == FeedbackCue.Button || cue == FeedbackCue.BlockPlaced)
                PlayClick(cue);
        }
        public void PlayMenuClick()
        {
            if (isActiveAndEnabled)
                PlayClick(FeedbackCue.Button);
        }
        private FeedbackSound Find(FeedbackCue cue) => Array.Find(sounds, sound => sound.Cue == cue);
        private bool VariedPitch(FeedbackCue cue) => cue == FeedbackCue.Button
            || cue == FeedbackCue.BlockPlaced || cue == FeedbackCue.HurtOne || cue == FeedbackCue.HurtTwo
            || cue == FeedbackCue.HurtThree;
        private bool Prepare(AudioSource source, FeedbackSound sound)
        {
            if (!source || sound == null || !sound.Clip)
                return false;
            source.Stop();
            source.clip = sound.Clip;
            source.volume = sound.Volume * AudioVolumes.Gain(sound.Category);
            source.pitch = VariedPitch(sound.Cue) ? UnityEngine.Random.Range(minimumPitch, maximumPitch) : 1;
            return true;
        }
        private void ApplyVolumes()
        {
            foreach (var source in clickSources)
                ApplyVolume(source);
            ApplyVolume(gameplaySource);
            ApplyVolume(outcomeSource);
        }
        private void ApplyVolume(AudioSource source)
        {
            if (!source || !source.clip)
                return;
            var sound = Array.Find(sounds, entry => entry.Clip == source.clip);
            if (sound != null)
                source.volume = sound.Volume * AudioVolumes.Gain(sound.Category);
        }
        private void PlayClick(FeedbackCue cue)
        {
            for (int i = 0; i < clickSources.Length; i++)
            {
                int index = (nextClickVoice + i) % clickSources.Length;
                if (clickSources[index] && !clickSources[index].isPlaying)
                {
                    nextClickVoice = index;
                    break;
                }
            }
            var source = clickSources[nextClickVoice];
            if (Prepare(source, Find(cue)))
                source.Play();
            nextClickVoice = (nextClickVoice + 1) % clickSources.Length;
        }
        private void PlayVoice(FeedbackCue cue)
        {
            if (!Prepare(gameplaySource, Find(cue)))
                return;
            gameplaySource.Play();
            voiceEndsAt = AudioSettings.dspTime + gameplaySource.clip.length / gameplaySource.pitch;
            ScheduleIdle();
        }
        private void PlayOutcome(FeedbackCue cue)
        {
            if (outcomePlaying)
                return;
            outcomePlaying = true;
            gameplaySource.Stop();
            outcomeSource.Stop();
            if (cue == FeedbackCue.Lost)
            {
                PlayVoice(cue);
                return;
            }
            double start = AudioSettings.dspTime;
            double winStart = start;
            if (Prepare(gameplaySource, Find(FeedbackCue.GoalReached)))
            {
                gameplaySource.PlayScheduled(start);
                winStart += (double)gameplaySource.clip.samples / gameplaySource.clip.frequency;
            }
            if (Prepare(outcomeSource, Find(FeedbackCue.Won)))
                outcomeSource.PlayScheduled(winStart);
        }
        private void Impact(float speed)
        {
            if (!isActiveAndEnabled || !session || session.State != SessionState.Running || outcomePlaying ||
                speed < minimumImpactSpeed || Time.unscaledTime < nextImpactTime)
                return;
            nextImpactTime = Time.unscaledTime + impactCooldownSeconds;
            PlayVoice((FeedbackCue)((int)FeedbackCue.HurtOne + UnityEngine.Random.Range(0, 3)));
        }
        private void ScheduleIdle() => idleRemaining = UnityEngine.Random.Range(idleMinimumSeconds,
                                                                                idleMaximumSeconds);
        private void ResetPlayback()
        {
            if (gameplaySource)
            {
                gameplaySource.Stop();
                gameplaySource.clip = null;
            }
            if (outcomeSource)
            {
                outcomeSource.Stop();
                outcomeSource.clip = null;
            }
            outcomePlaying = false;
            voiceEndsAt = 0;
            nextImpactTime = float.NegativeInfinity;
            ScheduleIdle();
        }
        private void Update()
        {
            if (!idleEnabled || !session || !session.Attempt || !session.Attempt.UsesLevel ||
                outcomePlaying ||
                (session.State != SessionState.Ready && session.State != SessionState.Running) ||
                (ui && ui.ModalOpen) || (layout && layout.MenuOpen) || AudioSettings.dspTime < voiceEndsAt)
                return;
            idleRemaining -= Time.unscaledDeltaTime;
            if (idleRemaining > 0)
                return;
            PlayVoice(nextIdleIsOne ? FeedbackCue.IdleOne : FeedbackCue.IdleTwo);
            nextIdleIsOne = !nextIdleIsOne;
            ScheduleIdle();
        }
        private void OnValidate()
        {
            idleMinimumSeconds = Mathf.Max(.1f, idleMinimumSeconds);
            idleMaximumSeconds = Mathf.Max(idleMinimumSeconds, idleMaximumSeconds);
            minimumImpactSpeed = Mathf.Max(0, minimumImpactSpeed);
            impactCooldownSeconds = Mathf.Max(0, impactCooldownSeconds);
            minimumPitch = Mathf.Clamp(minimumPitch, .5f, 2);
            maximumPitch = Mathf.Clamp(maximumPitch, minimumPitch, 2);
        }
    }
}
