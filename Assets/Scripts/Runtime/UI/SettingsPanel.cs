using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private UIManager ui;
        [SerializeField] private SceneNavigator navigation;
        [SerializeField] private Button close,controlsOpen,returnTitle;
        public Button Close=>close;
        public Button ControlsOpen=>controlsOpen;
        private void Awake()
        {
            close.onClick.AddListener(ui.CloseModal);
            controlsOpen.onClick.AddListener(ui.OpenControls);
            returnTitle.onClick.AddListener(navigation.BackToTitle);
        }
    }
}
