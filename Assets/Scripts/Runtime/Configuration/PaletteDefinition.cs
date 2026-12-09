using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using MotionCommotion.Core;

namespace MotionCommotion
{
    [CreateAssetMenu(menuName = "Motion Commotion/Palette entry")]
    public sealed class PaletteDefinition : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("IsFormula")]
        private bool isFormula;
        public bool IsFormula => isFormula;
        [SerializeField, FormerlySerializedAs("Command")]
        [Tooltip("Used when Is Formula is off: Direction or Wait.")]
        private CommandKind command;
        public CommandKind Command => command;
        [SerializeField, FormerlySerializedAs("Formula")]
        [Tooltip("Used when Is Formula is on. Its catalog defines the output and input order.")]
        private FormulaId formula;
        public FormulaId Formula => formula;
        [SerializeField, FormerlySerializedAs("Color")]
        private Color color = new Color(.82f, .84f, .87f);
        public Color Color => color;
        [SerializeField, FormerlySerializedAs("Defaults")]
        [Tooltip("Equations use catalog input order. Direction and Wait use only the first value.")]
        private string[] defaults;
        public IReadOnlyList<string> Defaults => defaults;
        internal void InitializeVariant(FormulaId variant, Color tint)
        {
            isFormula = true;
            formula = variant;
            color = tint;
        }
        public FormulaExpression CreateExpression()
        {
            var expression = new FormulaExpression(Formula);
            ApplyDefaults(expression);
            return expression;
        }
        public ProgramCommand CreateCommand()
        {
            var command = new ProgramCommand(Command);
            if (command.Value.Expression != null)
                ApplyDefaults(command.Value.Expression);
            else if (Defaults != null && Defaults.Count > 0)
                command.Value.Text = Defaults[0];
            return command;
        }
        private void ApplyDefaults(FormulaExpression expression)
        {
            if (Defaults == null)
                return;
            for (int i = 0; i < Mathf.Min(Defaults.Count, expression.Inputs.Length); i++)
                expression.Inputs[i].Text = Defaults[i];
        }
    }

}
