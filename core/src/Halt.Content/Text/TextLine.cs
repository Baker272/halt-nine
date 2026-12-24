#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Halt.Content
{
    /// <summary>One line in the language of the player, ready to show. Put the parts next to each other as they are.</summary>
    public sealed class TextLine
    {
        internal TextLine(IReadOnlyList<TextPart> parts)
        {
            Parts = parts;
        }

        /// <summary>From first to last, with all spaces and full stops in them.</summary>
        public IReadOnlyList<TextPart> Parts { get; }

        /// <summary>The whole line as plain text.</summary>
        public override string ToString() => string.Concat(Parts.Select(p => p.Text));
    }
}
