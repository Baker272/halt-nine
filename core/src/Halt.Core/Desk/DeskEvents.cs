#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;

namespace Halt.Core.Desk
{
    /// <summary>Something at the desk that costs Pressure.</summary>
    public abstract class DeskActionEvent : GameEvent
    {
        private protected DeskActionEvent(int pressureSpent, int pressureLeft)
        {
            PressureSpent = pressureSpent;
            PressureLeft = pressureLeft;
        }

        public int PressureSpent { get; }

        public int PressureLeft { get; }
    }

    public sealed class PassengerCalled : DeskActionEvent
    {
        public PassengerCalled(int number, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Number = number;
        }

        /// <summary>1 for the first passenger on this train.</summary>
        public int Number { get; }
    }

    public sealed class BagWeighed : DeskActionEvent
    {
        internal BagWeighed(Fact weight, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Weight = weight;
        }

        public Fact Weight { get; }
    }

    public sealed class BagOpened : DeskActionEvent
    {
        internal BagOpened(IReadOnlyList<Fact> found, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Found = found;
        }

        /// <summary>The things that came into view.</summary>
        public IReadOnlyList<Fact> Found { get; }
    }

    public sealed class XRayTaken : DeskActionEvent
    {
        internal XRayTaken(IReadOnlyList<Fact> shadows, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Shadows = shadows;
        }

        /// <summary>One for each hiding place of the bag, empty or not.</summary>
        public IReadOnlyList<Fact> Shadows { get; }
    }

    public sealed class BagWasCut : DeskActionEvent
    {
        internal BagWasCut(BagCut cut, IReadOnlyList<Fact> found, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Cut = cut;
            Found = found;
        }

        public BagCut Cut { get; }

        /// <summary>The things that came into view.</summary>
        public IReadOnlyList<Fact> Found { get; }
    }

    public sealed class QuestionAnswered : DeskActionEvent
    {
        internal QuestionAnswered(FactRef first, FactRef second, Fact answer, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            First = first;
            Second = second;
            Answer = answer;
        }

        public FactRef First { get; }

        public FactRef Second { get; }

        public Fact Answer { get; }
    }

    /// <summary>The list of citations is different now. Whether they are right stays open until the stamp.</summary>
    public sealed class CitationsChanged : GameEvent
    {
        internal CitationsChanged(IReadOnlyList<Citation> citations)
        {
            Citations = citations;
        }

        public IReadOnlyList<Citation> Citations { get; }
    }

    public sealed class PassengerStamped : GameEvent
    {
        internal PassengerStamped(CaseResult result)
        {
            Result = result;
        }

        public CaseResult Result { get; }
    }

    public sealed class TrainLeft : GameEvent
    {
        internal TrainLeft(IReadOnlyList<CaseResult> unprocessed)
        {
            Unprocessed = unprocessed;
        }

        /// <summary>The passengers nobody stamped, with what was missed.</summary>
        public IReadOnlyList<CaseResult> Unprocessed { get; }
    }
}
