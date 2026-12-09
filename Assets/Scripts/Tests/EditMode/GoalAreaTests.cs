using MotionCommotion.Core;
using NUnit.Framework;

namespace MotionCommotion.Tests
{
    public sealed class GoalAreaTests
    {
        private readonly GoalArea area=new GoalArea(4.75,-.5,11.25,.5);
        [TestCase(4.25,0,true)]
        [TestCase(4.249,0,false)]
        [TestCase(8,1,true)]
        [TestCase(8,1.001,false)]
        [TestCase(11.75,0,true)]
        [TestCase(4.3,.95,false)]
        public void CircleOverlapUsesRealEdgesAndRoundedCorners(double x,double y,bool expected)
        { Assert.That(area.Overlaps(x,y,.5),Is.EqualTo(expected)); }
        [TestCase(3,0,13,0,true)]
        [TestCase(13,0,3,0,true)]
        [TestCase(8,2,8,-2,true)]
        [TestCase(3,1.01,13,1.01,false)]
        [TestCase(4.3,.95,4.3,2,false)]
        [TestCase(3,0,3,0,false)]
        public void SweptCircleFindsCrossingsWithoutCornerFalsePositives(double ax,double ay,double bx,double by,bool expected)
        { Assert.That(area.Crossed(ax,ay,bx,by,.5),Is.EqualTo(expected)); }
        [Test] public void StoppingDuringAnActionSuppressesLaterInstantCommandsAndClockSteps()
        {
            var commands=new[]{new CompiledCommand("position",CommandKind.Position,8),new CompiledCommand("gravity",CommandKind.Gravity,0)};
            var runner=new ProgramRunner(commands,.02); int actions=0;
            runner.Action+=action=> { actions++; runner.Stop(); };
            runner.DrainInstantCommands(); runner.DrainInstantCommands(); runner.AdvancePhysicsStep();
            Assert.That(actions,Is.EqualTo(1)); Assert.That(runner.Time,Is.Zero); Assert.That(runner.CurrentId,Is.Null);
        }
    }
}
