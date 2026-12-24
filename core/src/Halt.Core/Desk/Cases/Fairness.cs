#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    /// <summary>The parts of the Fairness Contract that can be checked without playing the case. See Master 5.5.</summary>
    internal static class Fairness
    {
        /// <summary>At least one tell must cost no more Pressure than this to find.</summary>
        public const int MostForFirstTell = 4;

        private const int FewestTells = 2;

        public static bool IsFair(PassengerType type, IReadOnlyList<Tell> tells, DeskTools owned, DeskCosts costs)
        {
            if (type == PassengerType.Clean)
            {
                return tells.Count == 0;
            }

            var independent = new HashSet<TellKind>();
            int cheapest = int.MaxValue;
            foreach (Tell tell in tells)
            {
                if (CostToFind(tell, owned, costs) is { } cost)
                {
                    independent.Add(CauseOf(tell));
                    cheapest = Math.Min(cheapest, cost);
                }
            }

            return independent.Count >= FewestTells && cheapest <= MostForFirstTell;
        }

        /// <summary>True when somebody with these tools can prove this tell.</summary>
        public static bool CanBeFound(Tell tell, DeskTools owned)
        {
            return IsEnough(tell.Fact) && (tell.EnoughAlone || tell.Against.Any(IsEnough));

            bool IsEnough(Fact fact) => (ToolsFor(fact) & ~owned) == 0;
        }

        /// <summary>The least Pressure that brings up a proof of this tell. Null when the tools for it are missing.</summary>
        public static int? CostToFind(Tell tell, DeskTools owned, DeskCosts costs)
        {
            DeskTools first = ToolsFor(tell.Fact);
            int? cheapest = tell.EnoughAlone ? CostOf(first) : null;
            foreach (Fact other in tell.Against)
            {
                int? cost = CostOf(first | ToolsFor(other));
                cheapest = cheapest == null || cost < cheapest ? cost : cheapest;
            }

            return cheapest;

            int? CostOf(DeskTools needed)
            {
                if ((needed & ~owned) != 0)
                {
                    return null;
                }

                return Pay(DeskTools.Scale, costs.Weigh) + Pay(DeskTools.Bag, costs.OpenBag) + Pay(DeskTools.XRay, costs.XRay) +
                    Pay(DeskTools.PryBar, costs.Cut);

                int Pay(DeskTools tool, int cost) => (needed & tool) != 0 ? cost : 0;
            }
        }

        /// <summary>
        /// Weight and lean come from the same thing in the bag, and so do a shadow and the goods that
        /// come out from under it. Each of these pairs counts once.
        /// </summary>
        private static TellKind CauseOf(Tell tell) => tell.Kind switch
        {
            TellKind.LeanMismatch => TellKind.WeightMismatch,
            TellKind.ForbiddenGoods when tell.WasHidden => TellKind.SomethingHidden,
            _ => tell.Kind,
        };

        private static DeskTools ToolsFor(Fact fact)
        {
            switch (fact.Ref.Source)
            {
                case FactSource.Scale:
                    return fact.Ref.Index == 0 ? DeskTools.Scale : DeskTools.Scale | DeskTools.Bag;
                case FactSource.Plate:
                    return DeskTools.XRay;
                case FactSource.Bag:
                    // The subject is the hiding place. Nobody cuts a bag at random. The plate says where.
                    return fact.Subject.Length == 0 ? DeskTools.Bag : DeskTools.XRay | DeskTools.PryBar;
                default:
                    return DeskTools.None;
            }
        }
    }
}
