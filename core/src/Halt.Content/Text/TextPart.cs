#nullable enable
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    /// <summary>A piece of a line: plain text, or the words that stand for one fact.</summary>
    public readonly struct TextPart
    {
        private readonly string? _text;

        internal TextPart(string text, Fact? fact = null)
        {
            _text = text;
            Fact = fact;
        }

        public string Text => _text ?? "";

        /// <summary>The fact that a tap on this piece picks up. Null for plain text.</summary>
        public Fact? Fact { get; }

        public override string ToString() => Text;
    }
}
