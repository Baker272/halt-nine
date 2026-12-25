#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Cases;

namespace Halt.Core.Board
{
    /// <summary>
    /// What found contraband is worth at the Board: one more pin on one pull of the same day.
    /// Nothing about it is stored. It follows from the closed cases and the pins of the scored pulls.
    /// </summary>
    public static class Exhibit
    {
        /// <summary>The right stamp and a claim on forbidden goods that counts. How many pins that is worth depends on where the goods lay.</summary>
        public static int PinsFor(CaseResult result, BoardRules rules)
        {
            if (!result.WasRight || result.WasProofCancelled)
            {
                return 0;
            }

            int pins = 0;
            foreach (Tell tell in result.Tells)
            {
                if (tell.Kind == TellKind.ForbiddenGoods && tell.WasFound)
                {
                    pins = Math.Max(pins, tell.WasHidden ? rules.PinsForHiddenGoods : rules.PinsForOpenGoods);
                }
            }

            return pins;
        }

        /// <summary>What today's cases earned, less what the scored pulls used.</summary>
        /// <param name="pinsPerPull">The pins that every pull has anyway.</param>
        internal static int LeftAfter(IReadOnlyList<CaseResult> cases, IReadOnlyList<PullResult> pulls, int pinsPerPull, BoardRules rules)
        {
            int left = 0;
            foreach (CaseResult result in cases)
            {
                left += PinsFor(result, rules);
            }

            foreach (PullResult pull in pulls)
            {
                int pins = 0;
                foreach (CellFlap cell in pull.Cells)
                {
                    pins += cell.IsPinned ? 1 : 0;
                }

                left -= Math.Max(0, pins - pinsPerPull);
            }

            return Math.Max(0, left);
        }
    }
}
