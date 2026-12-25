#nullable enable
using System.Collections.Generic;

namespace Halt.Content
{
    /// <summary>What a <see cref="DayMoment"/> is about, so that a screen can put the right picture beside it.</summary>
    public enum DayMomentKind
    {
        /// <summary>The best pull and the Evidence that carried it: <see cref="Halt.Core.Flow.DayEndView.BestPull"/>.</summary>
        BestPull = 1,

        /// <summary>What finds were worth at the Board: <see cref="Halt.Core.Flow.DayEndView.Exhibits"/>. Only on days with one.</summary>
        Exhibits,
    }

    /// <summary>One thing that mattered today, in words.</summary>
    public sealed class DayMoment
    {
        internal DayMoment(DayMomentKind kind, IReadOnlyList<TextLine> lines)
        {
            Kind = kind;
            Lines = lines;
        }

        public DayMomentKind Kind { get; }

        /// <summary>One to three short sentences, in the order to show them.</summary>
        public IReadOnlyList<TextLine> Lines { get; }
    }
}
