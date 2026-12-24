#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>
    /// Finds every pattern of Master 6.3: rows from the top, then columns from the left, then
    /// slants, then crossings. That is also the order in which they count up on screen.
    /// </summary>
    internal static class PatternFinder
    {
        private const int ShortestRun = 3;

        // One bit for each suit from Paper to Coin.
        private const int EverySuit = 0b111110;

        /// <summary>Every shape that is not a part of a row. Built once, because bots score millions of boards.</summary>
        private static readonly (PatternKind Kind, int[] Cells)[] FixedShapes = BuildFixedShapes();

        public static List<Pattern> Find(IReadOnlyList<CellFlap> board)
        {
            var found = new List<Pattern>();
            for (int row = 0; row < BoardGrid.Rows; row++)
            {
                AddRuns(board, row, found);
                AddCleanSheet(board, row, found);
            }

            foreach ((PatternKind kind, int[] cells) in FixedShapes)
            {
                AddIfOneSuit(board, kind, cells, found);
            }

            return found;
        }

        // Only the longest run counts, so a run of 4 is never also two Trios.
        private static void AddRuns(IReadOnlyList<CellFlap> board, int row, List<Pattern> found)
        {
            int start = 0;
            while (start < BoardGrid.Columns)
            {
                Suit? suit = board[BoardGrid.CellAt(row, start)].MatchingSuit;
                int end = start + 1;
                while (suit != null && end < BoardGrid.Columns && board[BoardGrid.CellAt(row, end)].MatchingSuit == suit)
                {
                    end++;
                }

                int length = end - start;
                if (length >= ShortestRun)
                {
                    PatternKind kind = length == BoardGrid.Columns ? PatternKind.ThroughLine
                        : length > ShortestRun ? PatternKind.Quad : PatternKind.Trio;
                    found.Add(new Pattern(kind, RowPart(row, start, length)));
                }

                start = end;
            }
        }

        private static void AddCleanSheet(IReadOnlyList<CellFlap> board, int row, List<Pattern> found)
        {
            int seen = 0;
            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                if (board[BoardGrid.CellAt(row, column)].MatchingSuit is { } suit)
                {
                    seen |= 1 << (int)suit;
                }
            }

            if (seen == EverySuit)
            {
                found.Add(new Pattern(PatternKind.CleanSheet, RowPart(row, 0, BoardGrid.Columns)));
            }
        }

        private static void AddIfOneSuit(IReadOnlyList<CellFlap> board, PatternKind kind, int[] cells, List<Pattern> found)
        {
            Suit? suit = board[cells[0]].MatchingSuit;
            if (suit == null)
            {
                return;
            }

            foreach (int cell in cells)
            {
                if (board[cell].MatchingSuit != suit)
                {
                    return;
                }
            }

            found.Add(new Pattern(kind, cells));
        }

        private static (PatternKind Kind, int[] Cells)[] BuildFixedShapes()
        {
            var shapes = new List<(PatternKind Kind, int[] Cells)>();
            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                shapes.Add((PatternKind.Stack, Line(column, 0)));
            }

            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                if (column + BoardGrid.Rows <= BoardGrid.Columns)
                {
                    shapes.Add((PatternKind.Slant, Line(column, 1)));
                }

                if (column - BoardGrid.Rows >= -1)
                {
                    shapes.Add((PatternKind.Slant, Line(column, -1)));
                }
            }

            for (int row = 1; row < BoardGrid.Rows - 1; row++)
            {
                for (int column = 1; column < BoardGrid.Columns - 1; column++)
                {
                    shapes.Add((PatternKind.Crossing, Plus(row, column)));
                }
            }

            return shapes.ToArray();
        }

        private static int[] RowPart(int row, int start, int length)
        {
            var cells = new int[length];
            for (int i = 0; i < length; i++)
            {
                cells[i] = BoardGrid.CellAt(row, start + i);
            }

            return cells;
        }

        /// <summary>One cell per row, moving sideways by <paramref name="step"/> each time.</summary>
        private static int[] Line(int column, int step)
        {
            var cells = new int[BoardGrid.Rows];
            for (int row = 0; row < BoardGrid.Rows; row++)
            {
                cells[row] = BoardGrid.CellAt(row, column + (row * step));
            }

            return cells;
        }

        private static int[] Plus(int row, int column) => new[]
        {
            BoardGrid.CellAt(row - 1, column),
            BoardGrid.CellAt(row, column - 1),
            BoardGrid.CellAt(row, column),
            BoardGrid.CellAt(row, column + 1),
            BoardGrid.CellAt(row + 1, column),
        };
    }
}
