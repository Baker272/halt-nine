#nullable enable
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core
{
    /// <summary>
    /// Everything the player may know right now, and nothing else. The screen, the terminal and the
    /// bots all read this. A screen can always be drawn from it alone; events only animate the change.
    /// </summary>
    public sealed class Observation
    {
        private const int Voices = 1024;

        internal Observation(RunState state, GameRules rules)
        {
            Voice = state.Rolls.For(RollPurpose.Voice, 0, 0).Range(0, Voices);
            Options = state.Options;
            Day = state.Flow.Day;
            Circuit = state.Flow.Circuit;
            Phase = state.Flow.Phase;
            Desk = new DeskView(state, rules);
            Flaps = new FlapsView(state.Flaps);
            Board = new BoardView(state, rules);
            DayEnd = Phase == Phase.DayOver || Phase == Phase.RunOver ? new DayEndView(state, rules) : null;
        }

        /// <summary>
        /// From 0 to 1023, and the same for the whole run. It only decides who talks in which manner.
        /// It has a roll of its own, so it says nothing about the cases.
        /// </summary>
        public int Voice { get; }

        /// <summary>What the run was told when it started.</summary>
        public RunOptions Options { get; }

        public int Day { get; }

        public int Circuit { get; }

        public Phase Phase { get; }

        public DeskView Desk { get; }

        public FlapsView Flaps { get; }

        public BoardView Board { get; }

        /// <summary>What mattered today. Null until the Board is done.</summary>
        public DayEndView? DayEnd { get; }
    }
}
