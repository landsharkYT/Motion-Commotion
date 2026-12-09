using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace MotionCommotion
{
    public sealed class BlockWorkspace : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private UIManager ui;
        [Header("Authored workspace")]
        [SerializeField]
        private RectTransform palette, program, dragLayer;
        [SerializeField]
        private BlockCard cardPrefab;
        [SerializeField]
        private CanvasGroup editingGroup;
        [SerializeField]
        private Text notice;
        [SerializeField]
        private Text[] sections;
        private BlockPresentation presentation;
        private bool rebuild;
        public event Action<FeedbackCue> Feedback;
        public MotionCommotionSession Session => session;
        public RectTransform ProgramContainer => program;
        public WorkspaceDragDrop Gestures { get; private set; }
        public bool IsDragging => Gestures != null && Gestures.IsDragging;
        public string Notice => notice ? notice.text : "";
        public bool HasInvalidDraft => presentation != null && presentation.HasInvalidDraft;
        internal RectTransform PaletteRoot => palette;
        internal RectTransform DragLayer => dragLayer;
        internal BlockCard CardPrefab => cardPrefab;
        internal CanvasGroup EditingGroup => editingGroup;
        internal Text NoticeLabel => notice;
        internal Text[] Sections => sections;
        internal void Emit(FeedbackCue cue) => Feedback?.Invoke(cue);
        private void Awake()
        {
            presentation = new BlockPresentation(this);
            Gestures = new WorkspaceDragDrop(this, presentation);
        }
        private void Start() => presentation.Initialize();
        private void LateUpdate()
        {
            if (rebuild)
            {
                rebuild = false;
                Rebuild();
            }
            presentation.Tick();
        }
        private void OnDisable() => Gestures?.EndDrag();
        private void OnDestroy()
        {
            presentation?.Dispose();
            DestroyCreatedEntries();
        }
        public bool CommitEdits(Transform scope = null) => presentation.CommitEdits(scope);
        public void Rebuild()
        {
            Gestures.EndDrag();
            ProgramEditing.InitializeAttachments(session.Program);
            presentation.Rebuild();
            session.ProgramChanged();
        }
        public void EndDrag() => Gestures.EndDrag();
        internal void RequestRebuild() => rebuild = true;
        internal void EditEquation(FormulaExpression expression) => ui.OpenEquationEditor(expression);
        internal void ChangedProgram(FeedbackCue cue)
        {
            rebuild = true;
            notice.text = "";
            Emit(cue);
        }
        internal void EditInput(NumericInput input, InputDefinition definition, string value)
        {
            if (!session.Editable)
                return;
            if (definition.Dimension == Dimension.Mass)
                session.EditMass(value);
            else
            {
                input.Text = value;
                session.ProgramChanged();
            }
        }
        internal void RemoveCommand(ProgramCommand command)
        {
            if (!session.Editable)
                return;
            if (ProgramEditing.Remove(session.Program, command))
                ChangedProgram(FeedbackCue.BlockRemoved);
        }
        internal void RemoveExpression(NumericInput input)
        {
            if (!session.Editable)
                return;
            input.Expression = null;
            ChangedProgram(FeedbackCue.BlockRemoved);
        }
        internal void UnlinkDirection(ProgramCommand equation)
        {
            if (session.Editable && ProgramEditing.Unlink(session.Program, equation))
                ChangedProgram(FeedbackCue.BlockRemoved);
        }
        internal void PlaceCommand(ProgramCommand command, bool existing, int index)
        {
            if (existing && !ProgramEditing.Move(session.Program, command, index))
            {
                notice.text = "Invalid placement";
                return;
            }
            if (!existing)
                session.Program.Commands.Insert(Mathf.Clamp(index, 0, session.Program.Commands.Count),
                                                command);
            ChangedProgram(FeedbackCue.BlockPlaced);
        }
        internal void AttachCommand(ProgramCommand command, DirectionAttachment dock)
        {
            bool applied = dock.AcceptDirection
                ? ProgramEditing.AttachDirection(session.Program, command, dock.Target)
                : ProgramEditing.AttachEquation(session.Program, command, dock.Target);
            if (applied)
                ChangedProgram(FeedbackCue.BlockPlaced);
            else
                notice.text = "Invalid placement";
        }
        internal void RemovePayload(DragPayload payload)
        {
            if (payload.Command != null)
            {
                if (!ProgramEditing.Remove(session.Program, payload.Command))
                    return;
            }
            else if (payload.Source != null)
                payload.Source.Expression = null;
            else
                return;
            ChangedProgram(FeedbackCue.BlockRemoved);
        }
        internal void NestFormula(NumericInput source, NumericInput target, FormulaExpression expression)
        {
            if (source != null)
                source.Expression = null;
            target.Expression = expression;
            ChangedProgram(FeedbackCue.BlockPlaced);
        }

        internal static FormulaExpression CopyExpression(FormulaExpression source)
        {
            var copy = new FormulaExpression(source.Formula);
            for (int i = 0; i < copy.Inputs.Length; i++)
            {
                copy.Inputs[i].Text = source.Inputs[i].Text;
                if (source.Inputs[i].Expression != null)
                    copy.Inputs[i].Expression = CopyExpression(source.Inputs[i].Expression);
            }
            return copy;
        }
        internal static ProgramCommand CommandFrom(DragPayload payload)
        {
            var entry = payload.Palette;
            if (entry.IsFormula)
            {
                if (FormulaVariants.IsPure(payload.TemplateExpression.Formula))
                    return null;
                var command =
                    new ProgramCommand(EquationCommands.ForFormula(payload.TemplateExpression.Formula));
                command.Value.Expression = CopyExpression(payload.TemplateExpression);
                return command;
            }
            var result = new ProgramCommand(entry.Command);
            result.Value.Text = payload.TemplateCommand.Value.Text;
            return result;
        }

        private readonly List<PaletteDefinition> createdEntries = new List<PaletteDefinition>();
        public IEnumerable<FormulaId> AvailableVariants =>
            presentation.Templates.Where(x => x.Value.TemplateExpression != null)
                .Select(x => x.Value.TemplateExpression.Formula);
        public bool AddVariant(FormulaExpression source, FormulaId variant)
        {
            if (AvailableVariants.Contains(variant))
                return false;
            var entry = ScriptableObject.CreateInstance<PaletteDefinition>();
            entry.name = variant.ToString();
            entry.InitializeVariant(variant, presentation.PaletteColor(variant, null));
            createdEntries.Add(entry);
            var expression = session.Editable
                ? FormulaVariants.Rearrange(source, variant, session.Program.Mass)
                : FormulaVariants.Rearrange(source, variant, (double)session.Simulation.Ball.Mass);
            presentation.Palette(entry, expression);
            var card = presentation.Templates.Last().Key;
            var wait = sections.Single(section => section.text == "Wait Blocks");
            card.transform.SetSiblingIndex(wait.transform.GetSiblingIndex());
            presentation.Tick();
            StartCoroutine(RevealVariant(card));
            Emit(FeedbackCue.EquationConfirmed);
            return true;
        }
        private IEnumerator RevealVariant(BlockCard card)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            var scroll = palette.GetComponentInParent<ScrollRect>();
            float range = palette.rect.height - scroll.viewport.rect.height;
            float top = -((RectTransform)card.transform).anchoredPosition.y;
            if (range > 0)
                scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(top / range);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(card.EquationEdit.gameObject);
        }
        private void DestroyCreatedEntries()
        {
            foreach (var entry in createdEntries)
                if (entry)
                    Destroy(entry);
        }
    }
}
