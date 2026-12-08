using System;
using System.Collections.Generic;

namespace MotionCommotion.Core
{
    public static class SimulationTimeBudget
    {
        public static double Calculate(IReadOnlyList<CompiledCommand> commands, double step,
                                       double baseSeconds, double secondsPerBlock, double maximumObservation)
        {
            if (!FormulaEvaluator.Finite(step) || step <= 0 || !FormulaEvaluator.Finite(baseSeconds) ||
                baseSeconds <= 0 || !FormulaEvaluator.Finite(secondsPerBlock) || secondsPerBlock < 0 ||
                !FormulaEvaluator.Finite(maximumObservation) || maximumObservation <= 0)
                throw new ArgumentException("Invalid simulation time settings.");
            double duration = Math.Min(baseSeconds + commands.Count * secondsPerBlock, maximumObservation);
            foreach (var command in commands)
                if (command.Kind == CommandKind.Wait && command.Value > 0)
                    duration += Math.Max(1, Math.Ceiling(command.Value / step - 1e-10)) * step;
            if (!FormulaEvaluator.Finite(duration))
                throw new ArgumentException("Invalid simulation time settings.");
            return Math.Max(1, Math.Ceiling(duration / step - 1e-10)) * step;
        }
    }
}
