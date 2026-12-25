#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Areas;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;
using Halt.Core.World;

namespace Halt.Core.Debugging
{
    /// <summary>
    /// Shortcuts for testing. They go through the core as commands, so a debug run replays like any other.
    /// This is the one area that changes the state of others. It works only in runs that are marked, and
    /// neither it nor a marked run exists in a build without debug tools.
    /// </summary>
    internal sealed class DebugArea : Area
    {
        private const int StreamsPerPerson = 1000;

        /// <summary>The rarest faults come up about once in twenty people of their type.</summary>
        private const int MostTries = StreamsPerPerson;

        private static readonly Phase[] InOrder = { Phase.Dawn, Phase.Train, Phase.Board, Phase.DayOver, Phase.RunOver };

        public override AreaId Id => AreaId.Debug;

        public override Rejection Check(RunState state, GameRules rules, Command command)
        {
            if (command is StartDebugging)
            {
                return state.IsDebugRun ? Rejection.NothingChanges : Rejection.None;
            }

            if (!state.IsDebugRun)
            {
                return Rejection.NotInThisPhase;
            }

            DeskState desk = state.Desk;
            BoardState board = state.Board;
            bool isTrain = state.Flow.Phase == Phase.Train;
            switch (command)
            {
                case JumpTo jump:
                    return jump.Day >= 1 && jump.Day <= RunLayout.Days && Array.IndexOf(InOrder, jump.Phase) >= 0 ? Rejection.None : Rejection.NotInThisPhase;
                case SetPressure set:
                    return !isTrain && state.Flow.Phase != Phase.Board ? Rejection.NotInThisPhase : set.Pressure < 0 || set.Pressure > SetPressure.Most ? Rejection.NotEnoughPressure : Rejection.None;
                case GiveEvidence give:
                    return !BoardArea.CanFileUnder(give.Suit) ? Rejection.NoSuchSuit
                        : give.Value < 1 || give.Value > GiveEvidence.HighestValue ? Rejection.NoSuchEvidence : Rejection.None;
                case GiveSeal give:
                    return !rules.Seals.Any(seal => seal.Id == give.SealId) || board.Rack.Count >= rules.Board.RackSlots ? Rejection.NotOnOffer
                        : board.Rack.Contains(give.SealId) ? Rejection.NothingChanges : Rejection.None;
                case RemoveSeal remove:
                    return board.Rack.Contains(remove.SealId) ? Rejection.None : Rejection.NotOnOffer;
                case BringPassenger bring:
                    return !isTrain ? Rejection.NotInThisPhase : CanBring(bring) ? Rejection.None : Rejection.UnknownFact;
                case SkipPassenger _:
                    // A train without anybody on it is no train.
                    return !isTrain ? Rejection.NotInThisPhase
                        : desk.Knowledge == null ? Rejection.NobodyAtTheDesk
                        : desk.Train.Count == 1 ? Rejection.NoPassengersLeft : Rejection.None;
                case StampRight _:
                    return !isTrain ? Rejection.NotInThisPhase : desk.Knowledge == null ? Rejection.NobodyAtTheDesk : Rejection.None;
                case FinishTrainRight _:
                    return isTrain ? Rejection.None : Rejection.NotInThisPhase;
                case CloseBoard _:
                    return board.Stage == BoardStage.Idle ? Rejection.NotInThisPhase
                        : board.Stage == BoardStage.Closed ? Rejection.NotAtThisStage : Rejection.None;
                default:
                    throw new ArgumentException("This area does not know the command.", nameof(command));
            }
        }

