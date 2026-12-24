#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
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
            WriteSection(writer, AreaId.Flow, Flow.Write);
            WriteSection(writer, AreaId.Desk, Desk.Write);
            WriteSection(writer, AreaId.Board, Flaps.Write);
        }

        public static RunState Read(StateReader reader)
        {
            ulong seed = reader.ReadULong();
            var sections = new Dictionary<AreaId, byte[]>();
            while (reader.Remaining > 0)
            {
                var id = (AreaId)reader.ReadUShort();
                if (!sections.TryAdd(id, reader.ReadBytes()))
                {
                    throw new DataFormatException("A part of the state is there twice.");
                }
            }

            var state = new RunState(
                seed,
                ReadSection(sections, AreaId.Flow, FlowState.Read),
                ReadSection(sections, AreaId.Desk, DeskState.Read),
                ReadSection(sections, AreaId.Board, FlapStock.Read));
            if (sections.Count > 0)
            {
                throw new DataFormatException("The state has a part that nothing reads.");
            }

            return state;
        }

        private static void WriteSection(StateWriter writer, AreaId id, Action<StateWriter> write)
        {
            var section = new StateWriter();
            write(section);
            writer.WriteUShort((ushort)id);
            writer.WriteBytes(section.ToArray());
        }

        private static T ReadSection<T>(Dictionary<AreaId, byte[]> sections, AreaId id, Func<StateReader, T> read)
        {
            if (!sections.Remove(id, out byte[]? bytes))
            {
                throw new DataFormatException("The state is missing part " + (ushort)id + ".");
            }

            var reader = new StateReader(bytes);
            T result = read(reader);
            reader.ExpectEnd();
            return result;
        }
    }
}
