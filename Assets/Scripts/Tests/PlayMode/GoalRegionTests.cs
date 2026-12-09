using System.Collections;
using MotionCommotion.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MotionCommotion.Tests
{
    [Category("CharacterAndGoals")]
    public sealed class GoalRegionTests
    {
        private MotionCommotionSession session;
        private BallBody ball;
        private LevelEnvironment environment;
        [UnitySetUp] public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("InGame"); yield return null;
            session=Object.FindAnyObjectByType<MotionCommotionSession>(); session.enabled=false;
            ball=session.Simulation.Ball; environment=session.GetComponentInParent<GameplayScene>().GetComponentInChildren<LevelEnvironment>();
        }
        [UnityTearDown] public IEnumerator TearDown() { yield return SceneManager.LoadSceneAsync("LevelEditor"); }
        private void Move(float x,float y)
        { ball.Body.position=new Vector2(x,y); ball.transform.position=ball.Body.position; Physics2D.SyncTransforms(); }
        private void Wait(string seconds="0")
        { var command=new ProgramCommand(CommandKind.Wait); command.Value.Text=seconds; session.Program.Commands.Add(command); }
        private void Position(string distance,CommandKind kind=CommandKind.Position)
        {
            session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction));
            var command=new ProgramCommand(kind); var inputs=command.Value.Expression.Inputs;
            inputs[0].Text=distance;
            if(kind==CommandKind.Position) { inputs[1].Text="0"; inputs[2].Text="0"; inputs[3].Text="0"; }
            else inputs[1].Text="1";
            session.Program.Commands.Add(command);
        }
        [UnityTest] public IEnumerator PositionAndDisplacementWinImmediatelyAndSuppressFollowingActions()
        {
            foreach(var kind in new[]{CommandKind.Position,CommandKind.Displacement})
            {
                session.Program.Commands.Clear(); Position("8",kind);
                var weight=new ProgramCommand(CommandKind.Weight); weight.Value.Expression.Inputs[1].Text="0"; session.Program.Commands.Add(weight);
                ball.SetVelocity(Vector2.up); ball.SetCommandedAcceleration(Vector2.right);
                Assert.That(session.Run(),Is.True); Assert.That(session.RuntimeError,Is.Null);
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); Assert.That(session.State,Is.EqualTo(SessionState.Completed));
                Assert.That(session.Time,Is.Zero); Assert.That(ball.Position,Is.EqualTo(new Vector2(8,0)));
                Assert.That(ball.Gravity,Is.EqualTo(9.81f).Within(.001)); Assert.That(ball.Velocity,Is.EqualTo(Vector2.up)); Assert.That(ball.CommandedAcceleration,Is.EqualTo(Vector2.right));
                session.AdvanceOneStep(); Assert.That(session.Time,Is.Zero); Assert.That(session.Runner.CurrentId,Is.Null);
                session.ResetExperiment(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None)); Assert.That(ball.Position,Is.EqualTo(Vector2.zero));
            }
            yield return null;
        }
        [UnityTest] public IEnumerator TeleportPathAcrossGoalDoesNotWinOnLaterPhysicsSteps()
        {
            Position("16"); Wait("1"); ball.SetGravity(0); Assert.That(session.Run(),Is.True);
            Assert.That(ball.Position.x,Is.EqualTo(16)); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            session.AdvanceOneStep(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None)); yield return null;
        }
        [UnityTest] public IEnumerator InvalidFollowingInstructionRejectsBeforeAnEarlyTeleportWin()
        {
            Position("8"); session.Program.Commands.Add(new ProgramCommand(CommandKind.Force));
            Assert.That(session.Run(),Is.False); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            Assert.That(ball.Position,Is.EqualTo(Vector2.zero)); Assert.That(session.State,Is.EqualTo(SessionState.Ready)); yield return null;
        }
        [UnityTest] public IEnumerator SandboxNeverAwardsGoalOutcomeForTeleportOrRun()
        {
            yield return SceneManager.LoadSceneAsync("Sandbox"); yield return null;
            session=Object.FindAnyObjectByType<MotionCommotionSession>(); session.enabled=false; ball=session.Simulation.Ball;
            Position("8"); Assert.That(session.Run(),Is.True); Assert.That(session.RuntimeError,Is.Null);
            Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None)); session.AdvanceOneStep();
            Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None)); yield return null;
        }
        [UnityTest] public IEnumerator SolidDestinationCannotAwardWinAndRestoresPreviousPosition()
        {
            var obstacle=new GameObject("GoalObstacle"); obstacle.transform.position=new Vector2(8,0); obstacle.AddComponent<BoxCollider2D>(); Physics2D.SyncTransforms();
            Position("8"); Assert.That(session.Run(),Is.True); Assert.That(session.State,Is.EqualTo(SessionState.Paused));
            Assert.That(session.RuntimeError,Does.Contain("overlaps solid")); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            Assert.That(ball.Position,Is.EqualTo(Vector2.zero)); Object.Destroy(obstacle); yield return null;
        }
        [UnityTest] public IEnumerator StartingOverlapWinsOnlyAfterValidRunAndResetDoesNotWin()
        {
            Move(8,0); session.Attempt.EvaluatePosition(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            session.Program.Commands.Add(new ProgramCommand(CommandKind.Direction));
            Assert.That(session.Run(),Is.False); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            session.Program.Commands.Clear(); var weight=new ProgramCommand(CommandKind.Weight); weight.Value.Expression.Inputs[1].Text="0"; session.Program.Commands.Add(weight);
            Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); Assert.That(ball.Gravity,Is.EqualTo(9.81f).Within(.001));
            session.ResetExperiment(); session.Attempt.EvaluatePosition(); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None)); Assert.That(session.State,Is.EqualTo(SessionState.Ready));
            Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); yield return null;
        }
        [UnityTest] public IEnumerator BoundsMatchTheVisibleStripAndLeaveSolidColliderUnchanged()
        {
            var solid=environment.LandingSurface.bounds; var area=environment.Goal;
            Assert.That(area.Left,Is.EqualTo(4.98).Within(.0001)); Assert.That(area.Right,Is.EqualTo(11.02).Within(.0001)); Assert.That(area.Bottom,Is.EqualTo(-.5)); Assert.That(area.Top,Is.EqualTo(-.4).Within(.0001));
            Move(4.3f,0); Wait(); Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            session.ResetExperiment(); Move(4.71f,0); Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won));
            session.ResetExperiment(); ConfigurationAuthoring.Set(environment,"goalHorizontalPadding",.5f); ConfigurationAuthoring.Set(environment,"goalHeight",2f);
            Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won));
            Assert.That(environment.LandingSurface.bounds,Is.EqualTo(solid));
            session.ResetExperiment(); ConfigurationAuthoring.Set(environment,"goalHeight",float.NaN); Assert.That(session.Run(),Is.False); yield return null;
        }
        [UnityTest] public IEnumerator FastCrossingWinsBetweenSamplesAndPauseDoesNotEvaluate()
        {
            ConfigurationAuthoring.Set(environment,"goalHeight",.05f); Move(4.49f,1); ball.SetGravity(0); ball.SetVelocity(Vector2.down*100); Wait("1");
            Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            session.TogglePause(); session.AdvanceOneStep(); Assert.That(session.Time,Is.Zero); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None));
            var definition=session.Attempt.Definition; float fall=definition.FallY;
            try
            {
                ConfigurationAuthoring.Set(definition,"fallY",0f); session.TogglePause(); session.AdvanceOneStep();
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won)); Assert.That(session.Time,Is.EqualTo(.02));
            }
            finally { ConfigurationAuthoring.Set(definition,"fallY",fall); }
            Assert.That(environment.Goal.Overlaps(ball.Position.x,ball.Position.y,.5),Is.False); yield return null;
        }
        [UnityTest] public IEnumerator VisibleGapsAndDecorativeOverhangDoNotAwardWins()
        {
            foreach(var point in new[]{new Vector2(4.3f,0),new Vector2(4.4f,0),new Vector2(4.6f,.2f),new Vector2(8,.25f),new Vector2(8,.5f)})
            {
                session.Program.Commands.Clear(); Move(point.x,point.y); Wait(); ball.SetGravity(0);
                Assert.That(session.Run(),Is.True);
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None),point.ToString());
                session.AdvanceOneStep();
                Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.None),point.ToString());
                session.ResetExperiment();
            }
            Move(8,.09f); Assert.That(session.Run(),Is.True); Assert.That(session.Attempt.Outcome,Is.EqualTo(AttemptOutcome.Won));
            yield return null;
        }
        [UnityTest] public IEnumerator InstantWinFramesFollowingBallWithoutChangingZoomOrFreeView()
        {
            var follow=session.GetComponentInParent<GameplayScene>().GetComponentInChildren<OrbCamera>(true); var camera=session.GetComponentInParent<GameplayScene>().GetComponentInChildren<Camera>();
            foreach(var candidate in session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<Camera>()) if(candidate.name=="PhysicsCamera") camera=candidate;
            Assert.That(follow.TryZoom(camera.pixelRect.center,.8f),Is.True); float zoom=follow.Zoom;
            Position("8"); Assert.That(session.Run(),Is.True); yield return null;
            var point=camera.WorldToViewportPoint(ball.transform.position);
            Assert.That(point.x,Is.InRange(0f,1f)); Assert.That(point.y,Is.InRange(0f,1f)); Assert.That(follow.Zoom,Is.EqualTo(zoom));
            System.Array.Find(session.GetComponentInParent<GameplayScene>().GetComponentsInChildren<UnityEngine.UI.Button>(),button=>button.name=="Retry").onClick.Invoke(); yield return null;
            var from=camera.pixelRect.center; Assert.That(follow.TryPan(from,from+new Vector2(100,0)),Is.True);
            Assert.That(follow.Mode,Is.EqualTo(CameraMode.Free)); var position=camera.transform.position; zoom=follow.Zoom;
            Assert.That(session.Run(),Is.True); yield return null;
            Assert.That(follow.Mode,Is.EqualTo(CameraMode.Free)); Assert.That(camera.transform.position,Is.EqualTo(position)); Assert.That(follow.Zoom,Is.EqualTo(zoom));
        }
    }
}
