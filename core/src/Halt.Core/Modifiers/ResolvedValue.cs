#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Halt.Core.Modifiers
{
    /// <summary>A number with every step that led to it, so the game can always show the maths.</summary>
    public sealed class ResolvedValue
    {
        /// <summary>The source of the last step when the allowed range cut the number off.</summary>
        public const string RangeSourceId = "rule.range";

        // Far above any number in the game and far below what a long can hold.
        private const long Ceiling = 1_000_000_000_000_000_000;

        // Adding comes first, then multiplying, then limits. Within a kind, the order given counts.
        private static readonly ModifierKind[] Order =
        {
            ModifierKind.Add, ModifierKind.Multiply, ModifierKind.AtLeast, ModifierKind.AtMost,
        };

        private ResolvedValue(long start, long value, IReadOnlyList<Step> steps)
        {
            Start = start;
            Value = value;
            Steps = steps;
        }

        public long Start { get; }

        public long Value { get; }

        public IReadOnlyList<Step> Steps { get; }

        /// <summary>Never fails, however large the effects are.</summary>
        public static ResolvedValue Of(long start, IReadOnlyList<Modifier> modifiers, long lowest, long highest)
        {
            long value = Limit(start, -Ceiling, Ceiling);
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

            long inRange = Limit(value, lowest, highest);
            if (inRange != value)
            {
                var range = new Modifier(RangeSourceId, inRange < value ? ModifierKind.AtMost : ModifierKind.AtLeast, inRange);
                steps.Add(new Step(range, inRange));
            }

            return new ResolvedValue(start, inRange, steps.AsReadOnly());
        }

        private static long Apply(long value, Modifier modifier)
        {
            switch (modifier.Kind)
            {
                case ModifierKind.Add:
                    return Limit(value + Limit(modifier.Amount, -Ceiling, Ceiling), -Ceiling, Ceiling);
                case ModifierKind.Multiply:
                    return MultiplyThousandths(value, modifier.Amount);
                case ModifierKind.AtLeast:
                    return Math.Max(value, modifier.Amount);
                default:
                    return Math.Min(value, modifier.Amount);
            }
        }

        /// <summary>value x amount / 1000, always rounded down, and cut off at the ceiling.</summary>
        private static long MultiplyThousandths(long value, long amount)
        {
            // BigInteger keeps the middle result exact. It only matters for absurd numbers.
            BigInteger product = (BigInteger)value * amount;
            BigInteger result = BigInteger.DivRem(product, 1000, out BigInteger rest);
            if (rest.Sign < 0)
            {
                result -= 1;
            }

            return (long)BigInteger.Max(-Ceiling, BigInteger.Min(Ceiling, result));
        }

        private static long Limit(long value, long lowest, long highest) => Math.Max(lowest, Math.Min(highest, value));

        public readonly struct Step
        {
            internal Step(Modifier modifier, long after)
            {
                Modifier = modifier;
                After = after;
            }

            public Modifier Modifier { get; }

            public long After { get; }
        }
    }
}
