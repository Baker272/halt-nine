#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Voxels;
using Halt.Core.World;
using Calendar = Halt.Core.World.Calendar;

namespace Halt.Cli
{
    /// <summary>
    /// Shows and plays the desk in a terminal. Facts about the passenger are numbered f0, f1 and so
    /// on, and lines of the rulebook r0, r1 and so on.
    /// </summary>
    internal sealed class DeskConsole
    {
        private const int LabelWidth = 5;

        private readonly WorldDefinition _world;
        private int _shownPerson;
        private int _shownFacts;

        public DeskConsole(WorldDefinition world)
        {
            _world = world;
        }

        /// <summary>How to type a desk command. Null for commands of other areas.</summary>
        public static string? HelpFor(Command command) => command switch
        {
            CallNextPassenger _ => "call",
            SendTrain _ => "send",
            Weigh _ => "weigh",
            OpenBag _ => "open",
            TakeXRay _ => "xray",
            Cut _ => "cut <side> <u> <v>",
            Ask _ => "ask <fact> <fact>",
            Cite _ => "cite <fact> [fact]",
            Withdraw _ => "withdraw <number>",
            Stamp _ => "stamp <pass|refuse|detain|settle|seal>",
            _ => null,
        };

        /// <summary>Null when the line is not a desk command.</summary>
        public Command? Parse(string line, Observation now)
        {
            string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string name = words.Length > 0 ? words[0] : "";
            switch (words.Length)
            {
                case 1:
                    return name switch
                    {
                        "call" => new CallNextPassenger(),
                        "send" => new SendTrain(),
                        "weigh" => new Weigh(),
                        "open" => new OpenBag(),
                        "xray" => new TakeXRay(),
                        _ => null,
                    };
                case 2 when name == "stamp" && Enum.TryParse(words[1], ignoreCase: true, out Verdict verdict):
                    return new Stamp(verdict);
                case 2 when name == "withdraw" && TryNumber(words[1], out int index):
                    return new Withdraw(index);
                case 2 when name == "cite" && FactAt(words[1], now) is { } only:
                    return new Cite(only.Ref);
                case 3 when name == "cite" && FactAt(words[1], now) is { } first && FactAt(words[2], now) is { } second:
                    return new Cite(first.Ref, second.Ref);
                case 3 when name == "ask" && FactAt(words[1], now) is { } first && FactAt(words[2], now) is { } second:
                    return new Ask(first.Ref, second.Ref);
                case 4 when name == "cut" && Enum.TryParse(words[1], ignoreCase: true, out FaceDirection face) &&
                    TryNumber(words[2], out int u) && TryNumber(words[3], out int v):
                    return new Cut(face, u, v);
                default:
                    return null;
            }
        }

        public void ShowRulebook(Observation now)
        {
            // One line for each region, each town and each kind of rule.
            foreach (IGrouping<string, Fact> group in now.Desk.Rulebook.GroupBy(TopicOf))
            {
                Console.WriteLine("  " + group.Key + ": " + string.Join(", ", group.Select(line => Lower(DescribeLine(line)) + " (r" + line.Ref.Index + ")")));
            }
        }

        /// <summary>Shows the whole passenger again at the next chance.</summary>
        public void LookAgain() => _shownPerson = 0;

        /// <summary>Someone new is shown in full, later only what came up since.</summary>
        public void Show(Observation now)
        {
            PassengerView? person = now.Desk.Passenger;
            if (person != null)
            {
                ShowPassenger(person);
            }
            else if (now.Phase == Phase.DayOver)
            {
                foreach (CaseResult result in now.Desk.Results)
                {
                    Console.WriteLine("  " + Describe(result));
                }
            }
        }

        /// <summary>Null for events of other areas.</summary>
        public string? Describe(GameEvent gameEvent) => gameEvent switch
        {
            PassengerCalled called => "Passenger " + called.Number + " steps up. " + Paid(called),
            BagWeighed weighed => "The bag is on the scale. " + Paid(weighed),
            BagOpened opened => "The bag is open. In it: " + Names(opened.Found) + ". " + Paid(opened),
            XRayTaken plate => "The plate is ready. " + string.Join(" ", plate.Shadows.Select(s => Describe(s) + ".")) + " " + Paid(plate),
            BagWasCut cut => "The pry bar goes in. Behind it: " + Names(cut.Found) + ". " + Paid(cut),
            QuestionAnswered answer => Value(answer.Answer.Value) + " " + Paid(answer),
            CitationsChanged changed => changed.Citations.Count + " of 2 citations written down.",
            PassengerStamped stamped => Describe(stamped.Result),
            TrainLeft left => "The train leaves. " + left.Unprocessed.Count + " passengers were not checked.",
            _ => null,
        };

