#nullable enable
namespace Halt.Core.World
{
    public sealed class Place
    {
        public Place(Term term, bool isOnLine, Term landmark)
        {
            Term = term;
            IsOnLine = isOnLine;
            Landmark = landmark;
        }

        public Term Term { get; }

        /// <summary>True when trains on this line stop there.</summary>
        public bool IsOnLine { get; }

        /// <summary>The thing everyone who has been there can name.</summary>
        public Term Landmark { get; }
    }
}
