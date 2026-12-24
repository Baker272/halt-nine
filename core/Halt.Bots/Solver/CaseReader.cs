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
        public static IReadOnlyList<Finding> Read(DeskView desk)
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
                    if (On(paper, FactField.Expires) is { } expires && today.Value.Number - expires.Value.Number > grace)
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
                Fact? declared = passenger.Documents.Where(d => d.Kind == DocumentKind.FreightWaybill)
                    .Select(d => On(d, FactField.Weight)).FirstOrDefault(f => f != null);
                CompareOnScale(TellKind.WeightMismatch, passenger.Weight, declared, FactField.WeightAllowance, desk.Costs.Weigh);
                foreach (FactField lean in new[] { FactField.SideLean, FactField.DepthLean })
                {
                    Fact? measured = passenger.Find(new FactRef(FactSource.Scale, 0, lean));
                    Fact? expected = passenger.Find(new FactRef(FactSource.Scale, 1, lean));
                    CompareOnScale(TellKind.LeanMismatch, measured, expected, FactField.LeanAllowance, desk.Costs.Weigh + desk.Costs.OpenBag);
                }

                foreach (Fact shadow in passenger.Plate?.Shadows ?? Array.Empty<Fact>())
                {
                    if (shadow.Value.Number > 0)
                    {
                        Add(TellKind.SomethingHidden, FactField.StampForHiding, shadow, null, desk.Costs.XRay);
                    }
                }

                foreach (BagItemView item in passenger.Bag.Items)
                {
                    bool isHidden = passenger.Plate != null && passenger.Plate.Places.Any(p => p.Contains(item.Box));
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

            bool IsFreeToChange(FactField look) =>
                desk.Rulebook.Any(r => r.Ref.Field == FactField.FreeToChange && r.Value.Number == (int)look);

            bool LooksAlike(FactValue drawn, FactValue face) => drawn.Equals(face) ||
                (drawn.Kind == FactKind.Height && Math.Abs(drawn.Number - face.Number) <= Needed(FactField.HeightAllowance).Value.Number);

            Fact? Rule(FactField field, string subject = "") =>
                desk.Rulebook.FirstOrDefault(r => r.Ref.Field == field && r.Subject == subject);

            // Contract point 5. A player without the rule could only guess.
            Fact Needed(FactField field) => Rule(field) ?? throw new InvalidOperationException("The rulebook has no line for " + field + ".");

            Fact? Said(FactField field) => passenger.Statement.FirstOrDefault(f => f.Ref.Field == field);

            void Paper(TellKind kind, Fact wrong, Fact? against = null) => Add(kind, FactField.StampForPapers, wrong, against);

            void Word(TellKind kind, Fact wrong, Fact against) => Add(kind, FactField.StampForStory, wrong, against);

            // Looking at papers and listening are free, so only the bag has a cost.
            void Add(TellKind kind, FactField stampRule, Fact wrong, Fact? against, int cost = 0, bool isHidden = false) =>
                findings.Add(new Finding(kind, (Verdict)Needed(stampRule).Value.Number, wrong.Ref, against?.Ref, cost, isHidden));
        }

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
