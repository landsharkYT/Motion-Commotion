using UnityEngine;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class CameraToolbar : MonoBehaviour
    {
        [SerializeField]
        private UIManager ui;
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private OrbCamera cameraFollow;
        [SerializeField]
        private Button centerCamera;
        private void Awake() => centerCamera.onClick.AddListener(() => cameraFollow.Recenter());
        private void Update()
        {
            centerCamera.interactable = ui.OpenModal == "" && !workspace.IsDragging;
            var icon = centerCamera.GetComponentInChildren<ControlIcon>();
            if (icon.Active != cameraFollow.IsFollowing)
            {
                icon.Active = cameraFollow.IsFollowing;
                icon.SetVerticesDirty();
            }
        }
    }
}
