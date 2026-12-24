#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Serialization;

namespace Halt.Core.State
{
    /// <summary>
    /// The complete state of a run, one part per area. It holds the truth, so it stays internal.
    /// Everything outside the rules reads an <see cref="Observation"/>.
    /// </summary>
    internal sealed class RunState
    {
        private RunState(ulong seed, FlowState flow, DeskState desk, FlapStock flaps)
        {
            Seed = seed;
            Flow = flow;
            Desk = desk;
            Flaps = flaps;
        }

        public ulong Seed { get; }

        public Rolls Rolls => new Rolls(Seed);

        public FlowState Flow { get; }

        public DeskState Desk { get; }

        public FlapStock Flaps { get; }

        public static RunState New(ulong seed) =>
            new RunState(seed, FlowState.New(), new DeskState(), FlapStock.New());

        public void Write(StateWriter writer)
        {
            writer.WriteULong(Seed);
            WriteSection(writer, StatePart.Flow, FlowState.LayoutVersion, Flow.Write);
            WriteSection(writer, StatePart.Desk, DeskState.LayoutVersion, Desk.Write);
            WriteSection(writer, StatePart.Flaps, FlapStock.LayoutVersion, Flaps.Write);
        }

        public static RunState Read(StateReader reader)
        {
            ulong seed = reader.ReadULong();
            var sections = new Dictionary<StatePart, byte[]>();
            while (reader.Remaining > 0)
            {
                var id = (StatePart)reader.ReadUShort();
                if (!sections.TryAdd(id, reader.ReadBytes()))
                {
                    throw new DataFormatException("A part of the state is there twice.");
                }
            }

            var state = new RunState(
                seed,
                ReadSection(sections, StatePart.Flow, FlowState.LayoutVersion, FlowState.Read),
                ReadSection(sections, StatePart.Desk, DeskState.LayoutVersion, DeskState.Read),
                ReadSection(sections, StatePart.Flaps, FlapStock.LayoutVersion, FlapStock.Read));
            if (sections.Count > 0)
            {
                throw new DataFormatException("The state has a part that nothing reads.");
            }

            return state;
        }

        private static void WriteSection(StateWriter writer, StatePart id, ushort layoutVersion, Action<StateWriter> write)
        {
            var section = new StateWriter();
            section.WriteUShort(layoutVersion);
            write(section);
            writer.WriteUShort((ushort)id);
            writer.WriteBytes(section.ToArray());
        }

        private static T ReadSection<T>(Dictionary<StatePart, byte[]> sections, StatePart id, ushort layoutVersion, Func<StateReader, T> read)
        {
            if (!sections.Remove(id, out byte[]? bytes))
            {
                throw new DataFormatException("The state is missing part " + (ushort)id + ".");
            }

            var reader = new StateReader(bytes);
            if (reader.ReadUShort() != layoutVersion)
            {
                throw new DataFormatException("Another build wrote part " + (ushort)id + " of the state.");
            }

            T result = read(reader);
            reader.ExpectEnd();
            return result;
        }
    }
}
