#nullable enable
using System.Globalization;

namespace Halt.Bots.Solver
{
    /// <summary>A case that breaks a point of the Fairness Contract (Master 5.5), or that the game and the solver see differently.</summary>
    public sealed class Disagreement
    {
        internal Disagreement(ulong seed, int day, int personId, int point, string what)
        {
            Seed = seed;
            Day = day;
            PersonId = personId;
            Point = point;
            What = what;
        }

        public ulong Seed { get; }

        public int Day { get; }

        public int PersonId { get; }

        /// <summary>The point of the contract, from 1 to 7.</summary>
        public int Point { get; }

        public string What { get; }

        public override string ToString() => string.Format(
            CultureInfo.InvariantCulture, "Seed {0}, day {1}, person {2}, point {3}: {4}", Seed, Day, PersonId, Point, What);
    }
}
