using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    /// <summary>One level object drawn in the level editor: a coloured rectangle you can press and drag. Lives on the LevelObject prefab.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class LevelObjectView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IScrollHandler
    {
        private const int FirstSortingOrder = 10;
        private const float LayerDepth = .001f;

        [SerializeField] private SpriteRenderer body;
        private LevelEditorWorld world;

        public int Id { get; private set; }
        public SpriteRenderer Body => body;

        internal void Bind(LevelEditorWorld owner, int id) { world = owner; Id = id; name = "Object" + id; }

        internal void Show(LevelObject item, int order)
        {
            // Later objects sit slightly nearer the camera so the topmost one is the one you press.
            transform.localPosition = new Vector3(item.Position.x, item.Position.y, -LayerDepth * (order + 1));
            transform.localScale = new Vector3(item.Scale.x, item.Scale.y, 1);
            body.color = item.Colour;
            body.sortingOrder = FirstSortingOrder + order;
        }

        public void OnPointerDown(PointerEventData eventData) { if (eventData.button == PointerEventData.InputButton.Left) world.Press(this); }

        // The left button moves the object; the other buttons pan the view, as they do over empty space.
        public void OnBeginDrag(PointerEventData eventData)
        { if (eventData.button == PointerEventData.InputButton.Left) world.BeginDrag(this, eventData.position); }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) world.Drag(this, eventData.position);
            else world.Pan(eventData.delta);
        }

        public void OnScroll(PointerEventData eventData) => world.Zoom(eventData.position, eventData.scrollDelta.y);
    }
}
