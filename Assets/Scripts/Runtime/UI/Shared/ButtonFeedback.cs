using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    [RequireComponent(typeof(Button))]
    public sealed class ButtonFeedback : MonoBehaviour
    {
        [SerializeField]
        private FeedbackAudio audioFeedback;
        [SerializeField]
        private FeedbackCue cue = FeedbackCue.Button;
        public void Bind(FeedbackAudio feedback) => audioFeedback = feedback;
        public void SuppressDefault() => cue = FeedbackCue.None;
        private void Awake()
        {
            if (!audioFeedback)
                audioFeedback = GetComponentInParent<UiTemplateScope>(true)?.Audio;
            GetComponent<Button>().onClick.AddListener(Activate);
        }
        private void Activate()
        {
            if (GetComponent<Button>().IsInteractable() && audioFeedback)
            {
                if (cue == FeedbackCue.None)
                    audioFeedback.PlayMenuClick();
                else
                    audioFeedback.Emit(cue);
            }
        }
    }
}
