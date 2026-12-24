#nullable enable
using System.Globalization;
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    /// <summary>What goes into the braces of a <see cref="Template"/>.</summary>
    internal readonly struct Slot
    {
        public Slot(string name, string text, Fact? fact = null)
        {
            Name = name;
            Text = text;
            Fact = fact;
        }

        public Slot(string name, long number)
            : this(name, number.ToString(CultureInfo.InvariantCulture))
        {
        }

        /// <summary>In small letters, as it stands in the braces.</summary>
        public string Name { get; }

        public string Text { get; }

        public Fact? Fact { get; }
    }
}
