using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    /// <summary>Empty space behind the level objects: click to deselect, drag to pan, scroll to zoom. Needs a large BoxCollider2D.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class LevelEditorBackdrop : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        [SerializeField] private LevelEditorWorld world;

        public void OnPointerClick(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) world.ClickBackground(); }
        public void OnBeginDrag(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData) => world.Pan(eventData.delta);
        public void OnScroll(PointerEventData eventData) => world.Zoom(eventData.position, eventData.scrollDelta.y);
    }
}
