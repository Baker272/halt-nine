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
        private const int Suits = 5;

        public static List<Pattern> Find(IReadOnlyList<CellFlap> board)
        {
            var found = new List<Pattern>();
            for (int row = 0; row < BoardGrid.Rows; row++)
            {
                AddRuns(board, row, found);
                AddCleanSheet(board, row, found);
            }

            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                AddIfOneSuit(board, PatternKind.Stack, Line(column, 0), found);
            }

            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                if (column + BoardGrid.Rows <= BoardGrid.Columns)
                {
                    AddIfOneSuit(board, PatternKind.Slant, Line(column, 1), found);
                }

                if (column - BoardGrid.Rows >= -1)
                {
                    AddIfOneSuit(board, PatternKind.Slant, Line(column, -1), found);
                }
            }

            for (int row = 1; row < BoardGrid.Rows - 1; row++)
            {
                for (int column = 1; column < BoardGrid.Columns - 1; column++)
                {
                    AddIfOneSuit(board, PatternKind.Crossing, Plus(row, column), found);
                }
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
            var seen = new HashSet<Suit>();
            for (int column = 0; column < BoardGrid.Columns; column++)
            {
                if (board[BoardGrid.CellAt(row, column)].MatchingSuit is { } suit)
                {
                    seen.Add(suit);
                }
            }

            if (seen.Count == Suits)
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
