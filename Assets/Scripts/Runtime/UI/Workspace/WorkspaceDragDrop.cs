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
    public sealed class WorkspaceDragDrop
    {
        private EquationPresentationSettings Style => UiFactory.Presentation(workspace.transform);
        private readonly BlockWorkspace workspace;
        private readonly BlockPresentation presentation;
        private MotionCommotionSession session => workspace.Session;
        private RectTransform program => workspace.ProgramContainer;
        private RectTransform dragLayer => workspace.DragLayer;
        private Text notice => workspace.NoticeLabel;
        private IReadOnlyList<KeyValuePair<string, BlockCard>> cards => presentation.Cards;
        public bool IsDragging => drag != null;
        public bool IsFormulaDrag => drag != null && drag.IsFormula;
        internal WorkspaceDragDrop(BlockWorkspace workspace, BlockPresentation presentation)
        {
            this.workspace = workspace;
            this.presentation = presentation;
        }
        private static void Width(GameObject target, float width)
        {
            var layout = target.GetComponent<LayoutElement>() ?? target.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = width;
            layout.flexibleWidth = 0;
        }
        private const float SnapDistance = 36;
        private Vector2 grabOffset;
        private RectTransform ghost, ghostSurface, snapPreview, startTarget;
        private DragPayload drag;
        private DirectionAttachment highlightedAttachment;
        private ProgramCommand dragCandidate;
        private int snapIndex = -1;
        private FormulaDrop highlightedInput;
        public int SnapIndex => snapIndex;

        internal void RefreshStartTarget()
        {
            if (session.Program.Commands.Count != 0)
                return;
            startTarget = UiFactory.Rect("StartConnector", program);
            Width(startTarget.gameObject, 120);
            UiFactory.Height(startTarget.gameObject, 44);
            startTarget.gameObject.AddComponent<BlockShape>().color = new Color(.25f, .35f, .4f, .12f);
        }
        public void BeginDrag(DragPayload payload, PointerEventData data)
        {
            EndDrag();
            if (!session.Editable)
                return;
            var handler = data.pointerDrag ? data.pointerDrag.GetComponent<BlockDrag>() : null;
            var source = handler ? handler.GetComponentInParent<BlockCard>() : null;
            if (payload.Command != null)
                foreach (var pair in cards)
                    if (pair.Key == payload.Command.Id)
                    {
                        source = pair.Value;
                        break;
                    }
            if (!source || !workspace.CommitEdits(source.transform))
                return;
            var error = presentation.TemplateError(payload);
            if (error != null)
            {
                notice.text = error;
                return;
            }
            drag = payload;
            dragCandidate = payload.Command ?? (payload.Palette ? BlockWorkspace.CommandFrom(payload) : null);
            if (payload.Command == null && dragCandidate != null &&
                dragCandidate.Kind == CommandKind.Direction)
                dragCandidate.DirectionAttachmentInitialized = true;
            var copy = Instantiate(source, dragLayer);
            copy.name = "DragGhost";
            copy.ShowEquationEdit(false);
            ghost = (RectTransform)copy.transform;
            ghost.localScale = new Vector3(source.transform.lossyScale.x / dragLayer.lossyScale.x,
                                           source.transform.lossyScale.y / dragLayer.lossyScale.y, 1);
            ghost.position = source.transform.position;
            var canvas = ghost.gameObject.AddComponent<CanvasGroup>();
            canvas.blocksRaycasts = false;
            canvas.interactable = false;
            canvas.alpha = .85f;
            ghostSurface = copy.Background.rectTransform;
            if (presentation.IsInline(source))
                copy.Background.color = source.BaseColor;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, data.position,
                                                                    data.pressEventCamera, out var pointer);
            grabOffset = (Vector2)ghost.localPosition - pointer;
            snapPreview = UiFactory.Rect("SnapPreview", dragLayer);
            snapPreview.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            snapPreview.gameObject.AddComponent<BlockShape>().color = Style.SnapPreview;
            snapPreview.gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
            MoveDrag(data);
        }
        public void MoveDrag(PointerEventData data)
        {
            if (!ghost)
                return;
            if (!session.Editable)
            {
                EndDrag();
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, data.position,
                                                                    data.pressEventCamera, out var pointer);
            ghost.localPosition = pointer + grabOffset;
            snapIndex = -1;
            snapPreview.gameObject.SetActive(false);
            ClearAttachmentHighlight();
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            foreach (var hit in hits)
            {
                var dock = hit.gameObject.GetComponentInParent<DirectionAttachment>();
                if (!dock)
                    continue;
                if (Compatible(dock, AttachmentCandidate()))
                {
                    highlightedAttachment = dock;
                    dock.Highlight.color = Style.AttachmentHighlight;
                    return;
                }
                break;
            }
            if (drag.Expression != null ||
                drag.TemplateExpression != null && FormulaVariants.IsPure(drag.TemplateExpression.Formula))
                return;
            var viewport = program.parent as RectTransform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, data.position,
                                                                   data.pressEventCamera))
                return;
            var ghostTop = Connector(ghostSurface, true);
            var ghostBottom = Connector(ghostSurface, false);
            float best = SnapDistance * dragLayer.lossyScale.x;
            Vector3 adjustment = Vector3.zero, connection = Vector3.zero;
            void Consider(int index, Vector3 target, bool top)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(data.pressEventCamera, target);
                if (!RectTransformUtility.RectangleContainsScreenPoint(viewport, screen,
                                                                       data.pressEventCamera))
                    return;
                var difference = target - (top ? ghostTop : ghostBottom);
                float distance = ((Vector2)difference).magnitude;
                if (distance > best)
                    return;
                best = distance;
                snapIndex = index;
                adjustment = difference;
                connection = target;
            }
            if (session.Program.Commands.Count == 0 && startTarget)
                Consider(0, Connector(startTarget, true), true);
            foreach (var group in ProgramEditing.Groups(session.Program))
            {
                if (drag.Command != null &&
                    (group.Command == drag.Command || group.Direction == drag.Command))
                    continue;
                var card = cards.First(x => x.Key == group.Command.Id).Value;
                var surface = card.Background.rectTransform;
                var top = Connector(surface, true);
                var bottom = Connector(surface, false);
                bottom.y += BlockShape.ConnectorDepth * surface.lossyScale.y;
                Consider(group.Index, top, true);
                Consider(group.Index + group.Count, bottom, true);
            }
            if (snapIndex < 0)
                return;
            ghost.position += adjustment;
            snapPreview.gameObject.SetActive(true);
            snapPreview.sizeDelta = new Vector2(100, 14);
            snapPreview.position = connection;
            snapPreview.localPosition -=
                (Vector3) new Vector2((BlockShape.ConnectorStart + BlockShape.ConnectorEnd) * .5f - 50, 0);
        }
        private static Vector3 Connector(RectTransform surface, bool top)
        {
            return surface.TransformPoint(
                new Vector3(surface.rect.xMin + (BlockShape.ConnectorStart + BlockShape.ConnectorEnd) * .5f,
                            top ? surface.rect.yMax : surface.rect.yMin));
        }
        public void EndDrag()
        {
            if (highlightedInput)
                HighlightInput(highlightedInput, false);
            ClearAttachmentHighlight();
            dragCandidate = null;
            drag = null;
            snapIndex = -1;
            if (ghost)
                Destroy(ghost.gameObject);
            if (snapPreview)
                Destroy(snapPreview.gameObject);
            ghost = null;
            ghostSurface = null;
            snapPreview = null;
        }
        public void DropCommand(PointerEventData data)
        {
            if (!session.Editable || drag == null)
                return;
            MoveDrag(data);
            if (highlightedAttachment)
            {
                DropAttachment(highlightedAttachment);
                return;
            }
            if (snapIndex < 0)
            {
                notice.text = "Invalid placement";
                return;
            }
            var command = dragCandidate;
            if (command == null)
            {
                notice.text = "Invalid placement";
                return;
            }
            workspace.PlaceCommand(command, drag.Command != null, snapIndex);
        }
        public void DropOnPalette()
        {
            if (!session.Editable || drag == null)
                return;
            if (drag.Palette)
            {
                notice.text = "";
                return;
            }
            workspace.RemovePayload(drag);
        }
        public void HighlightInput(FormulaDrop slot, bool hover)
        {
            var image = slot.GetComponent<Image>();
            if (!hover)
            {
                if (image)
                    image.color = Color.clear;
                if (highlightedInput == slot)
                    highlightedInput = null;
                return;
            }
            if (!IsFormulaDrag)
                return;
            var expression = drag.Expression ?? drag.TemplateExpression;
            if (expression == null || FormulaCatalog.Get(expression.Formula).Output != slot.Dimension ||
                (slot.Owner != null && expression.Contains(slot.Owner)))
                return;
            if (highlightedInput && highlightedInput != slot)
                HighlightInput(highlightedInput, false);
            highlightedInput = slot;
            if (image)
                image.color = Style.InputHighlight;
        }

        private ProgramCommand AttachmentCandidate()
        {
            if (drag == null || drag.Expression != null)
                return null;
            var command = dragCandidate;
            if (command == null ||
                drag.Command != null && ProgramEditing.GroupFor(session.Program, command)?.Count != 1)
                return null;
            return command;
        }
        private bool Compatible(DirectionAttachment dock, ProgramCommand command)
        {
            if (command == null || dock.Target == command)
                return false;
            if (dock.AcceptDirection)
                return command.Kind == CommandKind.Direction;
            return EquationCommands.RequiresDirection(command.Kind) &&
                ProgramEditing.GroupFor(session.Program, dock.Target)?.Count == 1;
        }
        public void DropAttachment(DirectionAttachment dock)
        {
            if (!session.Editable)
                return;
            var command = AttachmentCandidate();
            if (!Compatible(dock, command))
            {
                notice.text = "Invalid placement";
                return;
            }
            workspace.AttachCommand(command, dock);
        }
        private void ClearAttachmentHighlight()
        {
            if (highlightedAttachment)
                highlightedAttachment.Highlight.color = highlightedAttachment.RestingColor;
            highlightedAttachment = null;
        }
        public void DropFormula(NumericInput target, Dimension dimension, FormulaExpression owner)
        {
            if (!session.Editable || drag == null || !drag.IsFormula)
                return;
            var expression = drag.Expression ?? BlockWorkspace.CopyExpression(drag.TemplateExpression);
            if (FormulaCatalog.Get(expression.Formula).Output != dimension)
            {
                presentation.Reject(target, "Incompatible units");
                return;
            }
            if (owner != null && expression.Contains(owner))
            {
                presentation.Reject(target, "Invalid placement");
                return;
            }
            if (ReferenceEquals(target, drag.Source))
                return;
            workspace.NestFormula(drag.Source, target, expression);
        }
    }
}
