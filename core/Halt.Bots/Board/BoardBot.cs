#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Randomness;

namespace Halt.Bots.Board
{
    /// <summary>Plays the Board from what a player can see. Its own luck never comes from the run.</summary>
    public abstract class BoardBot
    {
        /// <summary>Enough for a pattern on their own. More pins than this take an Exhibit.</summary>
        private const int FullSet = 3;

        protected BoardBot(ulong seed)
        {
            Luck = RandomStream.Create(seed, 77);
        }

        protected RandomStream Luck { get; }

        /// <summary>Plays today's pulls until the Board closes. Leaves the run there.</summary>
        public void Play(Simulation run)
        {
            for (Observation now = run.Observe(); now.Board.Stage != BoardStage.Closed; now = run.Observe())
            {
                foreach (Pin pin in ChoosePins(now))
                {
                    Do(run, pin);
                }

                Do(run, new PullLever());
                now = run.Observe();
                while (now.Board.ReflipsLeft > 0 && ChooseKept(now) is { } kept)
                {
                    for (int cell = 0; cell < BoardGrid.Cells; cell++)
                    {
                        CellView view = now.Board.Cells[cell];
                        bool keep = kept.Contains(cell);
                        if (!view.IsPinned && view.IsLocked != keep)
                        {
                            Do(run, new SetLock(cell, keep));
                        }
                    }

                    Do(run, new Reflip());
                    now = run.Observe();
                }

                Do(run, new ScoreBoard());
            }
        }

        protected abstract IReadOnlyList<Pin> ChoosePins(Observation now);

        /// <summary>The cells to keep through the next re-flip. Null scores the Board as it is.</summary>
        protected abstract HashSet<int>? ChooseKept(Observation now);

        /// <summary>What is still missing today.</summary>
        protected static long Missing(BoardView board) => board.Duty - board.Total.Value;

        /// <summary>
        /// Pins full sets while they last and brings the rest on the last pull. Exhibits are used as soon as there is Evidence for them.
        /// </summary>
        protected static int PinsThisPull(Observation now)
        {
            int evidence = now.Flaps.Evidence.Count;
            bool lastPull = now.Board.Results.Count == now.Board.PullsAllowed - 1;
            return evidence >= FullSet || lastPull ? Math.Min(evidence, Math.Min(now.Board.PinsAllowed, BoardGrid.Columns)) : 0;
        }

        /// <summary>The cells that are in a pattern right now.</summary>
        protected static HashSet<int> ScoringCells(ScoreSheet sheet)
        {
            var cells = new HashSet<int>();
            foreach (ScoreStep step in sheet.Steps)
            {
                if (step.Kind == ScoreStepKind.Pattern)
                {
                    cells.UnionWith(step.Cells);
                }
            }

            return cells;
        }

        private static void Do(Simulation run, Halt.Core.Commands.Command command)
        {
            Rejection rejection = run.Execute(command).Rejection;
            if (rejection != Rejection.None)
            {
                throw new InvalidOperationException("The bot tried something that is not allowed: " + rejection + ".");
            }
        }
    }
}