        private static string Paid(DeskActionEvent action) => "(-" + action.PressureSpent + ", " + action.PressureLeft + " Pressure left)";

        private static bool TryNumber(string text, out int number) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

        private static Fact? FactAt(string label, Observation now)
        {
            IReadOnlyList<Fact> facts = label.StartsWith('r') ? now.Desk.Rulebook : now.Desk.Passenger?.Facts ?? Array.Empty<Fact>();
            return label.Length > 1 && "rf".Contains(label[0]) && TryNumber(label.Substring(1), out int index) && index < facts.Count ? facts[index] : null;
        }

        private void ShowPassenger(PassengerView person)
        {
            int first = person.PersonId == _shownPerson ? _shownFacts : 0;
            _shownPerson = person.PersonId;
            _shownFacts = person.Facts.Count;
            FactRef? last = null;
            for (int i = first; i < person.Facts.Count; i++)
            {
                Fact fact = person.Facts[i];
                if (last == null || last.Value.Source != fact.Ref.Source || (fact.Ref.Source == FactSource.Document && last.Value.Index != fact.Ref.Index))
                {
                    Console.WriteLine(" " + Heading(person, fact.Ref));
                    if (fact.Ref.Source == FactSource.Plate)
                    {
                        ShowPlaces(person.Plate!);
                    }
                }

                last = fact.Ref;
                Console.WriteLine("  " + ("f" + i).PadRight(LabelWidth) + Describe(fact));
            }

            for (int i = 0; i < person.Citations.Count; i++)
            {
                Citation citation = person.Citations[i];
                Console.WriteLine("  Citation " + i + ": " + citation.First + (citation.Second == null ? "" : " with " + citation.Second));
            }
        }

        private static void ShowPlaces(PlateView plate)
        {
            for (int i = 0; i < plate.Places.Count; i++)
            {
                VoxelBox place = plate.Places[i];
                Console.WriteLine("  " + plate.Shadows[i].Subject.Replace('_', ' ') + " lies at x " + place.LowX + " to " + place.HighX +
                    ", y " + place.LowY + " to " + place.HighY + ", z " + place.LowZ + " to " + place.HighZ);
                if (plate.Shadows[i].Value.Number > 0)
                {
                    DrawPlace(plate.Image, place);
                }
            }
        }

        /// <summary>The place as it looks from the front. The numbers at the left are heights, for typing a cut.</summary>
        private static void DrawPlace(XRayPlate image, VoxelBox place)
        {
            const int StepX = 2;
            const int StepY = 3;
            for (int y = place.HighY - 1; y >= place.LowY; y -= StepY)
            {
                IEnumerable<char> row = Enumerable.Range(place.LowX, place.HighX - place.LowX).Where(x => (x - place.LowX) % StepX == 0)
                    .Select(x => image.Density(x, y, place.LowZ, place.HighZ) > 0 ? '#' : '.');
                Console.WriteLine("    " + y.ToString(CultureInfo.InvariantCulture).PadLeft(3) + " " + string.Concat(row));
            }

            Console.WriteLine("        from x " + place.LowX + " in steps of " + StepX);
        }

        private string TopicOf(Fact line) =>
            line.Subject.Length > 0 ? _world.NameOf(line.Subject)
            : line.Ref.Field == FactField.Stop ? Value(line.Value)
            : line.Ref.Field == FactField.StampOrder ? "Stamps from mild to strict, and when several are called for the last one counts"
            : line.Ref.Field >= FactField.StampForPapers && line.Ref.Field <= FactField.PapersToBackAStory ? "Stamps"
            : line.Ref.Field is FactField.ForbiddenClassA or FactField.ForbiddenClassB or FactField.RequiredDocument ? Words(line.Ref.Field.ToString())
            : "General";

        private string DescribeLine(Fact line) => line.Ref.Field switch
        {
            FactField.Stop => "a stop on this line",
            FactField.SerialMultiple => "serial digits add up to a multiple of " + Value(line.Value),
            FactField.GraceDays => "passports stay good for " + Value(line.Value) + " after their date",
            FactField.FreeToChange => "the " + Lower(Value(line.Value)) + " may differ from the photo",
            FactField.ForbiddenClassA or FactField.ForbiddenClassB or FactField.RequiredDocument => Value(line.Value),
            FactField.WeightAllowance or FactField.LeanAllowance or FactField.HeightAllowance => Words(line.Ref.Field.ToString()) + " up to " + Value(line.Value),
            FactField.StampOrder => Value(line.Value),
            FactField.ShadowAllowance => "the shadow of a hiding place up to " + Value(line.Value),
            FactField.StampForPapers => "faulty papers " + Value(line.Value),
            FactField.PapersToBackAStory => "a story is true when at least " + Value(line.Value) + " paper backs it",
            FactField.StampForStory => "a false story " + Value(line.Value),
            FactField.StampForIdentity => "a photo of somebody else " + Value(line.Value),
            FactField.StampForHiding => "anything hidden, and weight nobody can explain " + Value(line.Value),
            FactField.StampForClassA => "class A goods " + Value(line.Value),
            FactField.StampForClassB => "class B goods " + Value(line.Value),
            _ => Words(line.Ref.Field.ToString()) + " " + Value(line.Value),
        };

