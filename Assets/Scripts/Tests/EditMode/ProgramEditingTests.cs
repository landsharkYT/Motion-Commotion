using System.Linq;
using MotionCommotion.Core;
using NUnit.Framework;

namespace MotionCommotion.Tests
{
    public sealed class ProgramEditingTests
    {
        private static ProgramCommand Direction(string angle="0")
        { var direction=new ProgramCommand(CommandKind.Direction) { DirectionAttachmentInitialized=true }; direction.Value.Text=angle; return direction; }
        [Test] public void BothAssemblyOrdersKeepTwoInstructionsAndTheOriginalBudget()
        {
            foreach(bool equationFirst in new[]{true,false})
            {
                var program=new BlockProgram(); var direction=Direction("90"); var force=new ProgramCommand(CommandKind.Force);
                if(equationFirst) { program.Commands.Add(force); Assert.That(ProgramEditing.AttachDirection(program,direction,force),Is.True); }
                else { program.Commands.Add(direction); Assert.That(ProgramEditing.AttachEquation(program,force,direction),Is.True); }
                Assert.That(program.Commands,Is.EqualTo(new[]{direction,force})); Assert.That(ProgramEditing.Groups(program).Count,Is.EqualTo(1));
                var validation=ProgramValidator.Validate(program); Assert.That(validation.Valid,Is.True);
                Assert.That(SimulationTimeBudget.Calculate(validation.Commands,.02,5,1,60),Is.EqualTo(7));
                var runner=new ProgramRunner(validation.Commands,.02); double angle=-1; runner.Action+=action=>angle=action.Angle;
                runner.DrainInstantCommands(); Assert.That(angle,Is.EqualTo(90)); Assert.That(runner.Time,Is.Zero);
            }
        }
        [Test] public void ReplacementAndUnlinkKeepEquationAndItsNestedValues()
        {
            var program=new BlockProgram(); var first=Direction(); var force=new ProgramCommand(CommandKind.Force);
            force.Value.Expression.Inputs[1].Expression=new FormulaExpression(FormulaId.AverageAcceleration);
            var expression=force.Value.Expression; program.Commands.Add(force); ProgramEditing.AttachDirection(program,first,force);
            var replacement=Direction("45"); Assert.That(ProgramEditing.AttachDirection(program,replacement,force),Is.True);
            Assert.That(program.Commands,Is.EqualTo(new[]{replacement,force})); Assert.That(force.Value.Expression,Is.SameAs(expression));
            Assert.That(ProgramEditing.Unlink(program,force),Is.True); Assert.That(program.Commands.Single(),Is.SameAs(force));
            Assert.That(ProgramValidator.Validate(program).Valid,Is.False); Assert.That(force.Value.Expression.Inputs[1].Expression,Is.Not.Null);
        }
        [Test] public void AtomicMoveAndDeleteNeverSplitAnAssembly()
        {
            var program=new BlockProgram(); var direction=Direction(); var force=new ProgramCommand(CommandKind.Force); var wait=new ProgramCommand(CommandKind.Wait);
            program.Commands.Add(force); ProgramEditing.AttachDirection(program,direction,force); program.Commands.Add(wait);
            Assert.That(ProgramEditing.Move(program,force,3),Is.True); Assert.That(program.Commands,Is.EqualTo(new[]{wait,direction,force}));
            Assert.That(ProgramEditing.Move(program,wait,2),Is.False); Assert.That(program.Commands,Is.EqualTo(new[]{wait,direction,force}));
            Assert.That(ProgramEditing.Remove(program,direction),Is.True); Assert.That(program.Commands.Single(),Is.SameAs(wait));
        }
        [Test] public void LegacyPairsUpgradeButUnboundNeighboursDoNotBecomeAttached()
        {
            var legacy=new BlockProgram(); var direction=new ProgramCommand(CommandKind.Direction); var force=new ProgramCommand(CommandKind.Force);
            legacy.Commands.Add(direction); legacy.Commands.Add(force); ProgramEditing.InitializeAttachments(legacy);
            Assert.That(direction.DirectionTargetId,Is.EqualTo(force.Id)); Assert.That(ProgramValidator.Validate(legacy).Valid,Is.True);
            var unbound=new BlockProgram(); unbound.Commands.Add(Direction()); unbound.Commands.Add(new ProgramCommand(CommandKind.Force));
            ProgramEditing.InitializeAttachments(unbound); Assert.That(ProgramEditing.Groups(unbound).Count,Is.EqualTo(2)); Assert.That(ProgramValidator.Validate(unbound).Valid,Is.False);
            var separated=new BlockProgram(); separated.Commands.Add(new ProgramCommand(CommandKind.Direction)); separated.Commands.Add(new ProgramCommand(CommandKind.Wait)); separated.Commands.Add(new ProgramCommand(CommandKind.Force));
            ProgramEditing.InitializeAttachments(separated); Assert.That(separated.Commands[0].DirectionTargetId,Is.Null);
        }
        [Test] public void FilledSlotsRejectAnotherEquationOrAnAssemblyDonation()
        {
            var program=new BlockProgram(); var force=new ProgramCommand(CommandKind.Force); var direction=Direction(); program.Commands.Add(force); ProgramEditing.AttachDirection(program,direction,force);
            var other=new ProgramCommand(CommandKind.Position); program.Commands.Add(other); var otherDirection=Direction(); ProgramEditing.AttachDirection(program,otherDirection,other);
            Assert.That(ProgramEditing.AttachEquation(program,new ProgramCommand(CommandKind.Position),direction),Is.False);
            Assert.That(ProgramEditing.AttachDirection(program,otherDirection,force),Is.False); Assert.That(program.Commands.Count,Is.EqualTo(4));
            Assert.That(ProgramEditing.AttachDirection(program,Direction(),new ProgramCommand(CommandKind.Weight)),Is.False);
        }
    }
}
