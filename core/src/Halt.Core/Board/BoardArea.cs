#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Commands;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Modifiers;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Board
{
    /// <summary>The pulls against the Duty.</summary>
    internal sealed class BoardArea : Area
    {
        /// <summary>Keeps the re-flips of one pull apart from those of the next. No pull has this many.</summary>
        private const int ReflipRollsPerPull = 1000;

        public override AreaId Id => AreaId.Board;

        public static long DutyToday(RunState state, GameRules rules) =>
            Queries.Resolve(new Query(QueryKind.Duty), rules.Board.DutyOnDay(state.Flow.Day), state, rules).Value;

        public static int PullsAllowed(RunState state, GameRules rules) =>
            (int)Queries.Resolve(new Query(QueryKind.PullsPerTrain), rules.Board.PullsPerTrain, state, rules).Value;

        /// <summary>The free ones of each pull, with those from seals.</summary>
        public static int FreeReflips(RunState state, GameRules rules) =>
            (int)Queries.Resolve(new Query(QueryKind.ReflipsPerPull), rules.Board.FreeReflipsOn(state.Flow.Day, state.Options.IsFirstRun), state, rules).Value;

        /// <summary>The next re-flips of this pull that cost nothing. They are always used first.</summary>
        public static int FreeReflipsLeft(RunState state, GameRules rules) =>
            Math.Max(0, FreeReflips(state, rules) - state.Board.ReflipsUsed);

        /// <summary>How many re-flips the Pressure that the desk left over still pays for.</summary>
        public static int ReflipsToBuy(RunState state, GameRules rules) =>
            rules.Board.ReflipPrice == 0 ? 0 : state.Desk.Pressure / rules.Board.ReflipPrice;

        /// <summary>The pins of this pull, with those that Exhibits add.</summary>
        public static int PinsAllowed(RunState state, GameRules rules)
        {
            int always = PinsWithoutExhibits(state, rules);
            return always + Math.Min(rules.Board.MostExhibitPins, Exhibit.LeftAfter(state.Desk.Results, state.Board.Results, always));
        }

        /// <summary>The Exhibits that neither a scored pull nor the pins on the Board use.</summary>
        public static int ExhibitsLeft(RunState state, GameRules rules)
        {
            if (rules.Board.MostExhibitPins == 0)
            {
                return 0;
            }

            int always = PinsWithoutExhibits(state, rules);
            return Exhibit.LeftAfter(state.Desk.Results, state.Board.Results, always) - Math.Max(0, state.Board.PinsUsed - always);
        }

        public static bool CanFileUnder(Suit suit) => suit >= Suit.Paper && suit <= Suit.Coin;

        /// <exception cref="InvalidOperationException">An id is unknown. <see cref="CheckLoaded"/> keeps that out.</exception>
        public static IReadOnlyList<SealDefinition> SealsWith(IReadOnlyList<string> ids, GameRules rules)
        {
            var seals = new SealDefinition[ids.Count];
            for (int i = 0; i < seals.Length; i++)
            {
                seals[i] = FindSeal(ids[i], rules) ?? throw new InvalidOperationException("There is no seal " + ids[i] + ".");
            }

            return seals;
        }

        public override void CheckLoaded(RunState state, GameRules rules)
        {
            foreach (List<string> ids in new[] { state.Board.Rack, state.Board.Offer })
            {
                foreach (string id in ids)
                {
                    if (FindSeal(id, rules) == null)
                    {
                        throw new DataFormatException("The seal " + id + " no longer exists.");
                    }
                }
            }
        }

        public override void PhaseStarted(Phase phase, RunState state, GameRules rules, List<GameEvent> events)
        {
            switch (phase)
            {
                case Phase.Dawn:
                    state.Board.Results.Clear();
                    state.Board.Duty = 0;
                    OfferSeals(state, rules);
                    break;
                case Phase.Train:
                    state.Board.Offer.Clear();
                    break;
                case Phase.Board:
                    state.Board.Duty = DutyToday(state, rules);
                    state.Board.Stage = BoardStage.Pinning;
                    events.Add(new BoardOpened(state.Board.Duty));
                    break;
            }
        }

        public override Rejection Check(RunState state, GameRules rules, Command command)
        {
            BoardState board = state.Board;
            if (command is TakeSeal take)
            {
                return state.Flow.Phase != Phase.Dawn ? Rejection.NotInThisPhase
                    : take.Index < 0 || take.Index >= board.Offer.Count ? Rejection.NotOnOffer : Rejection.None;
            }

            if (board.Stage == BoardStage.Idle)
            {
                return Rejection.NotInThisPhase;
            }

            if (board.Stage != StageFor(command))
            {
                return Rejection.NotAtThisStage;
            }

            switch (command)
            {
                case Pin pin:
                    return CheckPin(state, rules, pin);
                case Unpin unpin:
                    return !BoardGrid.IsCell(unpin.Cell) ? Rejection.NoSuchCell
                        : board.Cells[unpin.Cell].IsEmpty ? Rejection.CellIsEmpty : Rejection.None;
                case SetLock setLock:
                    return CheckLock(state, rules, setLock);
                case Reflip _:
                    return !HasReflip(state, rules) ? WhyNoReflip(rules)
                        : !Array.Exists(board.Cells, cell => !cell.StaysPut && !cell.IsEmpty) ? Rejection.NothingToFlip : Rejection.None;
                case FileIntoPool file:
                    return IsEvidence(state, file.EvidenceIndex) ? Rejection.None : Rejection.NoSuchEvidence;
                default:
                    return Rejection.None;
            }
        }

        public override void Apply(RunState state, GameRules rules, Command command, List<GameEvent> events)
        {
            BoardState board = state.Board;
            switch (command)
            {
                case Pin pin:
                    board.Cells[pin.Cell] = BoardCell.Pinned(pin.EvidenceIndex, pin.Suit);
                    events.Add(new EvidencePinned(pin.Cell, board.Cells[pin.Cell].Show(state.Flaps, rules.Board).Flap!.Value));
                    break;
                case Unpin unpin:
                    board.Cells[unpin.Cell] = BoardCell.Empty;
                    events.Add(new EvidenceUnpinned(unpin.Cell));
                    break;
                case PullLever _:
                    board.Stage = BoardStage.Flipping;
                    board.ReflipsUsed = 0;
                    Flip(state, rules, events);
                    break;
                case SetLock setLock:
                    board.Cells[setLock.Cell] = board.Cells[setLock.Cell].WithLock(setLock.Locked);
                    events.Add(new LockChanged(setLock.Cell, setLock.Locked));
                    break;
                case Reflip _:
                    int price = FreeReflipsLeft(state, rules) > 0 ? 0 : rules.Board.ReflipPrice;
                    state.Desk.Pressure -= price;
                    board.ReflipsUsed++;
                    Flip(state, rules, events, price);
                    break;
                case ScoreBoard _:
                    ScorePull(state, rules, events);
                    break;
                case FileIntoPool file:
                    Flap flap = state.Flaps.Evidence[file.EvidenceIndex];
                    state.Flaps.Evidence.RemoveAt(file.EvidenceIndex);
                    state.Flaps.Pool.Add(flap);
                    events.Add(new EvidenceFiled(flap));
                    Leave(state, rules, events);
                    break;
                case LeaveBoard _:
                    Leave(state, rules, events);
                    break;
                case TakeSeal take:
                    string sealId = board.Offer[take.Index];
                    board.Rack.Add(sealId);
                    board.Offer.Clear();
                    events.Add(new SealTaken(sealId));
                    break;
            }
        }

        /// <summary>Lists each Evidence flap once, under its true suit in the first free cell. Any other free cell and suit is allowed too.</summary>
        public override void AddLegal(RunState state, GameRules rules, List<Command> legal)
        {
            var candidates = new List<Command> { new PullLever(), new Reflip(), new ScoreBoard(), new LeaveBoard() };
            for (int i = 0; i < state.Board.Offer.Count; i++)
            {
                candidates.Add(new TakeSeal(i));
            }

            int firstFree = Array.FindIndex(state.Board.Cells, cell => cell.IsEmpty);
            for (int i = 0; i < state.Flaps.Evidence.Count; i++)
            {
                candidates.Add(new Pin(i, firstFree, state.Flaps.Evidence[i].Suit));
                candidates.Add(new FileIntoPool(i));
            }

            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                candidates.Add(new Unpin(cell));
                candidates.Add(new SetLock(cell, !state.Board.Cells[cell].IsLocked));
            }

            foreach (Command command in candidates)
            {
                if (Check(state, rules, command) == Rejection.None)
                {
                    legal.Add(command);
                }
            }
        }

        public override Command ReadCommand(ushort number, StateReader reader) => number switch
        {
            Pin.StoredNumber => new Pin(reader.ReadInt(), reader.ReadInt(), (Suit)reader.ReadByte()),
            Unpin.StoredNumber => new Unpin(reader.ReadInt()),
            PullLever.StoredNumber => new PullLever(),
            SetLock.StoredNumber => new SetLock(reader.ReadInt(), reader.ReadBool()),
            Reflip.StoredNumber => new Reflip(),
            ScoreBoard.StoredNumber => new ScoreBoard(),
            FileIntoPool.StoredNumber => new FileIntoPool(reader.ReadInt()),
            LeaveBoard.StoredNumber => new LeaveBoard(),
            TakeSeal.StoredNumber => new TakeSeal(reader.ReadInt()),
            _ => throw new DataFormatException("Unknown command number " + number + "."),
        };

        private static SealDefinition? FindSeal(string id, GameRules rules)
        {
            foreach (SealDefinition seal in rules.Seals)
            {
                if (seal.Id == id)
                {
                    return seal;
                }
            }

            return null;
        }

        /// <summary>
        /// Picks from the seals the player does not have, so that no two ask for the same suit, row or
        /// pattern while there are others to pick. A full rack gets no offer.
        /// </summary>
        private static void OfferSeals(RunState state, GameRules rules)
        {
            BoardState board = state.Board;
            board.Offer.Clear();
            if (board.Rack.Count >= rules.Board.RackSlots)
            {
                return;
            }

            var missing = new List<SealDefinition>();
            foreach (SealDefinition seal in rules.Seals)
            {
                if (!board.Rack.Contains(seal.Id))
                {
                    missing.Add(seal);
                }
            }

            RandomStream luck = state.Rolls.For(RollPurpose.SealOffer, state.Flow.Day, 0);
            var offered = new List<SealDefinition>();
            while (missing.Count > 0 && offered.Count < rules.Board.SealsOffered)
            {
                List<SealDefinition> others = missing.FindAll(seal => !offered.Exists(seal.Overlaps));
                List<SealDefinition> choice = others.Count > 0 ? others : missing;
                SealDefinition pick = choice[luck.Range(0, choice.Count)];
                offered.Add(pick);
                missing.Remove(pick);
                board.Offer.Add(pick.Id);
            }
        }

        private static BoardStage StageFor(Command command)
        {
            switch (command)
            {
                case Pin _:
                case Unpin _:
                case PullLever _:
                    return BoardStage.Pinning;
                case SetLock _:
                case Reflip _:
                case ScoreBoard _:
                    return BoardStage.Flipping;
                case FileIntoPool _:
                case LeaveBoard _:
                    return BoardStage.Closed;
                default:
                    throw new ArgumentException("This area does not know the command.", nameof(command));
            }
        }

        private static Rejection CheckPin(RunState state, GameRules rules, Pin pin)
        {
            BoardState board = state.Board;
            if (!IsEvidence(state, pin.EvidenceIndex))
            {
                return Rejection.NoSuchEvidence;
            }

            if (!BoardGrid.IsCell(pin.Cell))
            {
                return Rejection.NoSuchCell;
            }

            if (!CanFileUnder(pin.Suit))
            {
                return Rejection.NoSuchSuit;
            }

            if (board.IsPinned(pin.EvidenceIndex))
            {
                return Rejection.AlreadyPinned;
            }

            if (!board.Cells[pin.Cell].IsEmpty)
            {
                return Rejection.CellIsTaken;
            }

            return board.PinsUsed < PinsAllowed(state, rules) ? Rejection.None : Rejection.NoPinsLeft;
        }

        private static Rejection CheckLock(RunState state, GameRules rules, SetLock setLock)
        {
            if (!BoardGrid.IsCell(setLock.Cell))
            {
                return Rejection.NoSuchCell;
            }

            BoardCell cell = state.Board.Cells[setLock.Cell];
            if (cell.IsEmpty)
            {
                return Rejection.CellIsEmpty;
            }

            if (cell.EvidenceIndex.HasValue)
            {
                return Rejection.AlreadyPinned;
            }

            if (cell.IsLocked == setLock.Locked)
            {
                return Rejection.NothingChanges;
            }

            return HasReflip(state, rules) ? Rejection.None : WhyNoReflip(rules);
        }

        private static bool IsEvidence(RunState state, int index) => index >= 0 && index < state.Flaps.Evidence.Count;

        private static bool HasReflip(RunState state, GameRules rules) =>
            FreeReflipsLeft(state, rules) > 0 || ReflipsToBuy(state, rules) > 0;

        private static Rejection WhyNoReflip(GameRules rules) =>
            rules.Board.ReflipPrice == 0 ? Rejection.NoReflipsLeft : Rejection.NotEnoughPressure;

        internal static int PinsWithoutExhibits(RunState state, GameRules rules) =>
            (int)Queries.Resolve(new Query(QueryKind.PinsPerPull), rules.Board.PinsPerPull, state, rules).Value;

        private static List<int> FlippingCells(BoardState board)
        {
            var cells = new List<int>();
            for (int cell = 0; cell < board.Cells.Length; cell++)
            {
                if (!board.Cells[cell].StaysPut)
                {
                    cells.Add(cell);
                }
            }

            return cells;
        }

        /// <summary>
        /// Puts the flipping flaps back, shuffles everything that is not held by a lock and deals
        /// again. When the pool runs short, the last cells stay empty until the next flip.
        /// </summary>
        private static void Flip(RunState state, GameRules rules, List<GameEvent> events, int price = 0)
        {
            BoardState board = state.Board;
            List<int> cells = FlippingCells(board);
            var held = new HashSet<int>();
            foreach (BoardCell cell in board.Cells)
            {
                if (cell.IsLocked && cell.PoolIndex is { } index)
                {
                    held.Add(index);
                }
            }

            var available = new List<int>();
            for (int i = 0; i < state.Flaps.Pool.Count; i++)
            {
                if (!held.Contains(i))
                {
                    available.Add(i);
                }
            }

            int pull = board.Results.Count + 1;
            RandomStream luck = board.ReflipsUsed == 0
                ? state.Rolls.For(RollPurpose.BoardLever, state.Flow.Day, pull)
                : state.Rolls.For(RollPurpose.BoardReflip, state.Flow.Day, (pull * ReflipRollsPerPull) + board.ReflipsUsed);
            var shown = new Flap?[cells.Count];
            for (int i = 0; i < cells.Count; i++)
            {
                BoardCell dealt = BoardCell.Empty;
                if (i < available.Count)
                {
                    int pick = luck.Range(i, available.Count);
                    (available[i], available[pick]) = (available[pick], available[i]);
                    dealt = BoardCell.FromPool(available[i]);
                }

                board.Cells[cells[i]] = dealt;
                shown[i] = dealt.Show(state.Flaps, rules.Board).Flap;
            }

            events.Add(new FlapsFlipped(pull, board.ReflipsUsed, cells.AsReadOnly(), shown, price, state.Desk.Pressure));
        }

        private static void ScorePull(RunState state, GameRules rules, List<GameEvent> events)
        {
            BoardState board = state.Board;
            CellFlap[] shown = board.Show(state.Flaps, rules.Board);
            var result = new PullResult(shown, WhereFrom(state), SheetFor(shown, board.Results.Count + 1, state, rules));
            board.Results.Add(result);

            for (int i = state.Flaps.Evidence.Count - 1; i >= 0; i--)
            {
                if (board.IsPinned(i))
                {
                    state.Flaps.Evidence.RemoveAt(i);
                }
            }

            board.ClearCells();
            board.ReflipsUsed = 0;
            events.Add(new PullScored(board.Results.Count, result, board.Total, board.Duty));

            bool closes = board.DutyMet || board.Results.Count >= PullsAllowed(state, rules);
            board.Stage = closes ? BoardStage.Closed : BoardStage.Pinning;
            if (closes)
            {
                events.Add(new BoardClosed(board.DutyMet));
            }
        }

        /// <summary>What a board is worth on one of today's pulls, counted from 1, with the seals on the rack.</summary>
        internal static ScoreSheet SheetFor(IReadOnlyList<CellFlap> cells, int pull, RunState state, GameRules rules) =>
            Scoring.Score(cells, SealsWith(state.Board.Rack, rules), new ScoreContext(rules.Board, pull));

        /// <summary>Which of the flaps that today's cases paid is pinned in each cell. Evidence keeps its order, so the ones left are the ones not yet used.</summary>
        private static int[] WhereFrom(RunState state)
        {
            var used = new HashSet<int>();
            foreach (PullResult pull in state.Board.Results)
            {
                used.UnionWith(pull.Earned);
            }

            List<(CaseResult From, Flap Flap)> earned = PullResult.EarnedToday(state.Desk.Results);
            var left = new List<int>();
            for (int i = 0; i < earned.Count; i++)
            {
                if (!used.Contains(i))
                {
                    left.Add(i);
                }
            }

            var from = new int[BoardGrid.Cells];
            for (int cell = 0; cell < from.Length; cell++)
            {
                // Only a debug command can give Evidence that no case has paid.
                from[cell] = state.Board.Cells[cell].EvidenceIndex is { } index && index < left.Count && earned[left[index]].Flap.Equals(state.Flaps.Evidence[index])
                    ? left[index]
                    : PullResult.NotEarned;
            }

            return from;
        }

        /// <summary>Ends the phase. Evidence that was not used is gone, so nobody can hoard it for a hard day.</summary>
        private static void Leave(RunState state, GameRules rules, List<GameEvent> events)
        {
            if (state.Flaps.Evidence.Count > 0)
            {
                events.Add(new EvidenceArchived(state.Flaps.Evidence.Count));
                state.Flaps.Evidence.Clear();
            }

            state.Board.Stage = BoardStage.Idle;
            FlowArea.FinishPhase(state, rules, events);
        }
    }
}
