using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    /// <summary>
    /// Draws the level being edited and turns pointer input on it into requests: press or drag an object, click empty space,
    /// pan and zoom. It does not change the level itself; LevelEditorScreen does. Objects are instances of the authored
    /// LevelObject prefab; the camera needs a Physics2DRaycaster so the EventSystem can reach them.
    /// </summary>
    public sealed class LevelEditorWorld : MonoBehaviour
    {
        public const float MinZoom = 1.5f, MaxZoom = 60f, DefaultZoom = 7f, FitMargin = 1.2f, ZoomStep = .85f;
        private const float SelectionPadding = .16f;

        [SerializeField] private Camera view;
        [SerializeField] private LevelObjectView objectTemplate;
        [SerializeField] private Transform objects;
        [SerializeField] private SpriteRenderer selectionFrame;

        private readonly Dictionary<int, LevelObjectView> views = new Dictionary<int, LevelObjectView>();
        private Vector2 grabOffset;

        public Camera View => view;
        public IReadOnlyDictionary<int, LevelObjectView> Views => views;
        public SpriteRenderer SelectionFrame => selectionFrame;

        /// <summary>An object was pressed: select it.</summary>
        public event Action<int> ObjectPressed;
        /// <summary>An object was dragged; the position is already snapped to the grid.</summary>
        public event Action<int, Vector2> ObjectDragged;
        /// <summary>Empty space was clicked.</summary>
        public event Action BackgroundClicked;

        /// <summary>Replaces every drawn object.</summary>
        public void Show(IReadOnlyList<LevelObject> items)
        {
            foreach (var shown in views.Values) { shown.gameObject.SetActive(false); Destroy(shown.gameObject); }
            views.Clear();
            for (int i = 0; i < items.Count; i++) Draw(items[i], i);
            Select(null);
            Physics2D.SyncTransforms();
        }

        /// <summary>Draws one object, creating it if needed. <paramref name="order"/> is its place in the level's list; later objects draw on top.</summary>
        public void Refresh(LevelObject item, int order)
        {
            Draw(item, order);
            Physics2D.SyncTransforms();
        }

        public void Remove(int id)
        {
            if (!views.TryGetValue(id, out var shown)) return;
            views.Remove(id); shown.gameObject.SetActive(false); Destroy(shown.gameObject);
        }

        /// <summary>Outlines the selected object, or hides the outline.</summary>
        public void Select(LevelObject item)
        {
            selectionFrame.gameObject.SetActive(item != null);
            if (item == null) return;
            selectionFrame.transform.localPosition = new Vector3(item.Position.x, item.Position.y, selectionFrame.transform.localPosition.z);
            selectionFrame.size = item.Scale + Vector2.one * SelectionPadding;
        }

        public Vector2 ScreenToWorld(Vector2 screen) => view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -view.transform.position.z));
        public Vector2 WorldToScreen(Vector2 world) => view.WorldToScreenPoint(new Vector3(world.x, world.y, 0));
        private float UnitsPerPixel => 2 * view.orthographicSize / view.pixelHeight;

        /// <summary>Moves the view by a screen-space distance, so the level follows the pointer.</summary>
        public void Pan(Vector2 screenDelta) => view.transform.position -= (Vector3)(screenDelta * UnitsPerPixel);

        /// <summary>Zooms one step in (positive) or out (negative), keeping the point under the pointer still.</summary>
        public void Zoom(Vector2 screenPoint, float direction)
        {
            if (direction == 0) return;
            var before = ScreenToWorld(screenPoint);
            view.orthographicSize = Mathf.Clamp(view.orthographicSize * (direction > 0 ? ZoomStep : 1 / ZoomStep), MinZoom, MaxZoom);
            view.transform.position += (Vector3)(before - ScreenToWorld(screenPoint));
        }

        /// <summary>Fits <paramref name="content"/> (or the origin at the default zoom) into the visible part of the screen.</summary>
        public void Frame(Rect? content, Rect visibleScreen)
        {
            if (visibleScreen.width < 1 || visibleScreen.height < 1) visibleScreen = view.pixelRect;
            Vector2 target = Vector2.zero; float size = DefaultZoom;
            if (content.HasValue)
            {
                var area = content.Value; target = area.center;
                float unitsPerPixel = Mathf.Max(area.width * FitMargin / visibleScreen.width, area.height * FitMargin / visibleScreen.height);
                size = Mathf.Clamp(unitsPerPixel * view.pixelHeight / 2, 4, MaxZoom);
            }
            view.orthographicSize = size;
            var offset = (visibleScreen.center - view.pixelRect.center) * UnitsPerPixel;
            view.transform.position = new Vector3(target.x - offset.x, target.y - offset.y, view.transform.position.z);
        }

        internal void Press(LevelObjectView shown) => ObjectPressed?.Invoke(shown.Id);
        internal void BeginDrag(LevelObjectView shown, Vector2 screen) => grabOffset = (Vector2)shown.transform.position - ScreenToWorld(screen);
        internal void Drag(LevelObjectView shown, Vector2 screen) => ObjectDragged?.Invoke(shown.Id, LevelEditorModel.SnapPoint(ScreenToWorld(screen) + grabOffset));
        internal void ClickBackground() => BackgroundClicked?.Invoke();

        private void Draw(LevelObject item, int order)
        {
            if (!views.TryGetValue(item.Id, out var shown))
            {
                shown = Instantiate(objectTemplate, objects);
                shown.Bind(this, item.Id);
                views[item.Id] = shown;
            }
            shown.Show(item, order);
        }
    }
}
