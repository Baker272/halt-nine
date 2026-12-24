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
        private RunState(ulong seed, RunOptions options, FlowState flow, DeskState desk, FlapStock flaps, BoardState board)
        {
            Seed = seed;
            Options = options;
            Flow = flow;
            Desk = desk;
            Flaps = flaps;
            Board = board;
        }

        public ulong Seed { get; }

        public RunOptions Options { get; }

        public Rolls Rolls => new Rolls(Seed);

        public FlowState Flow { get; }

        public DeskState Desk { get; }

        public FlapStock Flaps { get; }

        public BoardState Board { get; }

        public static RunState New(ulong seed, RunOptions? options = null) =>
            new RunState(seed, options ?? RunOptions.Default, FlowState.New(), new DeskState(), FlapStock.New(), new BoardState());

        public void Write(StateWriter writer)
        {
            writer.WriteULong(Seed);
            WriteSection(writer, StatePart.Options, RunOptions.LayoutVersion, Options.Write);
            WriteSection(writer, StatePart.Flow, FlowState.LayoutVersion, Flow.Write);
            WriteSection(writer, StatePart.Desk, DeskState.LayoutVersion, Desk.Write);
            WriteSection(writer, StatePart.Flaps, FlapStock.LayoutVersion, Flaps.Write);
            WriteSection(writer, StatePart.Board, BoardState.LayoutVersion, Board.Write);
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

            // Runs from before there were options go on as what they were.
            RunOptions options = sections.ContainsKey(StatePart.Options)
                ? ReadSection(sections, StatePart.Options, RunOptions.LayoutVersion, RunOptions.Read)
                : RunOptions.Default;
            FlowState flow = ReadSection(sections, StatePart.Flow, FlowState.LayoutVersion, FlowState.Read);
            DeskState desk = ReadSection(sections, StatePart.Desk, DeskState.LayoutVersion, DeskState.Read);
            FlapStock flaps = ReadSection(sections, StatePart.Flaps, FlapStock.LayoutVersion, FlapStock.Read);
            BoardState board = ReadSection(sections, StatePart.Board, BoardState.LayoutVersion, part => BoardState.Read(part, flaps));
            if (sections.Count > 0)
            {
                throw new DataFormatException("The state has a part that nothing reads.");
            }

            if ((flow.Phase == Phase.Board) != (board.Stage != BoardStage.Idle))
            {
                throw new DataFormatException("The Board does not fit the phase.");
            }

            return new RunState(seed, options, flow, desk, flaps, board);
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
