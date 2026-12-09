using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private SceneNavigator navigation;
        [SerializeField]
        private Button close, controlsOpen, returnTitle;
        [SerializeField]
        private Slider master, music, soundEffects;
        public Button Close => close;
        public Button ControlsOpen => controlsOpen;
        private void Awake()
        {
            close.onClick.AddListener(ui.CloseModal);
            controlsOpen.onClick.AddListener(ui.OpenControls);
            returnTitle.onClick.AddListener(navigation.BackToTitle);
            master.onValueChanged.AddListener(AudioVolumes.SetMaster);
            music.onValueChanged.AddListener(AudioVolumes.SetMusic);
            soundEffects.onValueChanged.AddListener(AudioVolumes.SetSoundEffects);
        }
        private void OnEnable()
        {
            AudioVolumes.Changed += RefreshVolumes;
            RefreshVolumes();
        }
        private void OnDisable() => AudioVolumes.Changed -= RefreshVolumes;
        private void RefreshVolumes()
        {
            master.SetValueWithoutNotify(AudioVolumes.Master);
            music.SetValueWithoutNotify(AudioVolumes.Music);
            soundEffects.SetValueWithoutNotify(AudioVolumes.SoundEffects);
        }
    }
}
