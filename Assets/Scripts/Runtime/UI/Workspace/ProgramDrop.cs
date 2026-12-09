using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    public sealed class ProgramDrop : MonoBehaviour, IDropHandler
    {
        [SerializeField]
        private BlockWorkspace workspace;
        public void OnDrop(PointerEventData data)
        {
            workspace.Gestures.DropCommand(data);
        }
    }
}