        private static string Lower(string text) => text.Length > 1 && char.IsLower(text[1]) && !text.StartsWith("Bottled", StringComparison.Ordinal)
            ? char.ToLowerInvariant(text[0]) + text.Substring(1)
            : text;

        private static string Heading(PassengerView person, FactRef reference) => reference.Source switch
        {
            FactSource.Document => Words(person.Documents[reference.Index].Kind.ToString()),
            FactSource.Answer => reference.Index == 0 ? "They say" : "Answers",
            _ => reference.Source.ToString(),
        };

        private string Describe(CaseResult result) =>
            result.Name + ", " + Words(result.Type.ToString()).ToLowerInvariant() + ": " + (result.Verdict?.ToString() ?? "not checked") + " was " +
            (result.WasRight ? "right" : "wrong, " + result.RightVerdict + " was right") + ". Earned: " +
            (result.Flaps.Count == 0 ? "nothing" : string.Join(", ", result.Flaps)) + "." +
            string.Concat(result.Tells.GroupBy(t => t.Kind).Select(g => g.FirstOrDefault(t => t.WasFound) ?? g.First()).Select(t => "\n    " + (t.WasFound ? "Found: " : "Missed: ") + Words(t.Kind.ToString()) + ". " +
                Describe(t.Fact) + (t.Against.Count == 0 ? "" : " against " + Describe(t.Against[0])))) +
            (result.WasRight || result.Decisive == null ? "" : "\n    The rulebook says: " + DescribeLine(result.Decisive.Rule) + " (r" + result.Decisive.Rule.Ref.Index + ").");

        private string Describe(Fact fact) =>
            (fact.Ref.Source == FactSource.Scale && fact.Ref.Index == 1 ? "Expected " + Lower(Words(fact.Ref.Field.ToString())) : Words(fact.Ref.Field.ToString())) +
            (fact.Subject.Length == 0 ? "" : " of " + SubjectOf(fact)) + ": " + Value(fact.Value) +
            (fact.Ref.Field == FactField.Serial ? " (digits add up to " + DigitSum(fact.Value.Number) + ")" : "");

        private static int DigitSum(int number) => number.ToString(CultureInfo.InvariantCulture).Sum(c => c - '0');

        private string SubjectOf(Fact fact) => fact.Ref.Source == FactSource.Rulebook ? _world.NameOf(fact.Subject) : fact.Subject.Replace('_', ' ');

        private string Names(IReadOnlyList<Fact> facts) => facts.Count == 0 ? "nothing new" : string.Join(", ", facts.Select(f => Value(f.Value)));

        private string Value(FactValue value) => value.Kind switch
        {
            FactKind.Date => Weekday(Calendar.WeekdayOf(value.Number)) + " " + Calendar.DayOfMonth(value.Number) + "." + Calendar.MonthOf(value.Number) + "." + Calendar.YearOf(value.Number),
            FactKind.Weekday => Weekday(value.Number),
            FactKind.Weight => value.Number + " g",
            FactKind.Days => value.Number + " days",
            FactKind.Height => value.Number + " cm",
            FactKind.Number => value.Number.ToString(CultureInfo.InvariantCulture),
            FactKind.Name => value.Text,
            FactKind.SideLean => value.Number == 0 ? "level" : Math.Abs(value.Number) + " g to the " + (value.Number > 0 ? "right" : "left"),
            FactKind.DepthLean => value.Number == 0 ? "level" : Math.Abs(value.Number) + " g to the " + (value.Number > 0 ? "back" : "front"),
            FactKind.Field => Words(((FactField)value.Number).ToString()),
            FactKind.Verdict => ((Verdict)value.Number).ToString(),
            FactKind.Document => Words(((DocumentKind)value.Number).ToString()),
            FactKind.Reply => (Reply)value.Number switch
            {
                Reply.NothingToExplain => "\"Those say the same.\"",
                Reply.GoodReason => "\"There is a good reason for that.\"",
                _ => "They look away and say nothing.",
            },
            _ => _world.NameOf(value.Text),
        };

        private static string Weekday(int weekday) => new[] { "Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun" }[weekday];

        /// <summary>Turns WorkOrder into "Work order".</summary>
        private static string Words(string name) =>
            string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + char.ToLowerInvariant(c) : c.ToString()));
    }
}
