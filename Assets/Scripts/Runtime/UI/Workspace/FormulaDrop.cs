using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MotionCommotion
{
    public sealed class FormulaDrop : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private WorkspaceDragDrop gestures;
        public NumericInput Input { get; private set; }
        public Dimension Dimension { get; private set; }
        public FormulaExpression Owner { get; private set; }
        internal void Bind(WorkspaceDragDrop gestures, NumericInput input, Dimension dimension,
                           FormulaExpression owner)
        {
            this.gestures = gestures;
            Input = input;
            Dimension = dimension;
            Owner = owner;
        }
        public void OnPointerEnter(PointerEventData data) => gestures.HighlightInput(this, true);
        public void OnPointerExit(PointerEventData data) => gestures.HighlightInput(this, false);
        public void OnDrop(PointerEventData data)
        {
            if (gestures.IsFormulaDrag)
                gestures.DropFormula(Input, Dimension, Owner);
            else
                gestures.DropCommand(data);
            data.Use();
        }
    }
}
