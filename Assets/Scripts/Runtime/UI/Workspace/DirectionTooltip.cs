using System.Globalization;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class DirectionTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform layer;
        internal void Bind(RectTransform layer) => this.layer = layer;
        private GameObject tooltip;
        public void OnPointerEnter(PointerEventData data)
        {
            if (!GetComponent<Button>().IsInteractable() || tooltip)
                return;
            var rect =
                Instantiate(layer.GetComponentInParent<UiTemplateScope>(true).Templates.Tooltip, layer);
            tooltip = rect.gameObject;
            tooltip.name = "DirectionTooltip";
            var source = (RectTransform)transform;
            rect.position = source.TransformPoint(new Vector2(source.rect.xMax, source.rect.yMin));
            var point = layer.InverseTransformPoint(rect.position);
            rect.localPosition =
                new Vector3(Mathf.Clamp(point.x, layer.rect.xMin + rect.rect.width, layer.rect.xMax),
                            Mathf.Clamp(point.y, layer.rect.yMin + rect.rect.height, layer.rect.yMax), 0);
        }
        public void OnPointerExit(PointerEventData data) => Hide();
        private void Update()
        {
            if (tooltip && !GetComponent<Button>().IsInteractable())
                Hide();
        }
        private void OnDisable() => Hide();
        private void Hide()
        {
            if (tooltip)
                Destroy(tooltip);
            tooltip = null;
        }
    }
}
