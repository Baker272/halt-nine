#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.World;

namespace Halt.Bots.Solver
{
    /// <summary>
    /// Compares what is known about a passenger with the rulebook, as a careful player would. It
    /// was written from the rulebook and the spec, never from the game's own detectors, so that the
    /// two can check each other. Do not copy a detector here to make them agree.
    /// </summary>
    public static class CaseReader
    {
        /// <summary>Details that a paper and the traveller's own words can both state.</summary>
        private static readonly (FactField Field, TellKind Kind)[] Spoken =
        {
            (FactField.StayDays, TellKind.WrongStay),
            (FactField.BoardedAt, TellKind.WrongOrigin),
            (FactField.Purpose, TellKind.WrongPurpose),
            (FactField.Destination, TellKind.WrongDestination),
        };

        private static readonly FactField[] Looks = { FactField.Hat, FactField.Scar, FactField.Height };

        /// <summary>Everything that is wrong as far as anyone can tell right now.</summary>
        public static IReadOnlyList<Finding> Read(DeskView desk, Catalogue catalogue)
        {
            PassengerView passenger = desk.Passenger ?? throw new InvalidOperationException("Nobody stands at the desk.");
            var findings = new List<Finding>();
            ReadPassports();
            ReadPapersTogether();
            ReadWords();
            ReadBag();
            return findings;

            void ReadPassports()
            {
                Fact today = Needed(FactField.Today);
                foreach (Fact required in desk.Rulebook.Where(r => r.Ref.Field == FactField.RequiredDocument))
                {
                    if (passenger.Documents.All(d => (int)d.Kind != required.Value.Number))
                    {
                        Paper(TellKind.MissingDocument, required);
                    }
                }

                foreach (DocumentView paper in passenger.Documents)
                {
                    int grace = On(paper, FactField.Region) is { } home ? Rule(FactField.GraceDays, home.Value.Text)?.Value.Number ?? 0 : 0;
                    if (On(paper, FactField.Expires) is { } expires && DaysFrom(expires.Value, today.Value) > grace)
                    {
                        Paper(TellKind.Expired, expires, today);
                    }

                    foreach (FactField look in Looks.Where(l => !IsFreeToChange(l)))
                    {
                        Fact? face = passenger.Face.FirstOrDefault(f => f.Ref.Field == look);
                        if (On(paper, look) is { } drawn && face != null && !LooksAlike(drawn.Value, face.Value))
                        {
                            Add(TellKind.PhotoMismatch, FactField.StampForIdentity, drawn, face);
                        }
                    }

                    if (!(On(paper, FactField.Region) is { } region))
                    {
                        continue;
                    }

                    if (On(paper, FactField.Issued) is { } issued && Rule(FactField.ClosedOn, region.Value.Text) is { } closed &&
                        Calendar.WeekdayOf(issued.Value.Number) == closed.Value.Number)
                    {
                        Paper(TellKind.IssuedOnClosedDay, issued, closed);
                    }

                    if (On(paper, FactField.SealShape) is { } seal && Rule(FactField.SealShape, region.Value.Text) is { } shape &&
                        !seal.Value.Equals(shape.Value))
                    {
                        Paper(TellKind.WrongSealShape, seal, shape);
                    }

                    if (On(paper, FactField.Serial) is { } serial && Rule(FactField.SerialMultiple, region.Value.Text) is { } multiple &&
                        DigitSum(serial.Value.Number) % multiple.Value.Number != 0)
                    {
                        Paper(TellKind.BadSerial, serial, multiple);
                    }
                }
            }

            void ReadPapersTogether()
            {
                List<Fact> papers = passenger.Documents.SelectMany(d => d.Facts).ToList();
                for (int i = 0; i < papers.Count; i++)
                {
                    // The first paper that says it counts, so three papers never give three findings.
                    Fact first = papers.First(f => f.Ref.Field == papers[i].Ref.Field);
                    bool isShared = first.Ref.Field == FactField.Name || Spoken.Any(s => s.Field == first.Ref.Field);
                    if (isShared && !first.Value.Equals(papers[i].Value))
                    {
                        Paper(first.Ref.Field == FactField.Name ? TellKind.NameSpelledTwoWays : TellKind.PapersDisagree, papers[i], first);
                    }
                }

                foreach (Fact place in papers.Concat(passenger.Statement).Where(f => f.Value.Kind == FactKind.Place))
                {
                    if (!desk.Rulebook.Any(r => r.Ref.Field == FactField.Stop && r.Value.Equals(place.Value)))
                    {
                        Paper(TellKind.NotOnThisLine, place);
                    }
                }
            }

            void ReadWords()
            {
                foreach ((FactField field, TellKind kind) in Spoken)
                {
                    List<Fact> written = passenger.Documents.Select(d => On(d, field)).OfType<Fact>().ToList();
                    if (Said(field) is { } said && written.Count > 0 &&
                        written.Count(w => w.Value.Equals(said.Value)) < Needed(FactField.PapersToBackAStory).Value.Number)
                    {
                        Word(kind, said, written.First(w => !w.Value.Equals(said.Value)));
                    }
                }

                if (Said(FactField.Destination) is { } destination && Said(FactField.Landmark) is { } landmark &&
                    Rule(FactField.Landmark, destination.Value.Text) is { } real && !landmark.Value.Equals(real.Value))
                {
                    Word(TellKind.WrongLandmark, landmark, real);
                }
            }

            void ReadBag()
            {
                CompareOnScale(TellKind.WeightMismatch, passenger.Weight, DeclaredWeight(passenger), FactField.WeightAllowance, desk.Costs.Weigh);
                if (ReadBagOnScale(passenger, catalogue) is { } lean)
                {
                    CompareLean(lean.Side, passenger.Lean!.Side, passenger.ExpectedLean!.Side);
                    CompareLean(lean.Depth, passenger.Lean.Depth, passenger.ExpectedLean.Depth);
                }

                foreach (Fact shadow in ShadowsThatProve(desk))
                {
                    Add(TellKind.SomethingHidden, FactField.StampForHiding, shadow, null, desk.Costs.XRay);
                }

                foreach (BagItemView item in passenger.Bag.Items)
                {
                    bool isHidden = Catalogue.IsHidden(passenger, item);
                    int cost = isHidden ? desk.Costs.XRay + desk.Costs.Cut : desk.Costs.OpenBag;
                    foreach (Fact banned in desk.Rulebook.Where(r => r.Value.Equals(item.Fact.Value)))
                    {
                        FactField stamp = banned.Ref.Field == FactField.ForbiddenClassA ? FactField.StampForClassA : FactField.StampForClassB;
                        Add(TellKind.ForbiddenGoods, stamp, item.Fact, banned, cost, isHidden);
                    }
                }
            }

            void CompareOnScale(TellKind kind, Fact? measured, Fact? expected, FactField allowance, int cost)
            {
                if (measured != null && expected != null &&
                    Math.Abs(measured.Value.Number - expected.Value.Number) > Needed(allowance).Value.Number)
                {
                    Add(kind, FactField.StampForHiding, measured, expected, cost);
                }
            }

            // Judged by the solver's own sum. The game's number is only what it cites.
            void CompareLean(int off, Fact measured, Fact expected)
            {
                if (Math.Abs(off) > Needed(FactField.LeanAllowance).Value.Number)
                {
                    Add(TellKind.LeanMismatch, FactField.StampForHiding, measured, expected, desk.Costs.Weigh + desk.Costs.OpenBag);
                }
            }

            // Counted from day, month and year as they are printed, by the calendar in the rulebook.
            int DaysFrom(FactValue first, FactValue last) => DayCount(last) - DayCount(first);

            int DayCount(FactValue date)
            {
                int months = (Calendar.YearOf(date.Number) * Needed(FactField.MonthsPerYear).Value.Number) + Calendar.MonthOf(date.Number);
                return (months * Needed(FactField.DaysPerMonth).Value.Number) + Calendar.DayOfMonth(date.Number);
            }

            bool IsFreeToChange(FactField look) =>
                desk.Rulebook.Any(r => r.Ref.Field == FactField.FreeToChange && r.Value.Number == (int)look);

            bool LooksAlike(FactValue drawn, FactValue face) => drawn.Equals(face) ||
                (drawn.Kind == FactKind.Height && Math.Abs(drawn.Number - face.Number) <= Needed(FactField.HeightAllowance).Value.Number);

            Fact? Rule(FactField field, string subject = "") => RuleIn(desk, field, subject);

            Fact Needed(FactField field) => NeededIn(desk, field);

            Fact? Said(FactField field) => passenger.Statement.FirstOrDefault(f => f.Ref.Field == field);

            void Paper(TellKind kind, Fact wrong, Fact? against = null) => Add(kind, FactField.StampForPapers, wrong, against);

            void Word(TellKind kind, Fact wrong, Fact against) => Add(kind, FactField.StampForStory, wrong, against);

            // Looking at papers and listening are free, so only the bag has a cost.
            void Add(TellKind kind, FactField stampRule, Fact wrong, Fact? against, int cost = 0, bool isHidden = false) =>
                findings.Add(new Finding(kind, (Verdict)Needed(stampRule).Value.Number, wrong.Ref, against?.Ref, cost, isHidden));
        }