        public override void Apply(RunState state, GameRules rules, Command command, List<GameEvent> events)
        {
            DeskState desk = state.Desk;
            switch (command)
            {
                case StartDebugging _:
                    state.IsDebugRun = true;
                    break;
                case JumpTo jump:
                    Jump(jump, state, rules, events);
                    break;
                case SetPressure set:
                    desk.Pressure = set.Pressure;
                    break;
                case GiveEvidence give:
                    state.Flaps.Evidence.Add(new Flap(give.Suit, give.Value));
                    break;
                case GiveSeal give:
                    state.Board.Rack.Add(give.SealId);

                    // It must not be on offer a second time.
                    state.Board.Offer.Remove(give.SealId);
                    break;
                case RemoveSeal remove:
                    state.Board.Rack.Remove(remove.SealId);
                    break;
                case BringPassenger bring:
                    desk.Train.Insert(desk.PassengersCalled, Build(bring, state, rules));
                    break;
                case SkipPassenger _:
                    desk.Knowledge = null;
                    desk.PassengersCalled--;
                    desk.Train.RemoveAt(desk.PassengersCalled);
                    break;
                case StampRight _:
                    CaseResult result = CloseRight(desk.Current, state, rules);
                    desk.Knowledge = null;
                    events.Add(new PassengerStamped(result));
                    break;
                case FinishTrainRight _:
                    for (int i = desk.Knowledge == null ? desk.PassengersCalled : desk.PassengersCalled - 1; i < desk.Train.Count; i++)
                    {
                        CloseRight(desk.Train[i], state, rules);
                    }

                    desk.Knowledge = null;
                    desk.PassengersCalled = desk.Train.Count;
                    events.Add(new TrainLeft(Array.Empty<CaseResult>()));
                    FlowArea.FinishPhase(state, rules, events);
                    break;
                case CloseBoard close:
                    BoardState board = state.Board;
                    long total = board.Total.Value;
                    board.Duty = close.DutyMet ? Math.Min(board.Duty, total) : Math.Max(board.Duty, total == long.MaxValue ? total : total + 1);
                    ClearBoard(board);
                    board.Stage = BoardStage.Closed;
                    events.Add(new BoardClosed(board.DutyMet));
                    break;
            }
        }

        /// <summary>Lists nothing. Bots play from this list, and a player never sees these commands.</summary>
        public override void AddLegal(RunState state, GameRules rules, List<Command> legal)
        {
        }

        public override Command ReadCommand(ushort number, StateReader reader)
        {
            switch (number)
            {
                case StartDebugging.StoredNumber:
                    return new StartDebugging();
                case JumpTo.StoredNumber:
                    return new JumpTo(reader.ReadInt(), (Phase)reader.ReadUShort());
                case SetPressure.StoredNumber:
                    return new SetPressure(reader.ReadInt());
                case GiveEvidence.StoredNumber:
                    return new GiveEvidence((Suit)reader.ReadByte(), reader.ReadInt());
                case GiveSeal.StoredNumber:
                    return new GiveSeal(reader.ReadString());
                case RemoveSeal.StoredNumber:
                    return new RemoveSeal(reader.ReadString());
                case BringPassenger.StoredNumber:
                    var type = (PassengerType)reader.ReadByte();
                    byte fault = reader.ReadByte();
                    return new BringPassenger(type, fault == 0 ? (TellKind?)null : (TellKind)fault);
                case SkipPassenger.StoredNumber:
                    return new SkipPassenger();
                case StampRight.StoredNumber:
                    return new StampRight();
                case FinishTrainRight.StoredNumber:
                    return new FinishTrainRight();
                case CloseBoard.StoredNumber:
                    return new CloseBoard(reader.ReadBool());
                default:
                    throw new DataFormatException("Unknown command number " + number + ".");
            }
        }

        /// <summary>The type of passenger that a fault belongs to. Smugglers can have those of the others too.</summary>
        internal static PassengerType TypeWith(TellKind fault) =>
            fault == TellKind.PhotoMismatch || fault >= TellKind.WrongStay ? PassengerType.Liar
            : fault >= TellKind.WeightMismatch ? PassengerType.Smuggler : PassengerType.PaperFault;

        private static bool CanBring(BringPassenger bring) =>
            Enum.IsDefined(typeof(PassengerType), bring.Type) &&
            (bring.Fault == null || (Enum.IsDefined(typeof(TellKind), bring.Fault.Value) && TypeWith(bring.Fault.Value) == bring.Type));

