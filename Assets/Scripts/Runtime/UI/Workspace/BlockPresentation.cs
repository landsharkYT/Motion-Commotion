using System;
using System.Collections.Generic;
using System.Linq;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

using static UnityEngine.Object;
namespace MotionCommotion
{
    internal sealed partial class BlockPresentation
    {
        private EquationPresentationSettings Style => UiFactory.Presentation(workspace.transform);
        private readonly BlockWorkspace workspace;
        private MotionCommotionSession session => workspace.Session;
        private RectTransform palette => workspace.PaletteRoot;
        private RectTransform program => workspace.ProgramContainer;
        private RectTransform dragLayer => workspace.DragLayer;
        private BlockCard cardPrefab => workspace.CardPrefab;
        private CanvasGroup editingGroup => workspace.EditingGroup;
        private Text notice => workspace.NoticeLabel;
        private Text[] sections => workspace.Sections;
        private Font Font => session.Settings.Font;
        private readonly List<KeyValuePair<string, BlockCard>> cards =
            new List<KeyValuePair<string, BlockCard>>();
        private readonly List<KeyValuePair<BlockCard, DragPayload>> templates =
            new List<KeyValuePair<BlockCard, DragPayload>>();
        internal IReadOnlyList<KeyValuePair<string, BlockCard>> Cards => cards;
        internal IReadOnlyList<KeyValuePair<BlockCard, DragPayload>> Templates => templates;
        private readonly List<InputField> massFields = new List<InputField>();
        private readonly Dictionary<NumericInput, List<InputField>> fields =
            new Dictionary<NumericInput, List<InputField>>();
        private readonly Dictionary<NumericInput, Text> errors = new Dictionary<NumericInput, Text>();
        private bool rejectedGesture;
        private int rejectedFrame = -1;
        private string DisplayedMass =>
            session.Editable ? session.Program.Mass : NumericRules.Normalize(session.Simulation.Ball.Mass);
        internal BlockPresentation(BlockWorkspace workspace)
        {
            this.workspace = workspace;
        }
        private bool Owns(Transform item) =>
            item.IsChildOf(palette) || item.IsChildOf(program) || item.IsChildOf(dragLayer);
        private IEnumerable<NumericEditor> OwnedEditors() => new[] { palette, program, dragLayer }.SelectMany(
            root => root.GetComponentsInChildren<NumericEditor>(true));
        internal bool HasInvalidDraft => OwnedEditors().Any(editor => editor.BlocksRun && editor.Invalid);
        private void RejectedEdit()
        {
            rejectedFrame = Time.frameCount;
            rejectedGesture = PointerHeld();
        }
        private static bool PointerHeld() => Mouse.current != null && Mouse.current.leftButton.isPressed
            || Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
        internal bool CommitEdits(Transform scope = null)
        {
            bool valid = true;
            foreach (var editor in OwnedEditors())
                if ((editor.BlocksRun || scope && editor.transform.IsChildOf(scope)) && editor.Dirty &&
                    !editor.Commit())
                    valid = false;
            return valid && !rejectedGesture && rejectedFrame != Time.frameCount;
        }
        private void DraftChanged()
        {
            session.ReportInputDraft(HasInvalidDraft);
            foreach (var pair in fields)
                foreach (var field in pair.Value)
                    if (field && fieldWidths.ContainsKey(field))
                        SizeField(field, field.text);
        }
        internal bool IsInline(BlockCard card) => inlineCards.TryGetValue(card, out var inline) && inline;
        internal void Tick()
        {
            RefreshWidths();
            UpdateFeedback();
            if (!PointerHeld())
                rejectedGesture = false;
        }
        internal void Dispose()
        {
            session.Changed -= OnChanged;
        }
        internal void Initialize()
        {
            ConfigureVerticalScroll(palette);
            ConfigureVerticalScroll(program);
            program.GetComponent<VerticalLayoutGroup>().padding.bottom = 100;
            Section("Direction Blocks");
            foreach (var entry in session.Settings.Palette.Where(x => x && !x.IsFormula &&
                                                                     x.Command == CommandKind.Direction))
                Palette(entry);
            Section("Equation Blocks");
            foreach (var entry in session.Settings.Palette.Where(x => x && x.IsFormula))
                Palette(entry);
            Section("Wait Blocks");
            foreach (var entry in session.Settings.Palette.Where(x => x && !x.IsFormula &&
                                                                     x.Command == CommandKind.Wait))
                Palette(entry);
            session.Changed += OnChanged;
            workspace.Rebuild();
        }
        private void Section(string title)
        {
            sections.Single(x => x.text == title).transform.SetAsLastSibling();
        }
        internal void Palette(PaletteDefinition entry, FormulaExpression template = null)
        {
            var card = Instantiate(cardPrefab, palette);
            card.name = "Palette_" + entry.name;
            card.Remove.gameObject.SetActive(false);
            card.Error.gameObject.SetActive(false);
            card.ShowEquationEdit(entry.IsFormula);
            card.BaseColor = entry.Color;
            card.Background.color = entry.Color;
            PrepareCard(card, () => PanelWidth(palette),
                        entry.IsFormula                              ? FormulaWidth(entry.Formula)
                            : entry.Command == CommandKind.Direction ? 196
                                                                     : 100);
            var payload = DragPayload.FromPalette(entry, template);
            if (entry.IsFormula)
            {
                PopulateEquation(card, payload.TemplateExpression, null, null);
            }
            else
            {
                Title(card, "");
                if (entry.Command == CommandKind.Direction)
                    DrawAngle(card.Body, payload.TemplateCommand, null);
                else
                    DrawInput(card.Body, payload.TemplateCommand.Value,
                              new InputDefinition("wait", Dimension.Time, "0"), null, null, false);
                if (entry.Command == CommandKind.Wait)
                    MathText(card.Body, "Seconds", "s");
            }
            if (entry.IsFormula)
            {
                ((BlockShape)card.Background).Stack = !FormulaVariants.IsPure(entry.Formula);
                card.ShowEquationEdit(true);
                card.EquationEdit.onClick.AddListener(() =>
                                                          workspace.EditEquation(payload.TemplateExpression));
            }
            templates.Add(new KeyValuePair<BlockCard, DragPayload>(card, payload));
            AddDrag(card.Header, payload);
        }
        internal Color PaletteColor(FormulaId formula, CommandKind? command)
        {
            var entry = session.Settings.Palette.FirstOrDefault(
                x => x &&
                    (command == CommandKind.Direction || command == CommandKind.Wait
                         ? !x.IsFormula && x.Command == command
                         : x.IsFormula && x.Formula == FormulaVariants.Family(formula)));
            return entry ? entry.Color : session.Settings.FormulaColor;
        }
        private static void Width(GameObject go, float width)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.minWidth = width;
            le.preferredWidth = width;
            le.flexibleWidth = 0;
        }
        private static void Title(BlockCard card, string title)
        {
            card.Title.gameObject.SetActive(!string.IsNullOrEmpty(title));
            card.Title.text = title;
            card.Title.alignment = TextAnchor.MiddleCenter;
            card.Title.horizontalOverflow = HorizontalWrapMode.Overflow;
            Width(card.Title.gameObject, Mathf.Max(18, card.Title.preferredWidth + 4));
        }
        private void AddDrag(RectTransform target, DragPayload payload)
        {
            var handler = target.gameObject.AddComponent<BlockDrag>();
            handler.Bind(workspace.Gestures, payload);
        }
        private void OnChanged()
        {
            foreach (var field in massFields)
                if (field)
                {
                    if (!field.isFocused)
                    {
                        field.GetComponent<NumericEditor>().Synchronize(DisplayedMass);
                        SizeField(field, field.text);
                    }
                }
            UpdateFeedback();
        }
        internal void Rebuild()
        {
            notice.text = "";
            UiFactory.Clear(program);
            cards.Clear();
            massFields.RemoveAll(x => !x || !Owns(x.transform));
            PruneFields();
            foreach (var input in errors.Where(x => !x.Value || !Owns(x.Value.transform))
                         .Select(x => x.Key)
                         .ToArray())
                errors.Remove(input);
            foreach (var assembly in ProgramEditing.Groups(session.Program))
            {
                var command = assembly.Command;
                var card = Instantiate(cardPrefab, program);
                card.name = "Command_" + command.Id;
                card.ShowEquationEdit(false);
                PrepareCard(card, () => PanelWidth(program),
                            command.Kind == CommandKind.Direction ? 196
                                : command.Kind == CommandKind.Wait && command.Value.Expression == null
                                ? 128
                                : 1000);
                card.BaseColor = PaletteColor(
                    command.Value.Expression != null ? command.Value.Expression.Formula : FormulaId.Force,
                    command.Kind);
                Title(card,
                      command.Kind == CommandKind.Direction                                       ? ""
                          : command.Kind == CommandKind.Wait                                      ? ""
                          : command.Kind == CommandKind.Force && command.Value.Expression == null ? "F ="
                                                                                                  : "");
                cards.Add(new KeyValuePair<string, BlockCard>(command.Id, card));
                if (assembly.Count == 2)
                    cards.Add(new KeyValuePair<string, BlockCard>(assembly.Direction.Id, card));
                card.Remove.onClick.AddListener(() =>
                                                {
                                                    if (session.Editable)
                                                    {
                                                        workspace.RemoveCommand(command);
                                                    }
                                                });
                AddDrag(card.Header, DragPayload.FromCommand(command));
                if (command.Kind == CommandKind.Direction)
                    DrawAngle(card.Body, command, command.Id);
                else if (command.Kind == CommandKind.Wait)
                {
                    DrawInput(card.Body, command.Value, new InputDefinition("wait", Dimension.Time, "0"),
                              null, command.Id, false);
                    var unit = UiFactory.Text("Seconds", card.Body, Font, "s", 17);
                    Width(unit.gameObject, 14);
                }
                else if (command.Kind == CommandKind.Force)
                    DrawInput(card.Body, command.Value,
                              new InputDefinition("force", Dimension.Force, "10", nonnegative: true), null,
                              command.Id, false);
                else
                    DrawExpression(card.Body, command.Value.Expression, null, command.Id, true);
                if (command.Value.Expression != null)
                {
                    var primary = card.Body.GetComponentInChildren<BlockDrag>();
                    if (primary)
                    {
                        primary.Bind(workspace.Gestures, DragPayload.FromCommand(command));
                    }
                    DrawLinkedExpressions(card, command.Value.Expression, command.Id);
                }
                if (assembly.Count == 2)
                    AttachCap(card, assembly.Direction, command);
                else if (command.Kind == CommandKind.Direction)
                    MissingDock(card, command, false);
                else if (EquationCommands.RequiresDirection(command.Kind))
                    MissingDock(card, command, true);
            }
            workspace.Gestures.RefreshStartTarget();
            RefreshWidths();
            UpdateFeedback();
            Canvas.ForceUpdateCanvases();
        }
        private void DrawExpression(Transform parent, FormulaExpression expression, NumericInput source,
                                    string commandId, bool inline = false)
        {
            var card = Instantiate(cardPrefab, parent);
            card.name = "Formula_" + expression.Id;
            ((BlockShape)card.Background).Stack = false;
            card.Header.Find("Grip").gameObject.SetActive(false);
            card.BaseColor = PaletteColor(expression.Formula, null);
            card.Background.color = inline ? Color.clear : card.BaseColor;
            PrepareCard(card, () => Available(parent), 1000, inline);
            PopulateEquation(card, expression, source, commandId);
        }
        private void DrawInput(Transform parent, NumericInput input, InputDefinition definition,
                               FormulaExpression owner, string commandId, bool label,
                               bool inlineLabel = false)
        {
            var slot = UiFactory.Rect("Slot_" + definition.Label, parent);
            var group = UiFactory.Vertical(slot, 0, 1);
            group.childControlWidth = true;
            group.childForceExpandWidth = false;
            Fit(slot);
            var row = UiFactory.Rect("Row", slot);
            FitRow(row);
            if (commandId != null)
            {
                var drop = slot.gameObject.AddComponent<FormulaDrop>();
                drop.Bind(workspace.Gestures, input, definition.Dimension, owner);
            }
            slot.gameObject.AddComponent<Image>().color = Color.clear;
            if (label)
            {
                var text = UiFactory.Text("Variable", inlineLabel ? row : slot, Font,
                                          VariableName(definition.Label) + " [" +
                                              FormulaCatalog.Unit(definition.Dimension) + "]",
                                          Style.VariableSize);
                text.alignment = TextAnchor.MiddleLeft;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                Width(text.gameObject, Mathf.Max(24, text.preferredWidth + 2));
                UiFactory.Height(text.gameObject, inlineLabel ? 26 : 14);
                if (!inlineLabel)
                    text.transform.SetAsFirstSibling();
            }
            if (input.Expression != null && !label)
            {
                widthBindings[slot] = () => Available(parent);
                widthBindings[row] = () => Available(parent);
                DrawExpression(row, input.Expression, input, commandId, true);
            }
            else if (input.Expression != null)
            {
                var proxy = UiFactory.Rect("AttachedFormula", row);
                Width(proxy.gameObject, 40);
                UiFactory.Height(proxy.gameObject, 26);
                proxy.gameObject.AddComponent<BlockShape>().Stack = false;
                proxy.GetComponent<Image>().color = PaletteColor(input.Expression.Formula, null);
                var output = MathText(proxy, "AttachedOutput", OutputSymbol(input.Expression.Formula));
                UiFactory.Stretch(output.rectTransform);
                if (IsMean(input.Expression.Formula))
                    MeanBar(output);
            }
            else
            {
                var field = UiFactory.Input("Input_" + definition.Label, row, Font,
                                            definition.Dimension == Dimension.Mass ? session.Program.Mass
                                                                                   : input.Text,
                                            _ =>
                                            {});
                var error = CreateInputError(slot, input);
                field.gameObject.AddComponent<NumericEditor>().Initialize(
                    definition,
                    () => definition.Dimension == Dimension.Mass ? session.Program.Mass : input.Text,
                    text =>
                    {
                        if (!session.Editable)
                            return;
                        workspace.EditInput(input, definition, text);
                        SyncFields(input, text);
                    },
                    error, commandId != null || definition.Dimension == Dimension.Mass, DraftChanged,
                    RejectedEdit);
                field.textComponent.fontSize = Style.InputSize;
                UiFactory.Height(field.gameObject, Style.InputHeight);
                field.textComponent.rectTransform.offsetMin = new Vector2(5, 0);
                field.textComponent.rectTransform.offsetMax = new Vector2(-5, 0);
                field.GetComponent<LayoutElement>().layoutPriority = 2;
                fieldWidths[field] = inlineLabel ? Style.InlineInputWidth : Style.MaximumInputWidth;
                SizeField(field, field.text);
                if (!fields.TryGetValue(input, out var linked))
                    fields[input] = linked = new List<InputField>();
                linked.Add(field);
                if (definition.Dimension == Dimension.Mass)
                    massFields.Add(field);
                if (!label && definition.Dimension == Dimension.Force)
                    MathText(row, "Newtons", "N");
            }
            if (input.Expression != null)
                CreateInputError(slot, input);
        }
        private Text CreateInputError(Transform slot, NumericInput input)
        {
            var card = slot.GetComponentInParent<BlockCard>(true);
            var error = UiFactory.Text("DropError", card.Background.transform, Font, "", Style.VariableSize);
            error.color = Style.InputError;
            widthBindings[error.rectTransform] = () => Mathf.Max(36, SurfaceWidth(card) - 12);
            Width(error.gameObject, widthBindings[error.rectTransform]());
            UiFactory.Height(error.gameObject, 0);
            error.gameObject.SetActive(false);
            errors[input] = error;
            return error;
        }
        private void FitRow(RectTransform row)
        {
            var group = UiFactory.Horizontal(row, Style.TermSpacing);
            group.childControlHeight = true;
            group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleLeft;
            Fit(row);
        }
        private static string ShortError(string message)
        {
            if (message == "Time cannot be negative." || message == "Gravity cannot be negative.")
                return message;
            var text = message.ToLowerInvariant();
            if (text.Contains("direction"))
                return "Add Direction";
            if (text.Contains("finite number") || text.Contains("blank") || text.Contains("decimal number"))
                return "Enter a number";
            if (text.Contains("greater than zero") || text.Contains("positive"))
                return text.Contains("nonnegative") ? "Must be zero or more" : "Must be positive";
            if (text.Contains("nonnegative") || text.Contains("negative"))
                return "Must be zero or more";
            return message;
        }
        private void UpdateFeedback()
        {
            session.ReportInputDraft(HasInvalidDraft);
            if (!session.Editable)
                foreach (var field in massFields)
                    if (field && !field.isFocused)
                    {
                        field.GetComponent<NumericEditor>().Synchronize(DisplayedMass);
                        SizeField(field, field.text);
                    }
            foreach (var template in templates)
            {
                var error = TemplateError(template.Value);
                var card = template.Key;
                card.Error.gameObject.SetActive(error != null);
                card.Error.text = error ?? "";
                if (error != null)
                {
                    Width(card.Error.gameObject, Mathf.Max(36, SurfaceWidth(card) - 12));
                    UiFactory.Height(card.Error.gameObject, Mathf.Max(18, card.Error.preferredHeight));
                }
            }
            if (editingGroup)
            {
                editingGroup.interactable = true;
                editingGroup.blocksRaycasts = true;
            }
            foreach (var field in palette.GetComponentsInChildren<InputField>())
                field.interactable = session.Editable;
            var massIssue = session.Validation?.Issues.FirstOrDefault(x => x.Id == "mass");
            if (massIssue != null)
                foreach (var field in massFields)
                    field.GetComponent<NumericEditor>().ShowFeedback(massIssue.Message);
            foreach (var card in cards.Select(x => x.Value).Distinct())
            {
                var ids = cards.Where(x => x.Value == card).Select(x => x.Key).ToArray();
                var issue = session.Validation?.Issues.FirstOrDefault(x => ids.Contains(x.Id));
                if (issue != null && issue.Message.ToLowerInvariant().Contains("direction") &&
                    card.GetComponentInChildren<DirectionAttachment>())
                    issue = null;
                bool active = session.Runner != null && ids.Contains(session.Runner.CurrentId) &&
                    session.State == SessionState.Running;
                card.Background.color = issue != null ? Style.InvalidCard
                    : active                          ? Style.ExecutingCard
                                                      : card.BaseColor;
                card.Error.text = issue == null ? "" : ShortError(issue.Message);
                Width(card.Error.gameObject, Mathf.Max(36, SurfaceWidth(card) - 12));
                UiFactory.Height(card.Error.gameObject,
                                 issue == null ? 0 : Mathf.Max(18, card.Error.preferredHeight));
            }
        }
        internal string TemplateError(DragPayload payload)
        {
            if (!payload.Palette)
                return null;
            try
            {
                if (payload.TemplateExpression != null)
                {
                    double result = session.Editable
                        ? FormulaEvaluator.Evaluate(payload.TemplateExpression, session.Program.Mass)
                        : FormulaEvaluator.Evaluate(payload.TemplateExpression,
                                                    (double)session.Simulation.Ball.Mass);
                    if (payload.TemplateExpression.Formula == FormulaId.MotionPosition &&
                        Math.Abs(result) > PhysicsLimits.MaximumStartingPosition)
                        return "Position must be within -1000000 to 1000000 m.";
                }
                else
                    FormulaEvaluator.Read(
                        payload.TemplateCommand.Value,
                        new InputDefinition(
                            payload.TemplateCommand.Kind == CommandKind.Wait ? "wait" : "angle",
                            payload.TemplateCommand.Kind == CommandKind.Wait ? Dimension.Time
                                                                             : Dimension.Angle,
                            "0", nonnegative: payload.TemplateCommand.Kind == CommandKind.Wait),
                        session.Program.Mass, "template");
                return null;
            }
            catch (FormulaError e)
            {
                return e.Message;
            }
        }
        internal void Reject(NumericInput input, string message)
        {
            if (errors.TryGetValue(input, out var error))
            {
                error.gameObject.SetActive(true);
                error.text = message;
                UiFactory.Height(error.gameObject, 18);
            }
            notice.text = message;
        }
        private void DrawAngle(RectTransform parent, ProgramCommand direction, string commandId)
        {
            var arrow = UiFactory.Rect("DirectionArrow", parent);
            Width(arrow.gameObject, 24);
            UiFactory.Height(arrow.gameObject, 26);
            var icon = arrow.gameObject.AddComponent<ControlIcon>();
            icon.Kind = IconKind.Direction;
            icon.color = Style.Ink;
            icon.raycastTarget = false;
            var binding = arrow.gameObject.AddComponent<DirectionArrow>();
            binding.Bind(direction.Value);
            DrawInput(parent, direction.Value, new InputDefinition("angle", Dimension.Angle, "0"), null,
                      commandId, false);
            MathText(parent, "DegreesUnit", "degrees");
        }
        private DirectionAttachment Dock(RectTransform rect, ProgramCommand target, bool direction,
                                         Color color)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.color = color;
            var dock = rect.gameObject.AddComponent<DirectionAttachment>();
            dock.Bind(workspace.Gestures, target, direction, image, color);
            return dock;
        }
        private void MissingDock(BlockCard card, ProgramCommand target, bool direction)
        {
            var rect =
                UiFactory.Rect(direction ? "DirectionDock" : "EquationDock", card.Background.transform);
            if (direction)
                rect.SetAsFirstSibling();
            UiFactory.Height(rect.gameObject, 30);
            Dock(rect, target, direction, new Color(.87f, .93f, .99f));
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.4f, .6f, .8f);
            outline.effectDistance = new Vector2(1, -1);
            var label = UiFactory.Text("DockLabel", rect, Font, direction ? "Direction" : "Equation", 14);
            UiFactory.Stretch(label.rectTransform);
            label.alignment = TextAnchor.MiddleCenter;
        }
        private void AttachCap(BlockCard card, ProgramCommand direction, ProgramCommand equation)
        {
            var color = PaletteColor(FormulaId.Force, CommandKind.Direction);
            card.Header.GetComponent<Image>().color = card.BaseColor;
            card.BaseColor = color;
            card.Background.color = color;
            card.Background.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var cap = UiFactory.Rect("DirectionCap", card.Background.transform);
            cap.SetAsFirstSibling();
            UiFactory.Height(cap.gameObject, 32);
            var row = UiFactory.Horizontal(cap, 2);
            row.childForceExpandHeight = false;
            row.childAlignment = TextAnchor.MiddleLeft;
            Dock(cap, equation, true, color);
            DrawAngle(cap, direction, direction.Id);
            var unlink = UiFactory.Button("RemoveDirection", cap, Font, "",
                                          () =>
                                          { workspace.UnlinkDirection(equation); });
            unlink.GetComponent<ButtonFeedback>().SuppressDefault();
            Width(unlink.gameObject, 26);
            UiFactory.Height(unlink.gameObject, 28);
            var icon = UiFactory.Rect("UnlinkIcon", unlink.transform);
            UiFactory.Stretch(icon);
            icon.gameObject.AddComponent<ControlIcon>().Kind = IconKind.Unlink;
            var tooltip = unlink.gameObject.AddComponent<DirectionTooltip>();
            tooltip.Bind(dragLayer);
            AddDrag(cap, DragPayload.FromCommand(equation));
        }
    }
}
