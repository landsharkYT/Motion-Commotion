using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    public sealed class BlockDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private WorkspaceDragDrop gestures;
        public DragPayload Payload { get; private set; }
        internal void Bind(WorkspaceDragDrop gestures, DragPayload payload)
        {
            this.gestures = gestures;
            Payload = payload;
        }
        public void OnBeginDrag(PointerEventData data) => gestures.BeginDrag(Payload, data);
        public void OnDrag(PointerEventData data) => gestures.MoveDrag(data);
        public void OnEndDrag(PointerEventData data) => gestures.EndDrag();
    }
}
