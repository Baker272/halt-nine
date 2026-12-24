#nullable enable
namespace Halt.Core.Board
{
    /// <summary>The shape of the Board. Cells count from 0 at the top left, row by row.</summary>
    public static class BoardGrid
    {
        public const int Columns = 5;
        public const int Rows = 3;
        public const int Cells = Columns * Rows;

        public static int CellAt(int row, int column) => (row * Columns) + column;

        public static int RowOf(int cell) => cell / Columns;

        public static bool IsCell(int cell) => cell >= 0 && cell < Cells;
    }
}
