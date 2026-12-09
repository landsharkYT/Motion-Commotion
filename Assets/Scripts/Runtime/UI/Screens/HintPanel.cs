using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class HintPanel : MonoBehaviour
    {
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private LevelAttempt attempt;
        [SerializeField]
        private Button close;
        [SerializeField]
        private Text content;
        public Button Close => close;
        private void Awake()
        {
            close.onClick.AddListener(ui.CloseModal);
            content.text = attempt ? attempt.Definition.Hint : "";
        }
    }
}
