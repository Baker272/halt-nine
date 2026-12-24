#nullable enable
using System.Collections.Generic;

namespace Halt.Content
{
    /// <summary>A few lines of the rulebook that belong together.</summary>
    public sealed class RulebookSection
    {
        internal RulebookSection(string title, string? note, IReadOnlyList<TextLine> lines)
        {
            Title = title;
            Note = note;
            Lines = lines;
        }

        public string Title { get; }

        /// <summary>A sentence that explains the lines below it. Null when they need none.</summary>
        public string? Note { get; }

        /// <summary>In the order to show them. A line can hold more than one fact.</summary>
        public IReadOnlyList<TextLine> Lines { get; }
    }
}
