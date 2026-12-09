using System;
using System.Linq;
using MotionCommotion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class EquationEditor : MonoBehaviour
    {
        [SerializeField]
        private RectTransform body;
        [SerializeField]
        private Font font;
        [SerializeField]
        private Button close;
        private EquationPresentationSettings Style => UiFactory.Presentation(body);
        private UIManager screen;
        private BlockWorkspace workspace;
        [SerializeField]
        private RectTransform content, viewport, popup, shield;
        [SerializeField]
        private Button swap, undo, reset, earlier, later, confirm;
        [SerializeField]
        private Button[] operations;
        [SerializeField]
        private Text feedback;
        private FormulaExpression source;
        private RectTransform ghost;
        private string dragged, pending, draggedVariable;
        private Image dragSource;
        private Color dragColor;
        private float renderedWidth;
        public EquationDraft Draft { get; private set; }
        public bool PopupOpen => shield.gameObject.activeSelf;
        public GameObject FocusRoot => PopupOpen ? shield.gameObject : gameObject;
        public Button FocusTarget => PopupOpen
            ? popup.GetComponentsInChildren<Button>().FirstOrDefault(x => x.interactable) ??
                shield.GetComponent<Button>()
            : close;
        public void Initialize(UIManager owner, BlockWorkspace blocks)
        {
            screen = owner;
            workspace = blocks;
        }
        private void Awake()
        {
            close.onClick.AddListener(() => screen.CloseEquationEditor());
            swap.onClick.AddListener(() =>
                                     {
                                         Draft.Swap();
                                         Render();
                                     });
            undo.onClick.AddListener(() =>
                                     {
                                         Draft.Undo();
                                         Render();
                                     });
            reset.onClick.AddListener(() =>
                                      {
                                          Draft.Reset();
                                          Render();
                                      });
            earlier.onClick.AddListener(() =>
                                        {
                                            Draft.SelectTime(false);
                                            Render();
                                        });
            later.onClick.AddListener(() =>
                                      {
                                          Draft.SelectTime(true);
                                          Render();
                                      });
            confirm.onClick.AddListener(Confirm);
            shield.GetComponent<Button>().onClick.AddListener(CancelPopup);
            for (int i = 0; i < operations.Length; i++)
            {
                var operation = (EquationOperation)i;
                operations[i].onClick.AddListener(() =>
                                                  {
                                                      if (Draft.Apply(pending, operation))
                                                      {
                                                          CancelPopup();
                                                          Render();
                                                      }
                                                  });
            }
        }
        public void Open(FormulaExpression expression)
        {
            gameObject.SetActive(true);
            source = FormulaVariants.Copy(expression);
            Draft = new EquationDraft(expression.Formula);
            Render();
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(close.gameObject);
        }
        public void Hide()
        {
            CancelPopup();
            EndDrag();
            gameObject.SetActive(false);
            source = null;
            Draft = null;
        }
        public void Escape()
        {
            if (PopupOpen)
                CancelPopup();
            else
                screen.CloseEquationEditor();
        }
        private void LateUpdate()
        {
            if (Draft != null && Mathf.Abs(renderedWidth - viewport.rect.width) > 1)
            {
                CancelPopup();
                EndDrag();
                Render();
            }
        }
        private void Confirm()
        {
            if (Draft.Feedback(workspace.AvailableVariants) != "" || !Draft.Variant.HasValue)
                return;
            if (workspace.AddVariant(source, Draft.Variant.Value))
                screen.CloseEquationEditor();
        }
        private void Render()
        {
            renderedWidth = viewport.rect.width;
            UiFactory.Clear(content);
            var block = UiFactory.Rect("EquationVisual", content);
            var shape = block.gameObject.AddComponent<BlockShape>();
            shape.color = Style.FamilyColor(Draft.Family);
            shape.Stack = !Draft.IsTimeForm &&
                (!Draft.Variant.HasValue || !FormulaVariants.IsPure(Draft.Variant.Value));
            var columns = UiFactory.Horizontal(block, 12);
            columns.padding = new RectOffset(16, 16, 20, 20);
            columns.childAlignment = TextAnchor.MiddleCenter;
            columns.childForceExpandHeight = false;
            float width = Mathf.Max(400, viewport.rect.width - 56), leftWidth = Mathf.Min(240, width * .33f),
                  rightWidth = width - leftWidth - 50;
            var left = UiFactory.Rect("LeftSide", block);
            UiFactory.Vertical(left, 0, 0);
            Size(left.gameObject, leftWidth, 0);
            left.GetComponent<LayoutElement>().preferredHeight = -1;
            left.GetComponent<LayoutElement>().minWidth = 0;
            left.GetComponent<LayoutElement>().preferredWidth = -1;
            left.gameObject.AddComponent<Image>().color = Color.clear;
            var leftDrop = left.gameObject.AddComponent<EquationEditorDrop>();
            leftDrop.Bind(this);
            EquationMathLayout.Draw(
                left, Draft.Left, font, () => leftWidth,
                (parent, key) => Symbol(parent, key, false,
                                        Draft.Left.Kind == MathKind.Variable || Draft.Variant.HasValue));
            var equal = UiFactory.Text("Equals", block, font, "=", 24);
            equal.alignment = TextAnchor.MiddleCenter;
            Size(equal.gameObject, 24, 40);
            var right = UiFactory.Rect("RightSide", block);
            UiFactory.Vertical(right, 0, 0);
            Size(right.gameObject, rightWidth, 0);
            right.GetComponent<LayoutElement>().preferredHeight = -1;
            right.GetComponent<LayoutElement>().minWidth = 0;
            right.GetComponent<LayoutElement>().preferredWidth = -1;
            EquationMathLayout.Draw(right, Draft.Right, font, () => rightWidth,
                                    (parent, key) => Symbol(parent, key, true, false),
                                    (rect, token) => Group(rect, token));
            earlier.transform.parent.gameObject.SetActive(Draft.IsTimeForm);
            earlier.GetComponent<Image>().color = Draft.Variant == FormulaId.EarlierTime
                ? new Color(.65f, .76f, .84f)
                : new Color(.89f, .9f, .92f);
            later.GetComponent<Image>().color = Draft.Variant == FormulaId.LaterTime
                ? new Color(.65f, .76f, .84f)
                : new Color(.89f, .9f, .92f);
            feedback.text = Draft.Feedback(workspace.AvailableVariants);
            confirm.interactable = feedback.text == "";
            undo.interactable = Draft.CanUndo;
            Canvas.ForceUpdateCanvases();
        }
        private void Symbol(Transform parent, string token, bool draggable, bool output)
        {
            var rect = UiFactory.Rect((draggable ? "Variable_" : "LeftVariable_") + token, parent);
            var text =
                UiFactory.Text("Symbol", rect, font, FormulaNotation.Symbol(token), Style.EditorSymbolSize);
            text.alignment = TextAnchor.MiddleCenter;
            UiFactory.Stretch(text.rectTransform);
            Size(rect.gameObject, Mathf.Max(36, text.preferredWidth + 16), 40);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = draggable ? Color.white : Color.clear;
            if (draggable)
            {
                var drag = rect.gameObject.AddComponent<EquationSymbolDrag>();
                drag.Bind(this, token);
            }
            else if (output)
            {
                var drop = rect.gameObject.AddComponent<EquationEditorDrop>();
                drop.Bind(this, true);
            }
        }
        private void Group(RectTransform rect, string token)
        {
            rect.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, .25f);
            var border = rect.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(.3f, .3f, .3f, .5f);
            border.effectDistance = new Vector2(1, -1);
            var drag = rect.gameObject.AddComponent<EquationSymbolDrag>();
            drag.Bind(this, token);
        }
        public void BeginDrag(string token, RectTransform origin, PointerEventData data)
        {
            content.GetComponentInParent<ScrollRect>().StopMovement();
            CancelPopup();
            dragged = token;
            draggedVariable = token;
            foreach (var parent in origin.GetComponentsInParent<EquationSymbolDrag>().Skip(1))
                if (parent.Token == "t2" ||
                    Enum.GetValues(typeof(EquationOperation))
                            .Cast<EquationOperation>()
                            .Any(operation => Draft.CanMove(parent.Token, operation)) &&
                        token != "t")
                {
                    origin = (RectTransform)parent.transform;
                    dragged = parent.Token;
                    break;
                }
            dragSource = origin.GetComponent<Image>();
            if (dragSource)
            {
                dragColor = dragSource.color;
                dragSource.color = Style.VariableDrag;
            }
            var copy = Instantiate(origin, body);
            ghost = copy;
            ghost.name = "EquationDragGhost";
            ghost.sizeDelta = origin.rect.size;
            ghost.position = origin.position;
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = .65f;
            MoveDrag(data);
        }
        public void MoveDrag(PointerEventData data)
        {
            if (ghost)
                ghost.position = data.position;
        }
        public void EndDrag()
        {
            if (dragSource)
                dragSource.color = dragColor;
            dragSource = null;
            if (ghost)
                Destroy(ghost.gameObject);
            ghost = null;
            dragged = null;
        }
        public void Drop(PointerEventData data, bool output)
        {
            if (dragged == null)
                return;
            string token = dragged;
            if (output && Draft.IsolateTime(draggedVariable))
            {
                EndDrag();
                Render();
                return;
            }
            pending = token;
            OpenPopup(data.position);
        }
        private void OpenPopup(Vector2 pointer)
        {
            shield.gameObject.SetActive(true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(shield, pointer, null, out var point);
            var min = shield.InverseTransformPoint(body.TransformPoint(body.rect.min));
            var max = shield.InverseTransformPoint(body.TransformPoint(body.rect.max));
            popup.anchoredPosition = new Vector2(Mathf.Clamp(point.x, min.x + 12, max.x - 182),
                                                 Mathf.Clamp(point.y, min.y + 204, max.y - 12));
            for (int i = 0; i < operations.Length; i++)
                operations[i].interactable = Draft.CanMove(pending, (EquationOperation)i);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(FocusTarget.gameObject);
        }
        private void CancelPopup()
        {
            pending = null;
            shield.gameObject.SetActive(false);
        }
        private static void Size(GameObject go, float width, float height)
        {
            var size = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = height;
        }

    }

}
