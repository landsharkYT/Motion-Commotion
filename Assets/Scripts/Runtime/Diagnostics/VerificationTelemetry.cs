using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace MotionCommotion
{
    public sealed class VerificationTelemetry : MonoBehaviour
    {
        [SerializeField]
        private MotionCommotionSession session;
        [SerializeField]
        private Transform sceneRoot;
        [SerializeField]
        private TitleScreen title;
        [SerializeField]
        private UIManager screen;
        [SerializeField]
        private GameplayLayout layout;
        [SerializeField]
        private GameplayWarnings warnings;
        [SerializeField]
        private LevelAttempt attempt;
        [SerializeField]
        private OrbCamera cameraController;
        [SerializeField]
        private Camera worldCamera;
        [SerializeField]
        private BlockWorkspace workspace;
        [SerializeField]
        private EquationEditor equationEditor;
        [SerializeField]
        private SimulationHUD hud;
        [Serializable]
        private sealed class Snapshot
        {
            public string scene, state, validation;
            public string view, outcome, modal;
            public bool blocksOpen, activeOpen;
            public string equationVariant;
            public bool equationPopup;
            public int availableVariants;
            public float zoom, cameraX, cameraY;
            public string cameraMode;
            public double time, timeBudget, remainingTime;
            public string timerText;
            public float mass, gravity, x, y, vx, vy, accelerationX, accelerationY;
            public string runtimeError, speedWarning;
            public float visualX, visualY;
            public int commands;
            public int snapIndex = -1;
            public int horizontalScrollers;
            public bool pointEnabled, clickEnabled, dragging;
            public bool physicalStateFinite = true;
            public float mouseX, mouseY;
            public string hit, notice;
            public string measurements;
            public List<Control> controls = new List<Control>();
        }
        [Serializable]
        private sealed class Control
        {
            public string name, text;
            public float x, y, width, height, angle;
            public bool enabled;
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void MC_Report(string json);
#endif
        private float next;
        private void Update()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Time.unscaledTime < next)
                return;
            next = Time.unscaledTime + .15f;
            var snapshot = new Snapshot { scene = SceneManager.GetActiveScene().name };
            var module = EventSystem.current
                ? EventSystem.current.currentInputModule as InputSystemUIInputModule
                : null;
            snapshot.pointEnabled = module && module.point && module.point.action.enabled;
            snapshot.clickEnabled = module && module.leftClick && module.leftClick.action.enabled;
            if (Mouse.current != null && EventSystem.current)
            {
                var position = Mouse.current.position.ReadValue();
                snapshot.mouseX = position.x;
                snapshot.mouseY = position.y;
                var pointer = new PointerEventData(EventSystem.current) { position = position };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                snapshot.hit = hits.Count > 0 ? hits[0].gameObject.name : "none";
            }
            if (title)
                snapshot.view = title.IsSelection ? "Level Select" : "Title";
            if (screen)
            {
                snapshot.speedWarning = warnings.SpeedWarningText;
                snapshot.blocksOpen = layout.BlocksOpen;
                snapshot.activeOpen = layout.ActiveOpen;
                snapshot.modal = screen.OpenModal;
            }
            if (attempt)
                snapshot.outcome = attempt.Outcome.ToString();
            if (cameraController)
            {
                snapshot.zoom = cameraController.Zoom;
                snapshot.cameraMode = cameraController.Mode.ToString();
            }
            if (worldCamera)
            {
                snapshot.cameraX = worldCamera.transform.position.x;
                snapshot.cameraY = worldCamera.transform.position.y;
            }
            if (workspace)
            {
                foreach (var variant in workspace.AvailableVariants)
                    snapshot.availableVariants++;
                snapshot.dragging = workspace.IsDragging;
                snapshot.snapIndex = workspace.Gestures.SnapIndex;
                snapshot.notice = workspace.Notice;
            }
            if (equationEditor && equationEditor.Draft != null)
            {
                snapshot.equationVariant = equationEditor.Draft.Variant?.ToString() ?? "";
                snapshot.equationPopup = equationEditor.PopupOpen;
            }
            foreach (var symbol in sceneRoot.GetComponentsInChildren<EquationSymbolDrag>())
                Add(snapshot, symbol.transform as RectTransform, true);
            foreach (var dock in sceneRoot.GetComponentsInChildren<DirectionAttachment>())
                Add(snapshot, dock.transform as RectTransform, session && session.Editable);
            foreach (var arrow in sceneRoot.GetComponentsInChildren<DirectionArrow>())
                Add(snapshot, arrow.transform as RectTransform, true);
            foreach (var drop in sceneRoot.GetComponentsInChildren<EquationEditorDrop>())
                Add(snapshot, drop.transform as RectTransform, true);
            if (hud)
            {
                snapshot.measurements = hud.MeasurementText;
                snapshot.timerText = hud.TimerText;
            }
            if (session)
            {
                var ball = session.Simulation.Ball;
                snapshot.runtimeError = session.RuntimeError;
                snapshot.accelerationX = Safe(ball.CommandedAcceleration.x);
                snapshot.accelerationY = Safe(ball.CommandedAcceleration.y);
                snapshot.state = session.State.ToString();
                snapshot.time = session.Time;
                snapshot.timeBudget = session.TimeBudget;
                snapshot.remainingTime = session.RemainingTime;
                snapshot.mass = Safe(ball.Mass);
                snapshot.gravity = Safe(ball.Gravity);
                snapshot.physicalStateFinite = ball.IsFinite;
                snapshot.x = Safe(ball.Position.x);
                snapshot.y = Safe(ball.Position.y);
                snapshot.vx = Safe(ball.Velocity.x);
                snapshot.vy = Safe(ball.Velocity.y);
                snapshot.commands = session.Program.Commands.Count;
                snapshot.visualX = Safe(ball.transform.position.x);
                snapshot.visualY = Safe(ball.transform.position.y);
                snapshot.validation = session.Validation == null
                    ? ""
                    : string.Join("; ", session.Validation.Issues.ConvertAll(x => x.Message));
            }
            foreach (var label in sceneRoot.GetComponentsInChildren<Text>())
                if (label.name == "Error" || label.name == "DropError" || label.name == "SpeedWarning" ||
                    label.name == "EditorFeedback" || label.name == "TimeBranch" ||
                    label.name == "TooltipText")
                    Add(snapshot, label.rectTransform, true);
            foreach (var selectable in sceneRoot.GetComponentsInChildren<Selectable>())
                Add(snapshot, selectable.transform as RectTransform, selectable.IsInteractable());
            foreach (var header in sceneRoot.GetComponentsInChildren<BlockDrag>())
                Add(snapshot, header.transform as RectTransform, true);
            foreach (var slot in sceneRoot.GetComponentsInChildren<FormulaDrop>())
                Add(snapshot, slot.transform as RectTransform, true);
            foreach (var rect in sceneRoot.GetComponentsInChildren<RectTransform>())
                if (rect.name == "OwnerTrace" || rect.name == "StartConnector" ||
                    rect.name == "SnapPreview" || rect.name == "Surface" || rect.name == "Output" ||
                    rect.name == "Equals" || rect.name == "Exponent" || rect.name == "Operator" ||
                    rect.name == "MeanBar" || rect.name == "FractionBar")
                {
                    Add(snapshot, rect, true);
                    if (rect.name == "Surface" || rect.name == "StartConnector")
                    {
                        AddConnector(snapshot, rect, true);
                        AddConnector(snapshot, rect, false);
                    }
                }
            foreach (var scroll in sceneRoot.GetComponentsInChildren<ScrollRect>())
            {
                if (scroll.horizontal)
                    snapshot.horizontalScrollers++;
                Add(snapshot, scroll.viewport, true);
                Add(snapshot, scroll.content, true);
                if (scroll.horizontalScrollbar)
                    Add(snapshot, scroll.horizontalScrollbar.handleRect, true);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            MC_Report(JsonUtility.ToJson(snapshot));
#endif
#endif
        }
        private static void AddConnector(Snapshot snapshot, RectTransform rect, bool top)
        {
            var point =
                rect.TransformPoint(new Vector2(rect.rect.xMin + 49, top ? rect.rect.yMax : rect.rect.yMin));
            string path = rect.name;
            for (var parent = rect.parent; parent; parent = parent.parent)
                path = parent.name + "/" + path;
            snapshot.controls.Add(new Control { name = path + (top ? "/SnapTop" : "/SnapBottom"), text = "",
                                                x = point.x, y = Screen.height - point.y, width = 0,
                                                height = 0, enabled = true });
        }
        private static float Safe(float value) => MotionCommotion.Core.FormulaEvaluator.Finite(value) ? value
                                                                                                      : 0;
        private static void Add(Snapshot snapshot, RectTransform rect, bool enabled)
        {
            if (!rect || !rect.gameObject.activeInHierarchy)
                return;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            string path = rect.name;
            var parent = rect.parent;
            while (parent)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            var text = rect.GetComponentInChildren<Text>();
            var input = rect.GetComponent<InputField>();
            var arrow = rect.GetComponent<DirectionArrow>();
            snapshot.controls.Add(new Control { name = path,
                                                text = input ? input.text
                                                    : text   ? text.text
                                                             : "",
                                                x = corners[0].x, y = Screen.height - corners[2].y,
                                                width = corners[2].x - corners[0].x,
                                                height = corners[2].y - corners[0].y, enabled = enabled,
                                                angle = arrow ? arrow.Angle : 0 });
        }
    }
}
