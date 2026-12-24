#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>One pattern found on a board.</summary>
    public sealed class Pattern
    {
        internal Pattern(PatternKind kind, IReadOnlyList<int> cells)
        {
            Kind = kind;
            Cells = cells;
        }

        public PatternKind Kind { get; }

        /// <summary>In rising order.</summary>
        public IReadOnlyList<int> Cells { get; }
    }
}
