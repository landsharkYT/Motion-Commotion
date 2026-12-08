using UnityEngine;

namespace MotionCommotion
{
    public enum MusicMode
    {
        Menu,
        Level
    }

    public sealed class MusicPlayback : MonoBehaviour
    {
        [SerializeField]
        private MusicMode mode;
        [SerializeField, Tooltip("Level music stays silent when this attempt is configured as Sandbox.")]
        private LevelAttempt attempt;
        [SerializeField]
        private AudioSource firstSource, secondSource;
        [SerializeField]
        private AudioClip menuTrack, firstTrack, secondTrack;

        public AudioCategory Category => AudioCategory.Music;
        private AudioSource nextSource;
        private bool nextIsFirst;
        private double nextStart;
        private double schedulingLead;
        private bool alternating;

        private void OnEnable()
        {
            AudioVolumes.Changed += ApplyVolume;
            ApplyVolume();
            if (mode == MusicMode.Menu)
            {
                firstSource.clip = menuTrack;
                firstSource.loop = true;
                firstSource.Play();
                return;
            }
            if (!attempt || !attempt.UsesLevel)
                return;
            alternating = true;
            nextIsFirst = Random.value < .5f;
            nextSource = firstSource;
            nextStart = AudioSettings.dspTime + .05;
            ScheduleNext();
        }
        private void ApplyVolume()
        {
            firstSource.volume = secondSource.volume = AudioVolumes.Gain(Category);
        }
        private void ScheduleNext()
        {
            var clip = nextIsFirst ? firstTrack : secondTrack;
            nextSource.clip = clip;
            nextSource.loop = false;
            nextSource.pitch = 1;
            nextSource.PlayScheduled(nextStart);
            double duration = (double)clip.samples / clip.frequency;
            nextStart += duration;
            schedulingLead = System.Math.Min(1, duration * .5);
            nextSource = nextSource == firstSource ? secondSource : firstSource;
            nextIsFirst = !nextIsFirst;
        }
        private void Update()
        {
            if (alternating && AudioSettings.dspTime >= nextStart - schedulingLead)
                ScheduleNext();
        }
        private void OnDisable()
        {
            AudioVolumes.Changed -= ApplyVolume;
            alternating = false;
            firstSource.Stop();
            secondSource.Stop();
            firstSource.clip = secondSource.clip = null;
        }
    }
}
