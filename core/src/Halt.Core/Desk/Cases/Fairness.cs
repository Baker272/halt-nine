#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    /// <summary>The parts of the Fairness Contract that can be checked without playing the case. See Master 5.5.</summary>
    internal static class Fairness
    {
        /// <summary>At least one tell must cost no more Pressure than this to find.</summary>
        public const int MostForFirstTell = 4;

        private const int FewestTells = 2;

        public static bool IsFair(PassengerType type, IReadOnlyList<Tell> tells, BagContents bag, DeskTools owned, DeskCosts costs)
        {
            if (type == PassengerType.Clean)
            {
                return tells.Count == 0;
            }

            var independent = new HashSet<TellKind>();
            int cheapest = int.MaxValue;
            foreach (Tell tell in tells)
            {
                if (CostToFind(tell, bag, owned, costs) is { } cost)
                {
                    independent.Add(CauseOf(tell, bag));
                    cheapest = Math.Min(cheapest, cost);
                }
            }

            return independent.Count >= FewestTells && cheapest <= MostForFirstTell;
        }

        /// <summary>The least Pressure that brings up a proof of this tell. Null when the tools for it are missing.</summary>
        public static int? CostToFind(Tell tell, BagContents bag, DeskTools owned, DeskCosts costs)
        {
            DeskTools first = ToolsFor(tell.Fact, bag);
            int? cheapest = tell.EnoughAlone ? CostOf(first) : null;
            foreach (Fact other in tell.Against)
            {
                int? cost = CostOf(first | ToolsFor(other, bag));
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
        private static TellKind CauseOf(Tell tell, BagContents bag) => tell.Kind switch
        {
            TellKind.LeanMismatch => TellKind.WeightMismatch,
            TellKind.ForbiddenGoods when ToolsFor(tell.Fact, bag) != DeskTools.Bag => TellKind.SomethingHidden,
            _ => tell.Kind,
        };

        private static DeskTools ToolsFor(Fact fact, BagContents bag)
        {
            switch (fact.Ref.Source)
            {
                case FactSource.Scale:
                    return fact.Ref.Index == 0 ? DeskTools.Scale : DeskTools.Scale | DeskTools.Bag;
                case FactSource.Plate:
                    return DeskTools.XRay;
                case FactSource.Bag:
                    for (int i = 0; i < bag.Record.Items.Count; i++)
                    {
                        if (bag.Record.Items[i].FactIndex == fact.Ref.Index && bag.LiesOpen(i))
                        {
                            return DeskTools.Bag;
                        }
                    }

                    // Nobody cuts a bag at random. The plate says where.
                    return DeskTools.XRay | DeskTools.PryBar;
                default:
                    return DeskTools.None;
            }
        }
    }
}
