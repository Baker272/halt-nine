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
        private RunState(ulong seed, FlowState flow, DeskState desk, FlapStock flaps, BoardState board)
        {
            Seed = seed;
            Flow = flow;
            Desk = desk;
            Flaps = flaps;
            Board = board;
        }

        public ulong Seed { get; }

        public Rolls Rolls => new Rolls(Seed);

        public FlowState Flow { get; }

        public DeskState Desk { get; }

        public FlapStock Flaps { get; }

        public BoardState Board { get; }

        public static RunState New(ulong seed) =>
            new RunState(seed, FlowState.New(), new DeskState(), FlapStock.New(), new BoardState());

        public void Write(StateWriter writer)
        {
            writer.WriteULong(Seed);
            WriteSection(writer, AreaId.Flow, FlowState.LayoutVersion, Flow.Write);
            WriteSection(writer, AreaId.Desk, DeskState.LayoutVersion, Desk.Write);
            WriteSection(writer, AreaId.Board, BoardState.LayoutVersion, WriteBoard);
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

            FlowState flow = ReadSection(sections, AreaId.Flow, FlowState.LayoutVersion, FlowState.Read);
            DeskState desk = ReadSection(sections, AreaId.Desk, DeskState.LayoutVersion, DeskState.Read);
            (FlapStock flaps, BoardState board) = ReadSection(sections, AreaId.Board, BoardState.LayoutVersion, ReadBoard);
            if (sections.Count > 0)
            {
                throw new DataFormatException("The state has a part that nothing reads.");
            }

            if ((flow.Phase == Phase.Board) != (board.Stage != BoardStage.Idle))
            {
                throw new DataFormatException("The Board does not fit the phase.");
            }

            return new RunState(seed, flow, desk, flaps, board);
        }

        private void WriteBoard(StateWriter writer)
        {
            Flaps.Write(writer);
            Board.Write(writer);
        }

        private static (FlapStock Flaps, BoardState Board) ReadBoard(StateReader reader)
        {
            FlapStock flaps = FlapStock.Read(reader);
            return (flaps, BoardState.Read(reader, flaps));
        }

        private static void WriteSection(StateWriter writer, AreaId id, ushort layoutVersion, Action<StateWriter> write)
        {
            var section = new StateWriter();
            section.WriteUShort(layoutVersion);
            write(section);
            writer.WriteUShort((ushort)id);
            writer.WriteBytes(section.ToArray());
        }

        private static T ReadSection<T>(Dictionary<AreaId, byte[]> sections, AreaId id, ushort layoutVersion, Func<StateReader, T> read)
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
