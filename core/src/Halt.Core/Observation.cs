#nullable enable
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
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
        internal Observation(RunState state, GameRules rules)
        {
            Day = state.Flow.Day;
            Circuit = state.Flow.Circuit;
            Phase = state.Flow.Phase;
            Desk = new DeskView(state, rules);
            Flaps = new FlapsView(state.Flaps);
            Board = new BoardView(state, rules);
        }

        public int Day { get; }

        public int Circuit { get; }

        public Phase Phase { get; }

        public DeskView Desk { get; }

        public FlapsView Flaps { get; }

        public BoardView Board { get; }
    }
}
