using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class GameplayLayout : MonoBehaviour
    {
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private OrbCamera cameraFollow;
        [SerializeField]
        private RectTransform blocks, active, world;
        [SerializeField]
        private GameObject visibilityMenu;
        [SerializeField]
        private Button menu, closeBlocks, closeActive, toggleBlocks, toggleActive;
        public bool BlocksOpen { get; private set; } = true;
        public bool ActiveOpen { get; private set; } = true;
        public bool MenuOpen => visibilityMenu.activeSelf;
        private void Start()
        {
            menu.onClick.AddListener(() => visibilityMenu.SetActive(!visibilityMenu.activeSelf));
            closeBlocks.onClick.AddListener(() => SetPanels(false, ActiveOpen));
            closeActive.onClick.AddListener(() => SetPanels(BlocksOpen, false));
            toggleBlocks.onClick.AddListener(() => SetPanels(!BlocksOpen, ActiveOpen));
            toggleActive.onClick.AddListener(() => SetPanels(BlocksOpen, !ActiveOpen));
            SetPanels(true, true);
        }
        public void HideMenu() => visibilityMenu.SetActive(false);
        public void SetPanels(bool showBlocks, bool showActive)
        {
            workspace.EndDrag();
            BlocksOpen = showBlocks;
            ActiveOpen = showActive;
            blocks.gameObject.SetActive(showBlocks);
            active.gameObject.SetActive(showActive);
            Position(blocks, 0, .2f);
            Position(active, showBlocks ? .2f : 0, showBlocks ? .4f : .2f);
            float left = (showBlocks ? .2f : 0) + (showActive ? .2f : 0);
            Position(world, left, 1);
            cameraFollow.SetViewport(left);
            HideMenu();
        }
        private static void Position(RectTransform rect, float left, float right)
        {
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
