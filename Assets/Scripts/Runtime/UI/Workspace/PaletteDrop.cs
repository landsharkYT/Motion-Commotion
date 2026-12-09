using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    public sealed class PaletteDrop : MonoBehaviour, IDropHandler
    {
        [SerializeField]
        private BlockWorkspace workspace;
        public void OnDrop(PointerEventData data)
        {
            workspace.Gestures.DropOnPalette();
            data.Use();
        }
    }
}
