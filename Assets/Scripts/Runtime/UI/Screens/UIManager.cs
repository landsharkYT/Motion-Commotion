using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MotionCommotion
{
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private CanvasGroup contentGroup;
        [SerializeField]
        private GameplayLayout layout;
        [SerializeField]
        private SettingsPanel settings;
        [SerializeField]
        private HintPanel hint;
        [SerializeField]
        private OutcomePanel outcome;
        [SerializeField]
        private ControlsReference controlsReference;
        [SerializeField]
        private EquationEditor equationEditor;
        [SerializeField]
        private Button settingsOpen, hintOpen;
        private GameObject focus;
        public bool ModalOpen => equationEditor.gameObject.activeSelf || settings.gameObject.activeSelf ||
            hint.gameObject.activeSelf || controlsReference.gameObject.activeSelf;
        public string OpenModal => equationEditor.gameObject.activeSelf ? "EquationEditor"
            : controlsReference.gameObject.activeSelf                   ? "Controls"
            : settings.gameObject.activeSelf                            ? "Settings"
            : hint.gameObject.activeSelf                                ? "Hint"
            : outcome.gameObject.activeSelf                             ? "Outcome"
                                                                        : "";
        private void Start()
        {
            equationEditor.Initialize(this, workspace);
            settingsOpen.onClick.AddListener(() => Open(settings.gameObject, settings.Close));
            hintOpen.onClick.AddListener(() => Open(hint.gameObject, hint.Close));
            controlsReference.Back.onClick.AddListener(CloseModal);
        }
        private void PrepareModal()
        {
            workspace.EndDrag();
            focus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            layout.HideMenu();
            settings.gameObject.SetActive(false);
            hint.gameObject.SetActive(false);
            session.PauseForModal();
            contentGroup.interactable = false;
        }
        private void Open(GameObject modal, Button target)
        {
            PrepareModal();
            modal.SetActive(true);
            Select(target);
        }
        public void OpenControls()
        {
            settings.gameObject.SetActive(false);
            controlsReference.gameObject.SetActive(true);
            controlsReference.FocusTab();
        }
        public void OpenEquationEditor(MotionCommotion.Core.FormulaExpression expression)
        {
            if (OpenModal != "")
                return;
            workspace.CommitEdits();
            PrepareModal();
            equationEditor.Open(expression);
        }
        public void CloseEquationEditor()
        {
            equationEditor.Hide();
            contentGroup.interactable = !outcome.gameObject.activeSelf;
            RestoreFocus();
        }
        public void CloseModal()
        {
            if (equationEditor.gameObject.activeSelf)
            {
                equationEditor.Escape();
                return;
            }
            if (controlsReference.gameObject.activeSelf)
            {
                controlsReference.gameObject.SetActive(false);
                settings.gameObject.SetActive(true);
                Select(settings.ControlsOpen);
                return;
            }
            settings.gameObject.SetActive(false);
            hint.gameObject.SetActive(false);
            contentGroup.interactable = !outcome.gameObject.activeSelf;
            RestoreFocus();
        }
        public void ReleaseOutcome() => contentGroup.interactable = true;
        private void RestoreFocus()
        {
            if (EventSystem.current && focus && focus.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(focus);
        }
        private static void Select(Button target)
        {
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
        private void Update()
        {
            if (ModalOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                CloseModal();
            if (!session.Attempt || session.Attempt.Outcome == AttemptOutcome.None ||
                outcome.gameObject.activeSelf)
                return;
            equationEditor.Hide();
            controlsReference.gameObject.SetActive(false);
            CloseModal();
            layout.HideMenu();
            outcome.gameObject.SetActive(true);
            outcome.ShowResult();
            contentGroup.interactable = false;
            Select(outcome.Primary);
        }
        private void LateUpdate()
        {
            var modal = equationEditor.gameObject.activeSelf ? equationEditor.FocusRoot
                : controlsReference.gameObject.activeSelf    ? controlsReference.gameObject
                : settings.gameObject.activeSelf             ? settings.gameObject
                : hint.gameObject.activeSelf                 ? hint.gameObject
                : outcome.gameObject.activeSelf              ? outcome.gameObject
                                                             : null;
            if (!modal || !EventSystem.current)
                return;
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected && selected.activeInHierarchy && selected.transform.IsChildOf(modal.transform))
                return;
            Select(equationEditor.gameObject.activeSelf          ? equationEditor.FocusTarget
                       : controlsReference.gameObject.activeSelf ? controlsReference.SelectedTab
                       : settings.gameObject.activeSelf          ? settings.Close
                       : hint.gameObject.activeSelf              ? hint.Close
                                                                 : outcome.Primary);
        }
    }
}
