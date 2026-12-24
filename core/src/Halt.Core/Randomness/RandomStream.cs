#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Randomness
{
    /// <summary>
    /// A PCG32 generator (XSH-RR 64/32). Integer only, so it gives the same numbers on every platform.
    /// </summary>
    public sealed class RandomStream
    {
        private const ulong Multiplier = 6364136223846793005UL;

        private readonly ulong _increment;
        private ulong _state;

        private RandomStream(ulong state, ulong increment)
        {
            _state = state;
            _increment = increment;
        }

        public static RandomStream Create(ulong seed, ulong sequence)
        {
            unchecked
            {
                var stream = new RandomStream(0UL, (sequence << 1) | 1UL);
                stream.NextUInt();
                stream._state += seed;
                stream.NextUInt();
                return stream;
            }
        }

        public uint NextUInt()
        {
            unchecked
            {
                ulong old = _state;
                _state = old * Multiplier + _increment;
                uint shifted = (uint)(((old >> 18) ^ old) >> 27);
                int rotation = (int)(old >> 59);
                return (shifted >> rotation) | (shifted << (-rotation & 31));
            }
        }

        public ulong NextULong()
        {
            ulong high = NextUInt();
            ulong low = NextUInt();
            return (high << 32) | low;
        }

        /// <summary>A whole number from <paramref name="minInclusive"/> up to but not including <paramref name="maxExclusive"/>.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "The range is empty.");
            }

            unchecked
            {
                uint span = (uint)(maxExclusive - minInclusive);

                // Reject the uneven tail so that every value is equally likely.
                uint threshold = (0u - span) % span;
                uint roll;
                do
                {
                    roll = NextUInt();
                }
                while (roll < threshold);

                return (int)(minInclusive + (long)(roll % span));
            }
        }

        internal void Write(StateWriter writer) => writer.WriteULong(_state);

        internal static RandomStream Read(StateReader reader, ulong sequence) =>
            new RandomStream(reader.ReadULong(), (sequence << 1) | 1UL);
    }
}
