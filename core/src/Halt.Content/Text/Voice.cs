#nullable enable

namespace Halt.Content
{
    /// <summary>
    /// How somebody talks. It follows from their id and the run alone, and ids are given out before anyone
    /// decides who is guilty. So it is the same after a reload and never says anything about the case.
    /// </summary>
    internal readonly struct Voice
    {
        /// <summary>How many versions of each line a manner has.</summary>
        public const int Versions = 4;

        /// <summary>How many lines a manner has about each day theme.</summary>
        public const int ThemeVersions = 2;

        private static readonly string[] Manners =
        {
            "tired", "chatty", "formal", "cheerful", "clipped", "dreamy", "nervous", "grumpy",
        };

        private readonly int _round;

        private Voice(string manner, int round)
        {
            Manner = manner;
            _round = round;
        }

        public static int MannerCount => Manners.Length;

        /// <summary>As keys spell it.</summary>
        public string Manner { get; }

        /// <summary>From 1. Two people with the same manner on one train come from rounds that follow each other, so they never say the same.</summary>
        public int ThemeVersion => (_round % ThemeVersions) + 1;

        /// <summary>
        /// In every round of eight people each manner comes up once. An odd factor puts them in another
        /// order in the next rounds, and an even offset keeps neighbours from talking the same way.
        /// </summary>
        /// <param name="run">A number that is fixed for the run, so that not every run starts with the same voices.</param>
        public static Voice Of(int personId, int run)
        {
            int place = personId + run;
            int round = place / Manners.Length;
            int factor = (2 * (round % 4)) + 1;
            return new Voice(Manners[((place % Manners.Length * factor) + (round % 4 * 2)) % Manners.Length], round);
        }

        /// <summary>
        /// From 1. Whoever next has this manner uses the next version, and later rounds of versions mix the
        /// lines of the topics in other ways.
        /// </summary>
        /// <param name="topic">A different number for each kind of line.</param>
        /// <param name="turn">How often they have talked about this already.</param>
        public int VersionFor(int topic, int turn = 0) => ((_round + turn + (topic * (1 + (_round / Versions)))) % Versions) + 1;
    }
}
