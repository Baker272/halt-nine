#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Randomness;

namespace Halt.Bots.Board
{
    /// <summary>
    /// Makes the Evidence that right verdicts in circuit 1 would give, by Master 5.2 and 5.4: two
    /// flaps of 4 to 7 for a guilty passenger, one Coin of 4 to 6 for a clean one.
    /// </summary>
    public static class EvidenceDraw
    {
        // Shares in percent. The rest is clean.
        private const int PaperFaults = 25;
        private const int Smugglers = 25;
        private const int Liars = 5;

        /// <summary>From guilty passengers only.</summary>
        public static List<Flap> FromGuilty(int passengers, RandomStream luck)
        {
            var evidence = new List<Flap>();
            for (int i = 0; i < passengers; i++)
            {
                AddGuilty(luck.Range(0, PaperFaults + Smugglers + Liars), evidence, luck);
            }

            return evidence;
        }

        /// <summary>A whole train of circuit 1 without a mistake.</summary>
        public static List<Flap> FlawlessTrain(int passengers, RandomStream luck)
        {
            var evidence = new List<Flap>();
            for (int i = 0; i < passengers; i++)
            {
                int roll = luck.Range(0, 100);
                if (roll < PaperFaults + Smugglers + Liars)
                {
                    AddGuilty(roll, evidence, luck);
                }
                else
                {
                    evidence.Add(new Flap(Suit.Coin, luck.Range(4, 7)));
                }
            }

            return evidence;
        }

        private static void AddGuilty(int roll, List<Flap> evidence, RandomStream luck)
        {
            Suit suit = roll < PaperFaults ? Suit.Paper : roll < PaperFaults + Smugglers ? Suit.Goods : Suit.Word;
            evidence.Add(new Flap(suit, luck.Range(4, 8)));
            evidence.Add(new Flap(suit, luck.Range(4, 8)));
        }
    }
}
