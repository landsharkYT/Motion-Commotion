using System.Globalization;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class DirectionAttachment : MonoBehaviour,IDropHandler
    {
        public BlockWorkspace Workspace;
        public ProgramCommand Target;
        public bool AcceptDirection;
        public Image Highlight;
        public Color RestingColor;
        public void OnDrop(PointerEventData data) { Workspace.DropCommand(data); data.Use(); }
    }
    public sealed class DirectionArrow : MonoBehaviour
    {
        public NumericInput Input;
        public ControlIcon Icon;
        private void LateUpdate()
        {
            if(Input==null || !double.TryParse(Input.Text,NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var angle) || !FormulaEvaluator.Finite(angle)) return;
            float value=(float)(angle%360);
            if(Icon.Angle==value) return; Icon.Angle=value; Icon.SetVerticesDirty();
        }
    }
    public sealed class DirectionTooltip : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
    {
        public RectTransform Layer;
        public Font Font;
        private GameObject tooltip;
        public void OnPointerEnter(PointerEventData data)
        {
            if(!GetComponent<Button>().IsInteractable() || tooltip) return;
            var rect=UiFactory.Rect("DirectionTooltip",Layer); tooltip=rect.gameObject;
            rect.pivot=Vector2.one; rect.sizeDelta=new Vector2(130,26);
            var source=(RectTransform)transform; rect.position=source.TransformPoint(new Vector2(source.rect.xMax,source.rect.yMin));
            var point=Layer.InverseTransformPoint(rect.position);
            rect.localPosition=new Vector3(Mathf.Clamp(point.x,Layer.rect.xMin+rect.rect.width,Layer.rect.xMax),Mathf.Clamp(point.y,Layer.rect.yMin+rect.rect.height,Layer.rect.yMax),0);
            var image=tooltip.AddComponent<Image>(); image.color=Color.white; image.raycastTarget=false;
            var label=UiFactory.Text("TooltipText",rect,Font,"Remove Direction",13); UiFactory.Stretch(label.rectTransform); label.alignment=TextAnchor.MiddleCenter;
            tooltip.AddComponent<CanvasGroup>().blocksRaycasts=false;
        }
        public void OnPointerExit(PointerEventData data)=>Hide();
        private void Update() { if(tooltip && !GetComponent<Button>().IsInteractable()) Hide(); }
        private void OnDisable()=>Hide();
        private void Hide() { if(tooltip) Destroy(tooltip); tooltip=null; }
    }
}
