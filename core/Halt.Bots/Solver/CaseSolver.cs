#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;

namespace Halt.Bots.Solver
{
    /// <summary>How much of the bag the solver looks at.</summary>
    public enum Care
    {
        /// <summary>Takes a plate only when the scale already shows that something is wrong. For measuring what the plate is worth.</summary>
        WithoutPlates,

        /// <summary>Stops as soon as it is sure, and saves the Pressure.</summary>
        Sensible,

        /// <summary>Like <see cref="Sensible"/>, but skips papers, bag or story when the conductor's tally says that nobody left has trouble there.</summary>
        WithTally,

        /// <summary>Looks at everything it can pay for, so that no tell stays unseen without a reason.</summary>
        Thorough,
    }

    /// <summary>Plays the desk from what a player can see and pays for every tool.</summary>
    public sealed class CaseSolver : IDeskPlayer
    {
        private const int MostCitations = 2;

        /// <summary>One cut opens a thin wall. A thick one takes another at the same place.</summary>
        private const int MostCutsPerPlace = 2;

        /// <summary>How likely a wrong bag is, to a plan, when the tally says nothing about somebody.</summary>
        private const double UsualShareOfBags = 0.25;

        private readonly Catalogue _catalogue;
        private readonly Care _care;
        private readonly int? _pressurePerPassenger;
        private readonly int _mostCitations;
        private readonly BagPlan? _plan;

        /// <param name="catalogue">What a player can look up.</param>
        /// <param name="care">How much it looks at.</param>
        /// <param name="pressurePerPassenger">Makes it get by with less than the train gives. For balance reports.</param>
        /// <param name="mostCitations">Makes it claim less than it knows, like someone who only stamps. For balance reports.</param>
        /// <param name="plan">Decides by the tally which bags are worth it, in place of looking until it is sure. It can miss things. For balance reports.</param>
        public CaseSolver(Catalogue catalogue, Care care, int? pressurePerPassenger = null, int mostCitations = MostCitations, BagPlan? plan = null)
        {
            _catalogue = catalogue;
            _care = care;
            _pressurePerPassenger = pressurePerPassenger;
            _mostCitations = mostCitations;
            _plan = plan;
        }

        /// <summary>Checks everyone on the train that stands at the platform.</summary>
        public IReadOnlyList<SolvedCase> PlayTrain(Simulation run)
        {
            var cases = new List<SolvedCase>();
            DeskView desk = run.Observe().Desk;
            int untouched = _pressurePerPassenger == null ? 0 : Math.Max(0, desk.Pressure - (_pressurePerPassenger.Value * desk.PassengersOnTrain));
            while (desk.PassengersCalled < desk.PassengersOnTrain)
            {
                cases.Add(PlayNext(run, untouched));
                desk = run.Observe().Desk;
            }

            return cases;
        }

