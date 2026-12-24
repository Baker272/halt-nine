#nullable enable
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;

namespace Halt.Core.State
{
    /// <summary>The complete state of a run. Views may read it. Only <see cref="Simulation"/> changes it.</summary>
    public sealed class RunState
    {
        private RunState(ulong seed, int day, RandomStreams random, TrainState train)
        {
            Seed = seed;
            Day = day;
            Random = random;
            Train = train;
        }

        public ulong Seed { get; }

        /// <summary>From 1 to <see cref="RunLayout.Days"/>.</summary>
        public int Day { get; }

        public int Circuit => RunLayout.CircuitOfDay(Day);

        public TrainState Train { get; }

        // Not public, so a view cannot draw from a stream and change the run.
        internal RandomStreams Random { get; }

        internal static RunState New(ulong seed, GameRules rules)
        {
            const int firstDay = 1;
            RandomStreams random = RandomStreams.FromSeed(seed);
            return new RunState(seed, firstDay, random, TrainRules.Arrive(firstDay, rules.Desk, random));
        }

        internal void Write(StateWriter writer)
        {
            writer.WriteULong(Seed);
            writer.WriteInt(Day);
            Random.Write(writer);
            Train.Write(writer);
        }

        internal static RunState Read(StateReader reader)
        {
            ulong seed = reader.ReadULong();
            int day = reader.ReadInt();
            if (day < 1 || day > RunLayout.Days)
            {
                throw new DataFormatException("The day is outside the run.");
            }

            RandomStreams random = RandomStreams.Read(reader);
            return new RunState(seed, day, random, TrainState.Read(reader));
        }
    }
}
