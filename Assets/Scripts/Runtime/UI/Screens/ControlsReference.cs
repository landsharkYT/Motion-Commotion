using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class ControlsReference : MonoBehaviour
    {
        [SerializeField]
        private Button back;
        [SerializeField]
        private Button[] tabs;
        [SerializeField]
        private RectTransform[] pages;
        [SerializeField]
        private ScrollRect scroll;
        private int selectedTab;
        public Button Back => back;
        public Button SelectedTab => tabs[selectedTab];
        public int TabIndex => selectedTab;

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => SelectTab(index));
            }
            SelectTab(0);
        }
        public void FocusTab()
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(SelectedTab.gameObject);
        }
        private void SelectTab(int index)
        {
            selectedTab = index;
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].GetComponent<Image>().color =
                    i == index ? new Color(.72f, .77f, .81f) : new Color(.89f, .9f, .92f);
            for (int i = 0; i < pages.Length; i++)
                pages[i].gameObject.SetActive(i == index);
            scroll.content = pages[index];
            LayoutRebuilder.ForceRebuildLayoutImmediate(pages[index]);
            scroll.verticalNormalizedPosition = 1;
        }
    }
}
