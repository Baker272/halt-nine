#nullable enable
using System;
using System.Globalization;
using System.Numerics;

namespace Halt.Core.Board
{
    /// <summary>
    /// A total on the Board, never below 0. Every sum and product of totals goes through here and
    /// stops at a ceiling, so a bigger number type for Endless only has to be put in here.
    /// </summary>
    public readonly struct Score : IEquatable<Score>, IComparable<Score>
    {
        /// <summary>The highest total there is. Two of them still fit into a long.</summary>
        public const long Ceiling = 1_000_000_000_000_000_000;

        private readonly long _value;

        private Score(long value)
        {
            _value = value;
        }

        public static Score Zero => default;

        /// <summary>The total as a plain number, for drawing and comparing.</summary>
        public long Value => _value;

        public static Score Of(long proof, long weight)
        {
            if (proof < 0 || weight < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(proof), "A score is never negative.");
            }

            return new Score(weight != 0 && proof > Ceiling / weight ? Ceiling : proof * weight);
        }

        /// <summary>Multiplies by a factor in thousandths and rounds down.</summary>
        public Score Times(long thousandths)
        {
            if (thousandths < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(thousandths), "A score is never negative.");
            }

            return new Score((long)BigInteger.Min(Ceiling, (BigInteger)_value * thousandths / 1000));
        }

        public static Score operator +(Score left, Score right) => new Score(Math.Min(left._value + right._value, Ceiling));

        public static bool operator >=(Score left, Score right) => left._value >= right._value;

        public static bool operator <=(Score left, Score right) => left._value <= right._value;

        public static bool operator ==(Score left, Score right) => left.Equals(right);

        public static bool operator !=(Score left, Score right) => !left.Equals(right);

        public int CompareTo(Score other) => _value.CompareTo(other._value);

        public bool Equals(Score other) => _value == other._value;

        public override bool Equals(object? obj) => obj is Score other && Equals(other);

        public override int GetHashCode() => unchecked((int)(_value ^ (_value >> 32)));

        public override string ToString() => _value.ToString(CultureInfo.InvariantCulture);
    }
}
