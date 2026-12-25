#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Voxels;

namespace Halt.Core.Desk
{
    /// <summary>The train stands at the platform and the conductor hands over the tally.</summary>
    public sealed class TrainArrived : GameEvent
    {
        internal TrainArrived(TallyView tally)
        {
            Tally = tally;
        }

        public TallyView Tally { get; }
    }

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
        public PassengerCalled(int number, bool wasCounted, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Number = number;
            WasCounted = wasCounted;
        }

        /// <summary>1 for the first passenger on this train.</summary>
        public int Number { get; }

        /// <summary>False for the one who got on after the conductor's count.</summary>
        public bool WasCounted { get; }
    }

    public sealed class BagWeighed : DeskActionEvent
    {
        internal BagWeighed(IReadOnlyList<Fact> shown, IReadOnlyList<Fact> expected, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Shown = shown;
            Expected = expected;
        }

        /// <summary>The weight, the lean to the side and the lean to the back.</summary>
        public IReadOnlyList<Fact> Shown { get; }

        /// <summary>The lean to expect from what lies open in the bag. Empty while the bag is closed.</summary>
        public IReadOnlyList<Fact> Expected { get; }
    }

    public sealed class BagOpened : DeskActionEvent
    {
        internal BagOpened(IReadOnlyList<Fact> found, IReadOnlyList<Fact> expected, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Found = found;
            Expected = expected;
        }

        /// <summary>The things that came into view.</summary>
        public IReadOnlyList<Fact> Found { get; }

        /// <summary>The lean the scale should show for them. Empty until the bag was weighed.</summary>
        public IReadOnlyList<Fact> Expected { get; }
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
        private readonly BagOnDesk _bag;
        private readonly IReadOnlyList<BagCut> _cuts;
        private readonly bool _isOpen;

        internal BagWasCut(BagCut cut, BagOnDesk bag, Knowledge knowledge, IReadOnlyList<Fact> found, int pressureSpent, int pressureLeft)
            : base(pressureSpent, pressureLeft)
        {
            Cut = cut;
            _bag = bag;
            _cuts = knowledge.Cuts.ToArray();
            _isOpen = knowledge.IsBagOpen;
            Found = found;
        }

        public BagCut Cut { get; }

        /// <summary>The real voxels that came out, in a volume as big as the box of the cut.</summary>
        public VoxelVolume Pieces => _bag.PiecesOf(_cuts, _cuts.Count - 1);

        /// <summary>The box in which <see cref="BagView.Closed"/> looks different now. Mesh only this again.</summary>
        public VoxelBox ChangedInClosed => _bag.ChangedByNewest(open: false, _cuts);

        /// <summary>The box in which <see cref="BagView.Opened"/> looks different now. Null until the bag was opened.</summary>
        public VoxelBox? ChangedInOpened => _isOpen ? _bag.ChangedByNewest(open: true, _cuts) : (VoxelBox?)null;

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
