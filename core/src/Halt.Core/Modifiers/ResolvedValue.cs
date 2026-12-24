#nullable enable
using System;
using System.Collections.Generic;

namespace Halt.Core.Modifiers
{
    /// <summary>A number with every step that led to it, so the game can always show the maths.</summary>
    public sealed class ResolvedValue
    {
        // Adding comes first, then multiplying, then limits. Within a kind, the order given counts.
        private static readonly ModifierKind[] Order =
        {
            ModifierKind.Add, ModifierKind.Multiply, ModifierKind.AtLeast, ModifierKind.AtMost,
        };

        private ResolvedValue(int start, int value, IReadOnlyList<Step> steps)
        {
            Start = start;
            Value = value;
            Steps = steps;
        }

        public int Start { get; }

        public int Value { get; }

        public IReadOnlyList<Step> Steps { get; }

        public static ResolvedValue Of(int start, IReadOnlyList<Modifier> modifiers)
        {
            int value = start;
            var steps = new List<Step>();
            foreach (ModifierKind kind in Order)
            {
                foreach (Modifier modifier in modifiers)
                {
                    if (modifier.Kind == kind)
                    {
                        value = Apply(value, modifier);
                        steps.Add(new Step(modifier, value));
                    }
                }
            }

            return new ResolvedValue(start, value, steps.AsReadOnly());
        }

        private static int Apply(int value, Modifier modifier)
        {
            switch (modifier.Kind)
            {
                case ModifierKind.Add:
                    return checked(value + modifier.Amount);
                case ModifierKind.Multiply:
                    return checked((int)FloorDivide((long)value * modifier.Amount, 1000));
                case ModifierKind.AtLeast:
                    return Math.Max(value, modifier.Amount);
                default:
                    return Math.Min(value, modifier.Amount);
            }
        }

        // Whole-number division rounds toward zero. Rules always round down.
        private static long FloorDivide(long value, long by)
        {
            long result = value / by;
            return value % by < 0 ? result - 1 : result;
        }

        public readonly struct Step
        {
            internal Step(Modifier modifier, int after)
            {
                Modifier = modifier;
                After = after;
            }

            public Modifier Modifier { get; }

            public int After { get; }
        }
    }
}
