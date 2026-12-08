using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class BlockCard : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("Header")]
        private RectTransform header;
        public RectTransform Header => header;
        [SerializeField, FormerlySerializedAs("Title")]
        private Text title;
        public Text Title => title;
        [SerializeField, FormerlySerializedAs("Remove")]
        private Button remove;
        public Button Remove => remove;
        [SerializeField, FormerlySerializedAs("EquationEdit")]
        private Button equationEdit;
        public Button EquationEdit => equationEdit;
        [SerializeField, FormerlySerializedAs("Body")]
        private RectTransform body;
        public RectTransform Body => body;
        [SerializeField, FormerlySerializedAs("Background")]
        private Image background;
        public Image Background => background;
        [SerializeField, FormerlySerializedAs("Error")]
        private Text error;
        public Text Error => error;
        public Color BaseColor { get; internal set; }
        public void ShowEquationEdit(bool visible)
        {
            EquationEdit.interactable = visible;
            EquationEdit.navigation =
                new Navigation { mode = visible ? Navigation.Mode.Automatic : Navigation.Mode.None };
            EquationEdit.transition = Selectable.Transition.ColorTint;
            var icon = EquationEdit.GetComponentInChildren<EquationEditIcon>(true);
            if (icon)
                icon.color = visible ? new Color(.12f, .14f, .16f) : new Color(.6f, .6f, .6f);
            EquationEdit.gameObject.SetActive(visible);
            EquationEdit.transform.parent.gameObject.SetActive(visible || Remove.gameObject.activeSelf);
        }
    }
}
