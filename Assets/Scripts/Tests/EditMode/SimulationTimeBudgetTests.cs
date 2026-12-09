using System;
using MotionCommotion.Core;
using NUnit.Framework;

namespace MotionCommotion.Tests
{
    public sealed class SimulationTimeBudgetTests
    {
        [Test] public void CountAndWaitAllowanceAreIndependentAndObservationIsCapped()
        {
            var program=new BlockProgram(); program.Commands.Add(new ProgramCommand(CommandKind.Direction)); program.Commands.Add(new ProgramCommand(CommandKind.Force));
            Assert.That(SimulationTimeBudget.Calculate(ProgramValidator.Validate(program).Commands,.02,5,1,60),Is.EqualTo(7));
            var wait=new ProgramCommand(CommandKind.Wait); wait.Value.Text="2"; program.Commands.Add(wait);
            program.Commands.Add(new ProgramCommand(CommandKind.Direction)); program.Commands.Add(new ProgramCommand(CommandKind.Force));
            Assert.That(SimulationTimeBudget.Calculate(ProgramValidator.Validate(program).Commands,.02,5,1,60),Is.EqualTo(12));
            Assert.That(SimulationTimeBudget.Calculate(ProgramValidator.Validate(program).Commands,.02,5,100,60),Is.EqualTo(62));
        }
        [Test] public void WaitRoundingAndNestedValuesDoNotInflateBlockCount()
        {
            var commands=new[]{new CompiledCommand("wait",CommandKind.Wait,.001)};
            Assert.That(SimulationTimeBudget.Calculate(commands,.02,5,1,60),Is.EqualTo(6.02).Within(1e-9));
            var program=new BlockProgram(); var wait=new ProgramCommand(CommandKind.Wait); wait.Value.Expression=new FormulaExpression(FormulaId.LaterTime); program.Commands.Add(wait);
            Assert.That(SimulationTimeBudget.Calculate(ProgramValidator.Validate(program).Commands,.02,5,1,60),Is.EqualTo(8));
        }
        [Test] public void InvalidSettingsAreRejectedAndBudgetAllowsAtLeastOneStep()
        {
            var commands=new CompiledCommand[0];
            Assert.Throws<ArgumentException>(()=>SimulationTimeBudget.Calculate(commands,.02,double.NaN,1,60));
            Assert.Throws<ArgumentException>(()=>SimulationTimeBudget.Calculate(commands,.02,5,-1,60));
            Assert.That(SimulationTimeBudget.Calculate(commands,.02,.001,0,.001),Is.EqualTo(.02));
        }
    }
}