        /// <summary>Calls the next passenger, looks into the case and stamps it.</summary>
        /// <param name="run">A run with a train at the platform and nobody at the desk.</param>
        /// <param name="untouched">Pressure that must still be there when the train leaves.</param>
        public SolvedCase PlayNext(Simulation run, int untouched = 0)
        {
            Observation before = run.Observe();
            int left = before.Desk.PassengersOnTrain - before.Desk.PassengersCalled;

            // Whoever comes later must get a fair look too, so nobody may use more than their share.
            int keep = before.Desk.Pressure - ((before.Desk.Pressure - untouched) / left);
            Do(run, new CallNextPassenger());
            bool wasCounted = run.Observe().Desk.Passenger!.WasCounted;

            // The tally says nothing about whoever got on after the count.
            TallyView? tally = _care == Care.WithTally && wasCounted ? before.Desk.Tally : null;
            LookAround();

            DeskView desk = run.Observe().Desk;
            IReadOnlyList<Finding> findings = ReadNow();
            List<Verdict> order = CaseReader.StampsInOrder(desk);
            List<Finding> cited = ChooseCitations(findings, order).Take(_mostCitations).ToList();
            cited.ForEach(f => Do(run, new Cite(f.Wrong, f.Against)));
            Verdict stamp = StampFor(findings, order);
            CaseResult result = Do(run, new Stamp(stamp)).Events.OfType<PassengerStamped>().Single().Result;
            return new SolvedCase(before.Day, desk.Passenger!.Bag.ModelId, findings, cited, CountChecks(), before.Desk.Pressure - desk.Pressure, stamp, result, CaseReader.ReadBagOnScale(desk.Passenger, _catalogue));

            void LookAround()
            {
                if (_plan != null)
                {
                    FollowPlan(_plan);
                    return;
                }

                if (IsSettled())
                {
                    return;
                }

                if (!IsWorthALook(Suit.Goods))
                {
                    return;
                }

                Use(new Weigh(), c => c.Weigh);
                Use(new OpenBag(), c => c.OpenBag);
                if (IsSettled())
                {
                    return;
                }

                // Papers or words that are wrong explain the case, unless the bag is odd as well.
                IReadOnlyList<Finding> now = ReadNow();
                bool isBagOdd = now.Any(f => f.Wrong.Source == FactSource.Scale);
                if (!isBagOdd && (_care == Care.WithoutPlates || (_care != Care.Thorough && now.Count > 0)))
                {
                    return;
                }

                if (Use(new TakeXRay(), c => c.XRay))
                {
                    CutIntoShadows();
                }
            }

            void FollowPlan(BagPlan plan)
            {
                TallyView counts = before.Desk.Tally!;
                int bags = counts.Rows.Single(r => r.Suit == Suit.Goods).Left;
                int counted = counts.IsUncountedLeft ? left - 1 : left;
                double share = !plan.UsesTally ? 1 : wasCounted ? (double)bags / counted : UsualShareOfBags;
                bool isCaught = ReadNow().Count > 0;
                if (share == 0 || share < (isCaught ? plan.Hunt : plan.Search))
                {
                    return;
                }

                Use(new Weigh(), c => c.Weigh);
                bool isOdd = ReadNow().Any(f => f.Wrong.Source == FactSource.Scale);
                if (isCaught && !isOdd)
                {
                    // Only a plate finds goods that weigh as they should.
                    if (share < plan.Plate)
                    {
                        return;
                    }
                }
                else
                {
                    Use(new OpenBag(), c => c.OpenBag);
                    IReadOnlyList<Finding> now = ReadNow();
                    if (now.Any(f => f.Kind == TellKind.ForbiddenGoods) || now.All(f => f.Wrong.Source != FactSource.Scale))
                    {
                        return;
                    }
                }

                if (Use(new TakeXRay(), c => c.XRay))
                {
                    CutIntoShadows();
                }
            }

            bool IsWorthALook(Suit suit) => tally == null || tally.Rows.Any(r => r.Suit == suit && r.Left > 0);

            // Leaves out what the tally made it skip, so that a skipped fault really stays unseen.
            IReadOnlyList<Finding> ReadNow() =>
                CaseReader.Read(run.Observe().Desk, _catalogue).Where(f => IsWorthALook(f.Suit)).ToList();

            int CountChecks() =>
                (IsWorthALook(Suit.Paper) ? 1 : 0) + (IsWorthALook(Suit.Word) ? 1 : 0) + (desk.Passenger!.Weight != null ? 1 : 0);

            // Nothing comes after the last stamp in the rulebook, so more looking could not change it.
            bool IsSettled()
            {
                DeskView now = run.Observe().Desk;
                Verdict last = CaseReader.StampsInOrder(now).Last();
                return _care != Care.Thorough && ReadNow().Any(f => f.CallsFor == last);
            }

            void CutIntoShadows()
            {
                foreach (Fact shadow in CaseReader.ShadowsThatProve(run.Observe().Desk).ToList())
                {
                    int known = run.Observe().Desk.Passenger!.Bag.Items.Count;
                    for (int i = 0; i < MostCutsPerPlace && run.Observe().Desk.Passenger!.Bag.Items.Count == known; i++)
                    {
                        PassengerView passenger = run.Observe().Desk.Passenger!;
                        Use(PryBar.AimAt(passenger.Plate!.Places[shadow.Ref.Index], passenger.Plate.Image), c => c.Cut);
                    }
                }
            }

            bool Use(Command tool, Func<DeskCosts, int> cost)
            {
                DeskView now = run.Observe().Desk;
                bool canPay = now.Pressure - cost(now.Costs) >= keep;
                if (canPay)
                {
                    Do(run, tool);
                }

                return canPay;
            }
        }

        /// <summary>The strictest stamp that any finding calls for.</summary>
        internal static Verdict StampFor(IReadOnlyList<Finding> findings, List<Verdict> order) =>
            findings.Count == 0 ? Verdict.Pass : order[findings.Max(f => order.IndexOf(f.CallsFor))];

        /// <summary>
        /// Contraband comes first, because it earns an Exhibit, and then whatever else was found with
        /// tools, so that the Pressure spent on it pays off. Then the strictest stamp, and never two about the same fact.
        /// </summary>
        internal static List<Finding> ChooseCitations(IReadOnlyList<Finding> findings, List<Verdict> order) => findings
            .OrderByDescending(f => f.Kind == TellKind.ForbiddenGoods)
            .ThenByDescending(f => f.Cost > 0)
            .ThenByDescending(f => order.IndexOf(f.CallsFor))
            .GroupBy(f => f.Wrong)
            .Select(g => g.First())
            .Take(MostCitations)
            .ToList();

        internal static CommandResult Do(Simulation run, Command command)
        {
            CommandResult result = run.Execute(command);
            if (!result.Accepted)
            {
                throw new InvalidOperationException("The solver tried " + command.GetType().Name + " and got " + result.Rejection + ".");
            }

            return result;
        }
    }
}
