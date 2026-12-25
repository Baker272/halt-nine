#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Board
{
    /// <summary>One cell as the player sees it.</summary>
    public readonly struct CellView
    {
        internal CellView(CellFlap shown, bool isLocked, int? evidenceIndex)
        {
            Flap = shown.Flap;
            IsLocked = isLocked;
            EvidenceIndex = evidenceIndex;
        }

        /// <summary>The suit and value that count. Null when the cell is empty.</summary>
        public Flap? Flap { get; }

        /// <summary>Kept by the player through re-flips. Pinned cells stay without a lock.</summary>
        public bool IsLocked { get; }

        public bool IsPinned => EvidenceIndex.HasValue;

        /// <summary>Which entry of <see cref="FlapsView.Evidence"/> is pinned here. Null without a pin.</summary>
        public int? EvidenceIndex { get; }
    }

    /// <summary>The Board as the player sees it. Everything on it is public.</summary>
    public sealed class BoardView
    {
        internal BoardView(RunState state, GameRules rules)
        {
            BoardState board = state.Board;
            Stage = board.Stage;
            Rack = BoardArea.SealsWith(board.Rack, rules);
            Offer = BoardArea.SealsWith(board.Offer, rules);
            bool notOpenedYet = state.Flow.Phase == Phase.Dawn || state.Flow.Phase == Phase.Train;
            Duty = notOpenedYet ? BoardArea.DutyToday(state, rules) : board.Duty;
            Total = board.Total;
            PullsAllowed = BoardArea.PullsAllowed(state, rules);
            PinsAllowed = BoardArea.PinsAllowed(state, rules);
            ExhibitsLeft = BoardArea.ExhibitsLeft(state, rules);
            Pressure = state.Desk.Pressure;
            ReflipPrice = rules.Board.ReflipPrice;
            FreeReflipsLeft = Stage == BoardStage.Closed ? 0 : BoardArea.FreeReflipsLeft(state, rules);
            ReflipsLeft = Stage == BoardStage.Flipping ? FreeReflipsLeft + BoardArea.ReflipsToBuy(state, rules) : 0;
            Results = board.Results.ToArray();

            CellFlap[] shown = board.Show(state.Flaps, rules.Board);
            var cells = new CellView[shown.Length];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = new CellView(shown[i], board.Cells[i].IsLocked, board.Cells[i].EvidenceIndex);
            }

            Cells = cells;
            Preview = Stage == BoardStage.Flipping ? Scoring.Score(shown, Rack, new ScoreContext(rules.Board, board.Results.Count + 1)) : null;
        }

        public BoardStage Stage { get; }

        /// <summary>The player's seals from left to right.</summary>
        public IReadOnlyList<SealDefinition> Rack { get; }

        /// <summary>The seals to choose from. Empty unless it is Dawn, none has been taken and the rack has room.</summary>
        public IReadOnlyList<SealDefinition> Offer { get; }

        /// <summary>What today's pulls have to reach together. Known from Dawn on.</summary>
        public long Duty { get; }

        /// <summary>Today's pulls together.</summary>
        public Score Total { get; }

        public bool DutyMet => Total.Value >= Duty;

        public int PullsAllowed { get; }

        /// <summary>The Evidence that can be pinned in this pull, with the pins that Exhibits add.</summary>
        public int PinsAllowed { get; }

        /// <summary>
        /// The Exhibits of today that are still free: each lets this or a later pull have one more pin.
        /// Goes down as soon as a pin needs one, and up again when that pin is taken off before the pull.
        /// At the desk it shows what today's cases have earned so far.
        /// </summary>
        public int ExhibitsLeft { get; }

        /// <summary>What the desk has left. At the Board it pays for re-flips. Gone at the end of the day.</summary>
        public int Pressure { get; }

        /// <summary>The Pressure for a re-flip once the free ones are used. 0 when none can be bought.</summary>
        public int ReflipPrice { get; }

        /// <summary>The re-flips of this pull that cost nothing, or of the next pull while none is running. They are used before any is paid for.</summary>
        public int FreeReflipsLeft { get; }

        /// <summary>All that are possible in this pull, free or paid for. 0 outside a pull.</summary>
        public int ReflipsLeft { get; }

        /// <summary>All 15, row by row from the top left.</summary>
        public IReadOnlyList<CellView> Cells { get; }

        /// <summary>What the flaps would score right now. Null outside a pull.</summary>
        public ScoreSheet? Preview { get; }

        /// <summary>Every pull scored today, with its board and its maths. Kept until the next Dawn.</summary>
        public IReadOnlyList<PullResult> Results { get; }
    }
}
