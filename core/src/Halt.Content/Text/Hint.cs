#nullable enable
using System.Collections.Generic;

namespace Halt.Content
{
    /// <summary>What a hint is about, so that a screen can point at the right thing.</summary>
    public enum HintKind
    {
        /// <summary>At the first passenger: what Pressure is.</summary>
        Pressure = 1,

        /// <summary>Before the first pull: what a flap is worth, and pinning.</summary>
        Pin,

        /// <summary>Before the first pull, when something is pinned or there is nothing to pin.</summary>
        Pull,

        /// <summary>After the lever: the first pattern, and locks.</summary>
        Lock,

        /// <summary>Something is locked: turn over the rest or score.</summary>
        Reflip,

        /// <summary>No re-flips are left.</summary>
        Score,

        /// <summary>At the end of a day whose Duty was missed: what tools have to do with it. What it costs is in <see cref="GameText.DayEnd"/>.</summary>
        MissedDuty,

        /// <summary>Before the first pull of a day: an Exhibit is there for one more pin.</summary>
        Exhibit,
    }

    /// <summary>A few words for somebody who sees a thing for the first time.</summary>
    public sealed class Hint
    {
        internal Hint(HintKind kind, IReadOnlyList<TextLine> lines, IReadOnlyList<int> cells)
        {
            Kind = kind;
            Lines = lines;
            Cells = cells;
        }

        public HintKind Kind { get; }

        /// <summary>Up to three lines, in the order to show them.</summary>
        public IReadOnlyList<TextLine> Lines { get; }

        /// <summary>The cells of the Board that the first line speaks about. Mostly empty.</summary>
        public IReadOnlyList<int> Cells { get; }
    }
}
