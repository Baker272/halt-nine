#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Randomness
{
    /// <summary>
    /// The separate random streams of a run. Drawing from one never changes another, so
    /// rerolling the shop cannot change tomorrow's passengers.
    /// </summary>
    public sealed class RandomStreams
    {
        // These numbers are part of the save format. Never reuse or renumber one.
        private const ulong CasesId = 1;
        private const ulong BoardId = 2;
        private const ulong ShopId = 3;
        private const ulong EventsId = 4;
        private const ulong NamesId = 5;

        private RandomStreams(RandomStream cases, RandomStream board, RandomStream shop, RandomStream events, RandomStream names)
        {
            Cases = cases;
            Board = board;
            Shop = shop;
            Events = events;
            Names = names;
        }

        public RandomStream Cases { get; }

        public RandomStream Board { get; }

        public RandomStream Shop { get; }

        public RandomStream Events { get; }

        public RandomStream Names { get; }

        public static RandomStreams FromSeed(ulong seed) => new RandomStreams(
            Start(seed, CasesId),
            Start(seed, BoardId),
            Start(seed, ShopId),
            Start(seed, EventsId),
            Start(seed, NamesId));

        // PCG32 streams that share a starting state are related to each other, so each gets its own.
        private static RandomStream Start(ulong seed, ulong id)
        {
            unchecked
            {
                ulong mixed = seed + (id * 0x9E3779B97F4A7C15UL);
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return RandomStream.Create(mixed ^ (mixed >> 31), id);
            }
        }

        internal void Write(StateWriter writer)
        {
            Cases.Write(writer);
            Board.Write(writer);
            Shop.Write(writer);
            Events.Write(writer);
            Names.Write(writer);
        }

        internal static RandomStreams Read(StateReader reader) => new RandomStreams(
            RandomStream.Read(reader, CasesId),
            RandomStream.Read(reader, BoardId),
            RandomStream.Read(reader, ShopId),
            RandomStream.Read(reader, EventsId),
            RandomStream.Read(reader, NamesId));
    }
}