        /// <summary>Null until the bag was both weighed and opened.</summary>
        internal static BagReading? ReadBagOnScale(PassengerView passenger, Catalogue catalogue)
        {
            if (passenger.Lean == null || passenger.ExpectedLean == null)
            {
                return null;
            }

            (int side, int depth, int grams) = catalogue.LeanToExpect(passenger);
            bool agrees = side == passenger.ExpectedLean.Side.Value.Number && depth == passenger.ExpectedLean.Depth.Value.Number;
            int weight = passenger.Weight!.Value.Number;
            return new BagReading(
                passenger.Lean.Side.Value.Number - side,
                passenger.Lean.Depth.Value.Number - depth,
                weight,
                weight - grams,
                weight - (DeclaredWeight(passenger)?.Value.Number ?? weight),
                agrees);
        }

        /// <summary>The hiding places on the plate that are darker than an empty one may be.</summary>
        internal static IEnumerable<Fact> ShadowsThatProve(DeskView desk) => desk.Passenger?.Plate == null
            ? Enumerable.Empty<Fact>()
            : desk.Passenger.Plate.Shadows.Where(s => s.Value.Number > NeededIn(desk, FactField.ShadowAllowance).Value.Number);

        /// <summary>The stamps that trouble can call for, in the order of the rulebook. The last one that is called for is right.</summary>
        internal static List<Verdict> StampsInOrder(DeskView desk) =>
            desk.Rulebook.Where(r => r.Ref.Field == FactField.StampOrder).Select(r => (Verdict)r.Value.Number).ToList();

        /// <summary>Null when the waybill is missing.</summary>
        private static Fact? DeclaredWeight(PassengerView passenger) => passenger.Documents
            .Where(d => d.Kind == DocumentKind.FreightWaybill).Select(d => On(d, FactField.Weight)).FirstOrDefault(f => f != null);

        private static Fact? RuleIn(DeskView desk, FactField field, string subject = "") =>
            desk.Rulebook.FirstOrDefault(r => r.Ref.Field == field && r.Subject == subject);

        // Contract point 5. A player without the rule could only guess.
        private static Fact NeededIn(DeskView desk, FactField field) =>
            RuleIn(desk, field) ?? throw new InvalidOperationException("The rulebook has no line for " + field + ".");

        private static Fact? On(DocumentView paper, FactField field) => paper.Facts.FirstOrDefault(f => f.Ref.Field == field);

        private static int DigitSum(int number)
        {
            int sum = 0;
            for (int rest = number; rest > 0; rest /= 10)
            {
                sum += rest % 10;
            }

            return sum;
        }
    }
}
