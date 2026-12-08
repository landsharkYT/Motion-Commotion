using System.Collections.Generic;

namespace MotionCommotion.Core
{
    public sealed class ProgramGroup
    {
        public readonly int Index, Count;
        public readonly ProgramCommand Command, Direction, Equation;
        public ProgramGroup(int index, ProgramCommand first, ProgramCommand second = null)
        {
            Index = index;
            Count = second == null ? 1 : 2;
            Command = second ?? first;
            Direction = first.Kind == CommandKind.Direction ? first : null;
            Equation = second ?? (EquationCommands.RequiresDirection(first.Kind) ? first : null);
        }
    }
    public static class ProgramEditing
    {
        public static bool IsPair(ProgramCommand direction, ProgramCommand equation) => direction.Kind
                == CommandKind.Direction
            && EquationCommands.RequiresDirection(equation.Kind) &&
            (!direction.DirectionAttachmentInitialized || direction.DirectionTargetId == equation.Id);
        public static void InitializeAttachments(BlockProgram program)
        {
            for (int i = 0; i < program.Commands.Count; i++)
            {
                var direction = program.Commands[i];
                if (direction.Kind != CommandKind.Direction || direction.DirectionAttachmentInitialized)
                    continue;
                direction.DirectionTargetId = i + 1 < program.Commands.Count &&
                        EquationCommands.RequiresDirection(program.Commands[i + 1].Kind)
                    ? program.Commands[i + 1].Id
                    : null;
                direction.DirectionAttachmentInitialized = true;
            }
        }
        public static List<ProgramGroup> Groups(BlockProgram program)
        {
            var groups = new List<ProgramGroup>();
            for (int i = 0; i < program.Commands.Count; i++)
            {
                var first = program.Commands[i];
                if (i + 1 < program.Commands.Count && IsPair(first, program.Commands[i + 1]))
                {
                    groups.Add(new ProgramGroup(i, first, program.Commands[i + 1]));
                    i++;
                }
                else
                    groups.Add(new ProgramGroup(i, first));
            }
            return groups;
        }
        public static ProgramGroup GroupFor(BlockProgram program, ProgramCommand command)
        {
            foreach (var group in Groups(program))
                if (group.Command == command || group.Direction == command)
                    return group;
            return null;
        }
        public static bool AttachDirection(BlockProgram program, ProgramCommand direction,
                                           ProgramCommand equation)
        {
            if (direction.Kind != CommandKind.Direction ||
                !EquationCommands.RequiresDirection(equation.Kind) || !program.Commands.Contains(equation))
                return false;
            var source = GroupFor(program, direction);
            if (source != null && source.Count != 1)
                return false;
            var target = GroupFor(program, equation);
            program.Commands.Remove(direction);
            if (target.Direction != null)
                program.Commands.Remove(target.Direction);
            direction.DirectionAttachmentInitialized = true;
            direction.DirectionTargetId = equation.Id;
            program.Commands.Insert(program.Commands.IndexOf(equation), direction);
            return true;
        }
        public static bool AttachEquation(BlockProgram program, ProgramCommand equation,
                                          ProgramCommand direction)
        {
            if (!EquationCommands.RequiresDirection(equation.Kind) ||
                direction.Kind != CommandKind.Direction || !program.Commands.Contains(direction))
                return false;
            var source = GroupFor(program, equation);
            var target = GroupFor(program, direction);
            if (source != null && source.Count != 1 || target.Count != 1)
                return false;
            program.Commands.Remove(equation);
            direction.DirectionAttachmentInitialized = true;
            direction.DirectionTargetId = equation.Id;
            program.Commands.Insert(program.Commands.IndexOf(direction) + 1, equation);
            return true;
        }
        public static bool Unlink(BlockProgram program, ProgramCommand equation)
        {
            var group = GroupFor(program, equation);
            return group != null && group.Count == 2 && program.Commands.Remove(group.Direction);
        }
        public static bool Remove(BlockProgram program, ProgramCommand command)
        {
            var group = GroupFor(program, command);
            if (group == null)
                return false;
            program.Commands.RemoveRange(group.Index, group.Count);
            return true;
        }
        public static bool Move(BlockProgram program, ProgramCommand command, int insertion)
        {
            var groups = Groups(program);
            var group = GroupFor(program, command);
            if (group == null)
                return false;
            if (insertion != program.Commands.Count && !groups.Exists(x => x.Index == insertion))
                return false;
            if (insertion >= group.Index && insertion <= group.Index + group.Count)
                return true;
            program.Commands.RemoveRange(group.Index, group.Count);
            if (insertion > group.Index)
                insertion -= group.Count;
            if (group.Count == 2)
                program.Commands.InsertRange(insertion, new[] { group.Direction, group.Equation });
            else
                program.Commands.Insert(insertion, group.Command);
            return true;
        }
    }
}
