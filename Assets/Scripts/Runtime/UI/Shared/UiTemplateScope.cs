using UnityEngine;
using UnityEngine.Serialization;

namespace MotionCommotion
{
    public sealed class UiTemplateScope : MonoBehaviour
    {
        [SerializeField]
        private EquationPresentationSettings presentation;
        public EquationPresentationSettings Presentation => presentation;
        [SerializeField, FormerlySerializedAs("Templates")]
        private UiTemplates templates;
        public UiTemplates Templates => templates;
        [SerializeField, FormerlySerializedAs("Audio"), FormerlySerializedAs("audio")]
        private FeedbackAudio audioFeedback;
        public FeedbackAudio Audio => audioFeedback;
    }
}
