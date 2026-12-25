#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Rules;

namespace Halt.Bots.Board
{
    /// <summary>What a <see cref="OneLineBot"/> leaves out of its line, to see which part carries it.</summary>
    [Flags]
    public enum LineWithout
    {
        Nothing = 0,

        /// <summary>Never pins.</summary>
        Pins = 1,

        /// <summary>Pins the same flaps in the same places, each under its own suit.</summary>
        OneSuit = 2,

        /// <summary>Re-flips without locking anything.</summary>
        Locks = 4,

        /// <summary>Scores what the lever gives.</summary>
        Reflips = 8,
    }

    /// <summary>What a <see cref="OneLineBot"/> locks before each re-flip.</summary>
    public enum LineLocks
    {
        /// <summary>Every flap of its suit, wherever it lies.</summary>
        WholeSuit,

        /// <summary>Only what already scores.</summary>
        WhatScores,
    }

    /// <summary>
    /// Always plays the same line and never thinks about what it has: three Evidence flaps under one
    /// suit side by side, lock, re-flip the rest, score. If this does as well as
    /// <see cref="CarefulBot"/>, the Board asks no question.
    /// </summary>
    public sealed class OneLineBot : BoardBot
    {
        private readonly Suit? _suit;
        private readonly int _firstCell;
        private readonly LineLocks _locks;
        private readonly LineWithout _without;
        private readonly int _trueSuitBonus;

        /// <param name="seed">For its own luck.</param>
        /// <param name="rules">The rules it plays by.</param>
        /// <param name="suit">The suit to file under. Null files under the one that most of the Evidence has.</param>
        /// <param name="row">The row for its pins, from 0.</param>
        /// <param name="locks">What it keeps.</param>
        /// <param name="without">What it leaves out.</param>
        public OneLineBot(ulong seed, GameRules rules, Suit? suit, int row = 0, LineLocks locks = LineLocks.WholeSuit, LineWithout without = LineWithout.Nothing)
            : base(seed)
        {
            _suit = suit;
            _firstCell = BoardGrid.CellAt(row, row == 1 ? 1 : 0);
            _locks = locks;
            _without = without;
            _trueSuitBonus = rules.Board.TrueSuitBonus;
        }

        protected override IReadOnlyList<Pin> ChoosePins(Observation now)
        {
            IReadOnlyList<Flap> evidence = now.Flaps.Evidence;
            if (_without.HasFlag(LineWithout.Pins) || evidence.Count == 0)
            {
                return Array.Empty<Pin>();
            }

            Suit suit = _suit ?? evidence.GroupBy(f => f.Suit).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;
            bool isFullRow = Math.Min(evidence.Count, now.Board.PinsAllowed) >= BoardGrid.Columns;
            return Enumerable.Range(0, evidence.Count)
                .OrderByDescending(i => evidence[i].Value + (evidence[i].Suit == suit ? _trueSuitBonus : 0))
                .Take(Math.Min(now.Board.PinsAllowed, BoardGrid.Columns))
                .Select((index, place) => new Pin(index, _firstCell + place - (isFullRow && _firstCell % BoardGrid.Columns > 0 ? 1 : 0), _without.HasFlag(LineWithout.OneSuit) ? evidence[index].Suit : suit))
                .ToArray();
        }

        protected override HashSet<int>? ChooseKept(Observation now)
        {
            HashSet<int> kept = _without.HasFlag(LineWithout.Locks) ? new HashSet<int>()
                : _locks == LineLocks.WhatScores ? ScoringCells(now.Board.Preview!) : WholeSuit(now.Board);
            bool isEnough = now.Board.Preview!.Total.Value >= Missing(now.Board);
            bool isFull = Enumerable.Range(0, BoardGrid.Cells).All(cell => now.Board.Cells[cell].IsPinned || kept.Contains(cell));
            return isEnough || isFull || _without.HasFlag(LineWithout.Reflips) ? null : kept;
        }

        private HashSet<int> WholeSuit(BoardView board)
        {
            Suit? suit = _suit ?? board.Cells.FirstOrDefault(c => c.IsPinned).Flap?.Suit;
            return Enumerable.Range(0, BoardGrid.Cells).Where(cell => suit != null && board.Cells[cell].Flap?.Suit == suit).ToHashSet();
        }
    }
}
