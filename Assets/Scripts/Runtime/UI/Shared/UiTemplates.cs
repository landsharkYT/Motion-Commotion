using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace MotionCommotion
{
    [CreateAssetMenu(menuName = "Motion Commotion/UI templates")]
    public sealed class UiTemplates : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("Container")]
        private RectTransform container;
        public RectTransform Container => container;
        [SerializeField, FormerlySerializedAs("Label")]
        private Text label;
        public Text Label => label;
        [SerializeField, FormerlySerializedAs("Button")]
        private Button button;
        public Button Button => button;
        [SerializeField, FormerlySerializedAs("Input")]
        private DecimalInputField input;
        public DecimalInputField Input => input;
        [SerializeField, FormerlySerializedAs("Tooltip")]
        private RectTransform tooltip;
        public RectTransform Tooltip => tooltip;
    }
}
