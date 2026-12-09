using UnityEngine;

namespace MotionCommotion
{
    [CreateAssetMenu(menuName = "Motion Commotion/Equation presentation")]
    public sealed class EquationPresentationSettings : ScriptableObject
    {
        [Header("Dynamic typography")]
        [SerializeField, Min(1)]
        private int symbolSize = 16;
        [SerializeField, Min(1)]
        private int inputSize = 14;
        [SerializeField, Min(1)]
        private int variableSize = 11;
        [SerializeField, Min(1)]
        private int editorSymbolSize = 22;
        [SerializeField]
        private Color ink = new Color(.12f, .14f, .16f);

        [Header("Block layout, canvas units")]
        [SerializeField]
        private Vector2 cardPadding = new Vector2(6, 8);
        [SerializeField, Min(0)]
        private float headerSpacing = 2;
        [SerializeField, Min(0)]
        private float termSpacing = 3;
        [SerializeField, Min(1)]
        private float inputHeight = 26;
        [SerializeField, Min(1)]
        private float minimumInputWidth = 36;
        [SerializeField, Min(1)]
        private float maximumInputWidth = 64;
        [SerializeField, Min(1)]
        private float inlineInputWidth = 48;

        [Header("Interaction colors")]
        [SerializeField]
        private Color inputError = new Color(.65f, .08f, .08f);
        [SerializeField]
        private Color invalidCard = new Color(1, .65f, .64f);
        [SerializeField]
        private Color executingCard = new Color(.65f, .94f, .6f);
        [SerializeField]
        private Color snapPreview = new Color(.15f, .55f, .35f, .35f);
        [SerializeField]
        private Color attachmentHighlight = new Color(.55f, .9f, .7f);
        [SerializeField]
        private Color inputHighlight = new Color(.2f, .65f, .4f, .3f);
        [SerializeField]
        private Color variableDrag = new Color(1, .93f, .6f);

        [Header("Equation editor family colors")]
        [SerializeField]
        private Color velocityColor = new Color(.72f, .85f, .57f);
        [SerializeField]
        private Color accelerationColor = new Color(.74f, .68f, .96f);
        [SerializeField]
        private Color positionColor = new Color(.98f, .70f, .75f);
        [SerializeField]
        private Color forceColor = new Color(.96f, .84f, .45f);
        [SerializeField]
        private Color weightColor = new Color(.59f, .86f, .80f);
        public Color FamilyColor(MotionCommotion.Core.FormulaId family)
        {
            switch (family)
            {
            case MotionCommotion.Core.FormulaId.AverageVelocity:
                return velocityColor;
            case MotionCommotion.Core.FormulaId.AverageAcceleration:
                return accelerationColor;
            case MotionCommotion.Core.FormulaId.MotionPosition:
                return positionColor;
            case MotionCommotion.Core.FormulaId.Force:
                return forceColor;
            case MotionCommotion.Core.FormulaId.Weight:
                return weightColor;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(family));
            }
        }

        public int SymbolSize => symbolSize;
        public int InputSize => inputSize;
        public int VariableSize => variableSize;
        public int EditorSymbolSize => editorSymbolSize;
        public Color Ink => ink;
        public Vector2 CardPadding => cardPadding;
        public float HeaderSpacing => headerSpacing;
        public float TermSpacing => termSpacing;
        public float InputHeight => inputHeight;
        public float MinimumInputWidth => minimumInputWidth;
        public float MaximumInputWidth => maximumInputWidth;
        public float InlineInputWidth => inlineInputWidth;
        public Color InputError => inputError;
        public Color InvalidCard => invalidCard;
        public Color ExecutingCard => executingCard;
        public Color SnapPreview => snapPreview;
        public Color AttachmentHighlight => attachmentHighlight;
        public Color InputHighlight => inputHighlight;
        public Color VariableDrag => variableDrag;
    }
}
