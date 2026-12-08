using System;
using System.Collections.Generic;
using System.Globalization;
using MotionCommotion.Core;
using UnityEngine;

namespace MotionCommotion
{
    public enum SessionState
    {
        Ready,
        Running,
        Paused,
        Completed
    }
    [DefaultExecutionOrder(-50)]
    public sealed class MotionCommotionSession : MonoBehaviour
    {
        [SerializeField]
        private WorkspaceSettings settings;
        [SerializeField]
        private SimulationController simulation;
        [SerializeField]
        private LevelAttempt attempt;
        private Func<bool> commitPendingEdits;
        public void BindEditCommit(Func<bool> commit) => commitPendingEdits = commit;
        public void UnbindEditCommit(Func<bool> commit)
        {
            if (commitPendingEdits == commit)
                commitPendingEdits = null;
        }
        public event Action Started, Paused, Resumed, ResetCompleted, Cleared, AttemptCompleted;
        public BlockProgram Program { get; } = new BlockProgram();
        public SessionState State { get; private set; } = SessionState.Ready;
        public ProgramRunner Runner { get; private set; }
        public ProgramValidation Validation { get; private set; }
        private readonly List<string> feedback = new List<string>();
        public IReadOnlyList<string> Feedback => feedback;
        public event Action Changed;
        public SimulationController Simulation => simulation;
        public LevelAttempt Attempt => attempt;
        public WorkspaceSettings Settings => settings;
        public double Time => Runner?.Time ?? 0;
        public double TimeBudget { get; private set; }
        public double RemainingTime => Math.Max(0, TimeBudget - Time);
        private SimulationBudgetSettings BudgetSettings =>
            Attempt && Attempt.UsesLevel && Attempt.Definition.OverrideSimulationBudget
            ? Attempt.Definition.SimulationBudget
            : settings.SimulationBudget;
        public double StepSeconds => Math.Round(settings.SimulationStep, 6);
        public bool HasInvalidInputDraft { get; private set; }
        public void ReportInputDraft(bool invalid) => HasInvalidInputDraft = invalid;
        public bool Editable => State == SessionState.Ready;
        private PhysicalSnapshot snapshot;
        private double accumulator;
        public string RuntimeError { get; private set; }
        private void Awake()
        {
            if (!settings || !simulation)
            {
                enabled = false;
                throw new InvalidOperationException("Session requires settings and simulation references.");
            }
            simulation.Ball.ConfigureSpeedLimit(settings.MaximumSpeed);
            Program.Mass = settings.StartingMass.ToString(CultureInfo.InvariantCulture);
            simulation.Ball.SetMass(settings.StartingMass);
            simulation.Ball.SetGravity(settings.StartingGravity);
            simulation.Ball.Body.linearVelocity = settings.StartingVelocity;
            snapshot = simulation.Ball.Capture();
            RefreshValidation();
        }
        public void EditMass(string text)
        {
            if (!Editable)
                return;
            Program.Mass = text;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double mass) &&
                FormulaEvaluator.Finite(mass) && mass >= PhysicsLimits.MinimumMass &&
                mass <= PhysicsLimits.MaximumMass)
                simulation.Ball.SetMass((float)mass);
            RefreshValidation();
            Changed?.Invoke();
        }
        public void RefreshValidation()
        {
            Validation = ProgramValidator.Validate(Program);
            if (Attempt && !Attempt.GoalValid)
                Validation.Issues.Add(new ValidationIssue("experiment", "Invalid goal region settings."));
            var ball = simulation.Ball;
            if (!ball.IsFinite || Math.Abs(ball.Velocity.x) > PhysicsLimits.MaximumAssignedVelocity ||
                Math.Abs(ball.Velocity.y) > PhysicsLimits.MaximumAssignedVelocity)
                Validation.Issues.Add(new ValidationIssue(
                    "experiment",
                    "Starting physical state must be finite and within the supported velocity bounds."));
            if (Math.Abs(ball.CommandedAcceleration.x) > PhysicsLimits.MaximumCommandedAcceleration ||
                Math.Abs(ball.CommandedAcceleration.y) > PhysicsLimits.MaximumCommandedAcceleration)
                Validation.Issues.Add(new ValidationIssue(
                    "experiment", "Starting commanded acceleration exceeds the supported numeric range."));
            if (ball.Gravity < 0 || ball.Gravity > PhysicsLimits.MaximumGravity)
                Validation.Issues.Add(new ValidationIssue(
                    "experiment",
                    "Starting gravity must be nonnegative and within the supported numeric range."));
            if (Math.Abs(ball.Position.x) > PhysicsLimits.MaximumStartingPosition ||
                Math.Abs(ball.Position.y) > PhysicsLimits.MaximumStartingPosition)
                Validation.Issues.Add(new ValidationIssue(
                    "experiment", "Starting position components must be within 1000000 m."));
            if (!FormulaEvaluator.Finite(StepSeconds) || StepSeconds < .001 || StepSeconds > 1)
                Validation.Issues.Add(
                    new ValidationIssue("experiment", "Simulation step must be between 0.001 and 1 second."));
        }
        private double CalculateBudget()
        {
            var config = BudgetSettings;
            if (config == null)
                throw new ArgumentException("Invalid simulation time settings.");
            return SimulationTimeBudget.Calculate(Validation.Commands, StepSeconds, config.BaseSeconds,
                                                  config.SecondsPerBlock, config.MaximumObservationSeconds);
        }
        public void ProgramChanged()
        {
            if (!Editable)
                return;
            RefreshValidation();
            Changed?.Invoke();
        }
        public bool Run()
        {
            if (!Editable || HasInvalidInputDraft)
                return false;
            if (commitPendingEdits != null && !commitPendingEdits())
                return false;
            RefreshValidation();
            if (!Validation.Valid)
            {
                Changed?.Invoke();
                return false;
            }
            try
            {
                TimeBudget = CalculateBudget();
            }
            catch (ArgumentException error)
            {
                Validation.Issues.Add(new ValidationIssue("experiment", error.Message));
                Changed?.Invoke();
                return false;
            }
            simulation.Ball.ClearSpeedWarning();
            snapshot = simulation.Ball.Capture();
            feedback.Clear();
            RuntimeError = null;
            accumulator = 0;
            Runner = new ProgramRunner(Validation.Commands, StepSeconds);
            Runner.Action += Apply;
            State = SessionState.Running;
            Started?.Invoke();
            try
            {
                if (Attempt)
                    Attempt.EvaluatePosition();
                if (!CompleteAttempt())
                    Runner.DrainInstantCommands();
            }
            catch (Exception e)
            {
                Fail(e);
            }
            Changed?.Invoke();
            return true;
        }
        private void Apply(SimulationAction action)
        {
            switch (action.Kind)
            {
            case ActionKind.Kick:
                double impulse = action.Value * ProgramRunner.KickEquivalentSeconds;
                simulation.Ball.Kick((float)impulse, (float)action.Angle);
                Log(string.Format(CultureInfo.InvariantCulture,
                                  "t={0:G5}s  Kick {1:G5} N → {2:G5} N·s at {3:G5}°", action.Time,
                                  action.Value, impulse, action.Angle));
                break;
            case ActionKind.Gravity:
                simulation.Ball.SetGravity((float)action.Value);
                Log(string.Format(CultureInfo.InvariantCulture,
                                  "t={0:G5}s  Gravity → {1:G5} m/s² downward; no kick", action.Time,
                                  action.Value));
                break;
            case ActionKind.Velocity:
                simulation.Ball.SetVelocity(Directed(action.Value, action.Angle));
                Log($"t={action.Time:G5}s Velocity → {action.Value:G5} m/s at {action.Angle:G5}°");
                break;
            case ActionKind.Acceleration:
                simulation.Ball.SetCommandedAcceleration(Directed(action.Value, action.Angle));
                Log($"t={action.Time:G5}s Commanded acceleration → {action.Value:G5} m/s² at {action.Angle:G5}°");
                break;
            case ActionKind.Mass:
                simulation.Ball.SetMass((float)action.Value);
                Log($"t={action.Time:G5}s Mass → {action.Value:G5} kg");
                break;
            case ActionKind.VelocityChange:
                simulation.Ball.SetVelocity(simulation.Ball.Body.linearVelocity +
                                            Directed(action.Value, action.Angle));
                Log($"t={action.Time:G5}s Velocity change → {action.Value:G5} m/s at {action.Angle:G5}°");
                break;
            case ActionKind.Position:
            case ActionKind.Displacement:
                var destination =
                    (action.Kind == ActionKind.Position ? snapshot.Position : simulation.Ball.Position) +
                    Directed(action.Value, action.Angle);
                if (Math.Abs(destination.x) > PhysicsLimits.MaximumStartingPosition ||
                    Math.Abs(destination.y) > PhysicsLimits.MaximumStartingPosition)
                    throw new InvalidOperationException(
                        "Position destination exceeds the supported world bounds.");
                simulation.Ball.Place(destination);
                if (Attempt)
                    Attempt.EvaluatePosition();
                Log($"t={action.Time:G5}s Position → ({destination.x:G5}, {destination.y:G5}) m");
                CompleteAttempt();
                break;
            default:
                throw new ArgumentOutOfRangeException();
            }
        }
        private static Vector2 Directed(double value, double angle)
        {
            double radians = angle * Math.PI / 180;
            return new Vector2((float)(value * Math.Cos(radians)), (float)(value * Math.Sin(radians)));
        }
        private void Log(string message)
        {
            feedback.Add(message);
            if (Feedback.Count > 12)
                feedback.RemoveAt(0);
        }
        public void TogglePause()
        {
            if (RuntimeError != null)
                return;
            if (State == SessionState.Running)
            {
                State = SessionState.Paused;
                Paused?.Invoke();
            }
            else if (State == SessionState.Paused)
            {
                State = SessionState.Running;
                Resumed?.Invoke();
            }
            Changed?.Invoke();
        }
        public void PauseForModal()
        {
            if (State == SessionState.Running)
            {
                State = SessionState.Paused;
                Changed?.Invoke();
            }
        }
        private void Update()
        {
            if (State != SessionState.Running)
                return;
            accumulator += UnityEngine.Time.unscaledDeltaTime;
            int steps = 0;
            try
            {
                while (accumulator + 1e-9 >= StepSeconds && State == SessionState.Running && steps++ < 100)
                {
                    accumulator -= StepSeconds;
                    AdvanceOneStep();
                }
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }
        public void AdvanceOneStep()
        {
            if (State != SessionState.Running || Runner == null)
                return;
            var previous = Attempt && Attempt.UsesLevel ? Attempt.BallCenter : simulation.Ball.Position;
            simulation.Step((float)StepSeconds);
            Runner.AdvancePhysicsStep(false);
            if (Attempt)
                Attempt.EvaluateStep(previous);
            if (CompleteAttempt())
                return;
            if (Time + StepSeconds * 1e-8 >= TimeBudget)
            {
                if (Attempt)
                    Attempt.Exhausted();
                FinishAttempt();
                return;
            }
            Runner.DrainInstantCommands();
        }
        private bool CompleteAttempt()
        {
            if (!Attempt || Attempt.Outcome == AttemptOutcome.None)
                return false;
            FinishAttempt();
            return true;
        }
        private void FinishAttempt()
        {
            Runner.Stop();
            State = SessionState.Completed;
            accumulator = 0;
            AttemptCompleted?.Invoke();
            Changed?.Invoke();
        }
        private void Fail(Exception error)
        {
            State = SessionState.Paused;
            RuntimeError = error.Message;
            Log("Stopped: " + error.Message);
            Changed?.Invoke();
        }
        public void ResetExperiment()
        {
            if (Runner != null)
                Runner.Action -= Apply;
            Runner = null;
            TimeBudget = 0;
            accumulator = 0;
            feedback.Clear();
            RuntimeError = null;
            simulation.Ball.Restore(snapshot);
            State = SessionState.Ready;
            if (Attempt)
                Attempt.ResetOutcome();
            ResetCompleted?.Invoke();
            Program.Mass = snapshot.Mass.ToString(CultureInfo.InvariantCulture);
            RefreshValidation();
            Changed?.Invoke();
        }
        public void Clear()
        {
            if (!Editable)
                return;
            bool hadCommands = Program.Commands.Count > 0;
            Program.Commands.Clear();
            feedback.Clear();
            RefreshValidation();
            if (hadCommands)
                Cleared?.Invoke();
            Changed?.Invoke();
        }
        private void OnDestroy()
        {
            if (Runner != null)
                Runner.Action -= Apply;
        }
    }
}
