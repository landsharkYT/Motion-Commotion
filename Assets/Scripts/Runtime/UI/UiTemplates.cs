using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    [CreateAssetMenu(menuName="Motion Commotion/UI templates")]
    public sealed class UiTemplates : ScriptableObject
    {
        public RectTransform Container;
        public Text Label;
        public Button Button;
        public DecimalInputField Input;
        public RectTransform Tooltip;
    }
}
