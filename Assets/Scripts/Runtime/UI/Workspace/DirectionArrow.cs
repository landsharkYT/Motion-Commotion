using System.Globalization;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    [RequireComponent(typeof(ControlIcon))]
    public sealed class DirectionArrow : MonoBehaviour
    {
        private NumericInput input;
        private ControlIcon icon;
        public float Angle => icon.Angle;
        private void Awake() => icon = GetComponent<ControlIcon>();
        internal void Bind(NumericInput input) => this.input = input;
        private void LateUpdate()
        {
            if (input == null ||
                !double.TryParse(input.Text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                                 CultureInfo.InvariantCulture, out var angle) ||
                !FormulaEvaluator.Finite(angle))
                return;
            float value = (float)(angle % 360);
            if (icon.Angle == value)
                return;
            icon.Angle = value;
            icon.SetVerticesDirty();
        }
    }
}
