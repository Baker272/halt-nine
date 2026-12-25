#nullable enable
namespace Halt.Core.Randomness
{
    /// <summary>
    /// What a roll is for. Every use gets its own, numbered in the hundreds of its area like
    /// commands, because two uses that share one also share their luck. The numbers decide every
    /// run, so never reuse or renumber one.
    /// </summary>
    public enum RollPurpose
    {
        /// <summary>Everything about one person. The index is their id in the run times 100, plus the try.</summary>
        CaseSeed = 201,

        /// <summary>The flaps for one verdict. The index is the person's id in the run.</summary>
        VerdictFlaps = 202,

        /// <summary>What kind of people are on today's train. The index is the seat, from 0.</summary>
        PassengerTypes = 203,

        /// <summary>What today's rulebook asks for on top. There is one bulletin a day, so the index is 0.</summary>
        Bulletin = 204,

        /// <summary>The order of all names. It is the same for the whole run, so the day and the index are 0.</summary>
        Names = 205,

        /// <summary>Who talks in which manner. It changes only wording. It is the same for the whole run, so the day and the index are 0.</summary>
        Voice = 206,

        /// <summary>The order of the cast on the first day of a first run. The index is 0.</summary>
        FirstDayCast = 207,

        /// <summary>The order of the day themes. The day is 0, and the index counts how often all of them were used up.</summary>
        DayThemes = 208,

        /// <summary>Which passengers talk about the theme of the day. The index is 0.</summary>
        ThemeTalkers = 209,

        /// <summary>Who becomes a smuggler on a train where nobody was one. The index is 0.</summary>
        SmugglerSeat = 210,

        /// <summary>The flaps that fall when the lever is pulled. The index is the pull, from 1.</summary>
        BoardLever = 301,

        /// <summary>The flaps of each re-flip. The index holds the pull and the re-flip.</summary>
        BoardReflip = 302,

        /// <summary>The seals on offer at Dawn. There is one offer a day, so the index is 0.</summary>
        SealOffer = 303,

        /// <summary>A person whom a debug command brings. The index is their id times 1000, plus the try.</summary>
        DebugCase = 9001,
    }

    /// <summary>
    /// Hands out a fresh stream for each purpose, day and index. Nothing is carried from one roll
    /// to the next, so what the player does in one place never changes the luck in another, and
    /// the state only needs the seed.
    /// </summary>
    public readonly struct Rolls
    {
        private readonly ulong _seed;

        public Rolls(ulong seed)
        {
            _seed = seed;
        }

        /// <param name="index">Which roll of this kind it is today, such as the passenger or pull number.</param>
        public RandomStream For(RollPurpose purpose, int day, int index)
        {
            ulong mixed = Mix(_seed, (ulong)purpose);
            mixed = Mix(mixed, (ulong)day);
            mixed = Mix(mixed, (ulong)index);
            return RandomStream.Create(mixed, (ulong)purpose);
        }

        /// <summary>One step of SplitMix64.</summary>
        private static ulong Mix(ulong state, ulong value)
        {
            unchecked
            {
                ulong mixed = state + ((value + 1) * 0x9E3779B97F4A7C15UL);
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return mixed ^ (mixed >> 31);
            }
        }
    }
}
