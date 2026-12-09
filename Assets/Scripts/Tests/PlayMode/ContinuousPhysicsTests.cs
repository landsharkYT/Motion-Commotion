using System.Collections;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MotionCommotion.Tests
{
    public sealed class ContinuousPhysicsTests
    {
        private MotionCommotionSession session;
        private WorkspaceSettings settings;
        private SimulationBudgetSettings original;
        [UnitySetUp] public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("Sandbox"); yield return null;
            session=Object.FindAnyObjectByType<MotionCommotionSession>(); session.enabled=false;
            settings=session.Settings; original=settings.SimulationBudget; ConfigurationAuthoring.Set(settings,"simulationBudget",new SimulationBudgetSettings());
            session.Simulation.Ball.SetGravity(0); session.Simulation.Ball.Body.position=new Vector2(0,3); session.Simulation.Ball.transform.position=new Vector2(0,3); Physics2D.SyncTransforms();
        }
        [UnityTearDown] public IEnumerator TearDown() { ConfigurationAuthoring.Set(settings,"simulationBudget",original); yield return SceneManager.LoadSceneAsync("LevelEditor"); }
        private void Kick(string angle="0")
        { var direction=new ProgramCommand(CommandKind.Direction); direction.Value.Text=angle; session.Program.Commands.Add(direction); session.Program.Commands.Add(new ProgramCommand(CommandKind.Force)); }
        [UnityTest] public IEnumerator ForceOnlyChangesVelocityImmediatelyThenMovesWithoutWait()
        {
            Kick(); session.ProgramChanged(); Assert.That(session.Run(),Is.True); Assert.That(session.Time,Is.Zero); Assert.That(session.Simulation.Ball.Velocity.x,Is.EqualTo(1).Within(.001));
            Assert.That(session.Runner.Complete,Is.True); Assert.That(session.State,Is.EqualTo(SessionState.Running));
            var start=session.Simulation.Ball.Position; session.AdvanceOneStep(); Assert.That(session.Time,Is.EqualTo(.02)); Assert.That(session.Simulation.Ball.Position.x,Is.GreaterThan(start.x));
            Assert.That(session.Runner.CurrentId,Is.Null); yield return null;
        }
        [UnityTest] public IEnumerator WaitBuffersSecondKickAndDoesNotControlKickDuration()
        {
            Kick(); var wait=new ProgramCommand(CommandKind.Wait); wait.Value.Text="0.04"; session.Program.Commands.Add(wait); Kick("90"); session.ProgramChanged(); session.Run();
            session.AdvanceOneStep(); Assert.That(session.Simulation.Ball.Velocity.x,Is.EqualTo(1).Within(.001)); Assert.That(session.Simulation.Ball.Velocity.y,Is.Zero.Within(.001));
            session.AdvanceOneStep(); Assert.That(session.Time,Is.EqualTo(.04)); Assert.That(session.Simulation.Ball.Velocity.y,Is.EqualTo(1).Within(.001));
            session.AdvanceOneStep(); Assert.That(session.State,Is.EqualTo(SessionState.Running)); Assert.That(session.Simulation.Ball.Velocity.y,Is.EqualTo(1).Within(.001)); yield return null;
        }
        [UnityTest] public IEnumerator ConsecutiveKicksShareInstantAndPausePreservesClockAndDeadline()
        {
            Kick(); Kick("90"); session.ProgramChanged(); session.Run(); Assert.That(session.Time,Is.Zero); Assert.That(Vector2.Distance(session.Simulation.Ball.Velocity,Vector2.one),Is.LessThan(.001));
            session.AdvanceOneStep(); double time=session.Time,remaining=session.RemainingTime; session.TogglePause(); session.AdvanceOneStep();
            Assert.That(session.Time,Is.EqualTo(time)); Assert.That(session.RemainingTime,Is.EqualTo(remaining));
            session.TogglePause(); session.AdvanceOneStep(); Assert.That(session.Time,Is.GreaterThan(time));
            session.ResetExperiment(); Assert.That(session.TimeBudget,Is.Zero); Assert.That(session.State,Is.EqualTo(SessionState.Ready)); yield return null;
        }
        [UnityTest] public IEnumerator StationarySandboxExpiresAndResetRestoresEditing()
        {
            ConfigurationAuthoring.Set(settings,"simulationBudget",new SimulationBudgetSettings(.04f,0));
            session.Program.Commands.Add(new ProgramCommand(CommandKind.Wait)); session.Program.Commands[0].Value.Text="0"; session.ProgramChanged(); session.Run();
            Assert.That(session.TimeBudget,Is.EqualTo(.04).Within(.001)); session.AdvanceOneStep(); Assert.That(session.State,Is.EqualTo(SessionState.Running));
            session.AdvanceOneStep(); Assert.That(session.State,Is.EqualTo(SessionState.Completed)); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            var position=session.Simulation.Ball.Position; session.AdvanceOneStep(); Assert.That(session.Simulation.Ball.Position,Is.EqualTo(position));
            session.ResetExperiment(); Assert.That(session.Editable,Is.True); yield return null;
        }
        [UnityTest] public IEnumerator LevelOverrideIsCapturedAtRunAndFinalDeadlineStepCanWin()
        {
            yield return SceneManager.LoadSceneAsync("InGame"); yield return null;
            session=Object.FindAnyObjectByType<MotionCommotionSession>(); session.enabled=false;
            var definition=session.Attempt.Definition; bool originalOverride=definition.OverrideSimulationBudget;
            var originalBudget=definition.SimulationBudget;
            try
            {
                ConfigurationAuthoring.Set(definition,"overrideSimulationBudget",true);
                ConfigurationAuthoring.Set(definition,"simulationBudget",new SimulationBudgetSettings(2,0));
                var ball=session.Simulation.Ball; ball.Body.position=new Vector2(7,2); ball.transform.position=new Vector2(7,2); Physics2D.SyncTransforms();
                var wait=new ProgramCommand(CommandKind.Wait); wait.Value.Text="0"; session.Program.Commands.Add(wait);
                Assert.That(session.Run(),Is.True); Assert.That(session.TimeBudget,Is.EqualTo(2));
                while(session.State==SessionState.Running) session.AdvanceOneStep();
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); double landingTime=session.Time;
                session.ResetExperiment(); ConfigurationAuthoring.Set(definition,"simulationBudget",new SimulationBudgetSettings((float)(landingTime-.005),0));
                Assert.That(session.Run(),Is.True); Assert.That(session.TimeBudget,Is.EqualTo(landingTime).Within(.0001));
                ConfigurationAuthoring.Set(definition,"simulationBudget",new SimulationBudgetSettings(30,0));
                Assert.That(session.TimeBudget,Is.EqualTo(landingTime).Within(.0001));
                while(session.State==SessionState.Running) session.AdvanceOneStep();
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); Assert.That(session.Time,Is.EqualTo(session.TimeBudget).Within(.0001));
                session.ResetExperiment(); ball.Body.position=Vector2.zero; ball.transform.position=Vector2.zero; Physics2D.SyncTransforms();
                ConfigurationAuthoring.Set(definition,"simulationBudget",new SimulationBudgetSettings(.04f,0)); Assert.That(session.Run(),Is.True);
                session.AdvanceOneStep(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
                session.AdvanceOneStep(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Lost));
            }
            finally { ConfigurationAuthoring.Set(definition,"overrideSimulationBudget",originalOverride); ConfigurationAuthoring.Set(definition,"simulationBudget",originalBudget); }
        }
    }
}
