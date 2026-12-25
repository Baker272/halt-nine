#nullable enable
namespace Halt.Core.World
{
    /// <summary>
    /// What a day's train is like, such as market day. It only changes how likely the things are that
    /// people may have anyway, and it does so for everyone alike. So it never says who is guilty.
    /// It has no odds for regions, boarding stops or bodies on purpose: no theme is about where people
    /// come from or what they look like. What they wear is their hat.
    /// </summary>
    public sealed class DayTheme
    {
        /// <summary>For the first day of a run. Everything is equally likely.</summary>
        public static readonly DayTheme Ordinary = new DayTheme(new Term("theme.ordinary", "ordinary"), Odds.Even, Odds.Even, Odds.Even, Odds.Even, Odds.Even);

        public DayTheme(Term term, Odds purposes, Odds destinations, Odds belongings, Odds bags, Odds hats)
        {
            Term = term;
            Purposes = purposes;
            Destinations = destinations;
            Belongings = belongings;
            Bags = bags;
            Hats = hats;
        }

        public Term Term { get; }

        public Odds Purposes { get; }

        /// <summary>The stops people travel to.</summary>
        public Odds Destinations { get; }

        /// <summary>What honest people pack. It never lists anything forbidden.</summary>
        public Odds Belongings { get; }

        /// <summary>By the id of the model.</summary>
        public Odds Bags { get; }

        public Odds Hats { get; }
    }
}
