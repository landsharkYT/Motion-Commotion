using MotionCommotion.Core;

namespace MotionCommotion
{
    public sealed class DragPayload
    {
        public PaletteDefinition Palette { get; private set; }
        public ProgramCommand Command { get; private set; }
        public ProgramCommand TemplateCommand { get; private set; }
        public FormulaExpression TemplateExpression { get; private set; }
        public FormulaExpression Expression { get; private set; }
        public NumericInput Source { get; private set; }
        public bool IsFormula => TemplateExpression != null || Expression != null;
        private DragPayload()
        {
        }
        internal static DragPayload FromPalette(PaletteDefinition entry, FormulaExpression equation = null)
        {
            return new DragPayload { Palette = entry,
                                     TemplateExpression =
                                         entry.IsFormula ? equation ?? entry.CreateExpression() : null,
                                     TemplateCommand = entry.IsFormula ? null : entry.CreateCommand() };
        }
        internal static DragPayload FromCommand(ProgramCommand command) => new DragPayload {
            Command = command
        };
        internal static DragPayload FromExpression(FormulaExpression expression, NumericInput source) =>
            new DragPayload { Expression = expression, Source = source };
    }
}