        /// <summary>Starts the day from its Dawn, so that every phase before the wanted one has prepared what it needs.</summary>
        private static void Jump(JumpTo jump, RunState state, GameRules rules, List<GameEvent> events)
        {
            ClearBoard(state.Board);
            state.Board.Stage = BoardStage.Idle;
            state.Flow.Day = jump.Day;
            FlowArea.StartRun(state, rules);
            while (state.Flow.Phase != jump.Phase)
            {
                state.Board.Stage = BoardStage.Idle;
                FlowArea.FinishPhase(state, rules, new List<GameEvent>());
            }

            events.Add(new PhaseStarted(jump.Day, jump.Phase));
        }

        private static void ClearBoard(BoardState board)
        {
            board.ClearCells();
            board.ReflipsUsed = 0;
        }

        private static PersonRecord Build(BringPassenger bring, RunState state, GameRules rules)
        {
            DeskState desk = state.Desk;
            int id = desk.NextPersonId++;
            string name = new NameList(state.Rolls, rules.World.People).Of(id);
            DayTheme theme = ThemeOfDay.Of(state.Flow.Day, state.Rolls, rules.World.Themes) ?? DayTheme.Ordinary;
            DeskCosts costs = DeskArea.CostsNow(state, rules);
            for (int attempt = 0; attempt < MostTries; attempt++)
            {
                RandomStream random = state.Rolls.For(RollPurpose.DebugCase, state.Flow.Day, (id * StreamsPerPerson) + attempt);
                CaseDraft draft = CaseBuilder.Build(bring.Type, name, theme, desk.Context.Rulebook, random, rules);
                if (bring.Fault is { } fault && !draft.Planted.Contains(fault))
                {
                    continue;
                }

                PersonRecord person = draft.ToRecord(id);
                IReadOnlyList<Tell> tells = Detectors.FindTells(Inspection.Of(person, new BagContents(person.Bag, rules), desk.Context.Rulebook, rules));
                if (Fairness.IsFair(bring.Type, tells, desk.Context.Tools, costs) && (bring.Fault == null || tells.Any(tell => tell.Kind == bring.Fault)))
                {
                    desk.RememberTells(id, tells);
                    return person;
                }
            }

            throw new InvalidOperationException("Nobody with " + bring.Fault + " came up in " + MostTries + " tries.");
        }

        private static CaseResult CloseRight(PersonRecord person, RunState state, GameRules rules)
        {
            IReadOnlyList<Tell> tells = state.Desk.TellsOf(person, rules);
            Verdict right = Judge.RightVerdict(tells, state.Desk.Context.Rulebook);
            return DeskArea.CloseCase(state, rules, person, right, ClaimsFor(tells));
        }

        /// <summary>As many claims as a player may make, each for another thing. Hidden goods first, because they pay best.</summary>
        private static List<Citation> ClaimsFor(IReadOnlyList<Tell> tells)
        {
            var claims = new List<Citation>();
            foreach (Tell tell in tells.OrderBy(tell => tell.Kind == TellKind.ForbiddenGoods ? 0 : tell.WasHidden ? 1 : 2))
            {
                if (claims.Count < Cite.MostForOneCase && !claims.Any(claim => tell.IsProvenBy(claim.First, claim.Second)) && ClaimFor(tell) is { } next)
                {
                    claims.Add(next);
                }
            }

            return claims;
        }

        private static Citation? ClaimFor(Tell tell)
        {
            if (tell.IsProvenBy(tell.Fact.Ref, null))
            {
                return new Citation(tell.Fact.Ref, null);
            }

            foreach (Fact other in tell.Against)
            {
                if (tell.IsProvenBy(tell.Fact.Ref, other.Ref))
                {
                    return new Citation(tell.Fact.Ref, other.Ref);
                }
            }

            return null;
        }
    }
}
#endif
