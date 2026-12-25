#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Voxels;

namespace Halt.Cli
{
    /// <summary>
    /// Shows and plays the desk in a terminal. Facts about the passenger are numbered f0, f1 and so
    /// on, and lines of the rulebook r0, r1 and so on.
    /// </summary>
    internal sealed class DeskConsole
    {
        private const int LabelWidth = 5;

        private readonly GameText _text;
        private int _shownPerson;
        private int _shownFacts;

        public DeskConsole(GameText text)
        {
            _text = text;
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
            Cite _ => "claim <fact> [fact]",
            Withdraw _ => "withdraw <number>",
            Stamp stamp => "stamp " + stamp.Verdict.ToString().ToLowerInvariant(),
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
                case 2 when (name == "claim" || name == "cite") && FactAt(words[1], now) is { } only:
                    return new Cite(only.Ref);
                case 3 when (name == "claim" || name == "cite") && FactAt(words[1], now) is { } first && FactAt(words[2], now) is { } second:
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
            foreach (RulebookSection section in _text.Rulebook(now.Desk.Rulebook))
            {
                Console.WriteLine();
                Console.WriteLine("  " + section.Title);
                if (section.Note != null)
                {
                    Console.WriteLine("  " + section.Note);
                }

                foreach (TextLine line in section.Lines)
                {
                    string labels = string.Join(" ", line.Parts.Where(p => p.Fact != null).Select(p => "r" + p.Fact!.Ref.Index));
                    Console.WriteLine("    " + labels.PadRight(LabelWidth + 3) + line);
                }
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
                ShowPassenger(now, person);
            }
            else if (now.Phase == Phase.Dawn)
            {
                foreach (TextLine line in _text.Bulletin(now))
                {
                    Console.WriteLine("  " + line);
                }
            }
            else if (now.Phase == Phase.DayOver)
            {
                foreach (TextLine line in _text.DayEnd(now))
                {
                    Console.WriteLine("  " + line);
                }

                foreach (CaseResult result in now.Desk.Results)
                {
                    Console.WriteLine();
                    ShowResult(result);
                }
            }
        }

        /// <summary>Prints what a desk event has to say. False for events of other areas.</summary>
        public bool Show(GameEvent gameEvent, Observation now)
        {
            switch (gameEvent)
            {
                case QuestionAnswered answer:
                    Console.WriteLine("  \"" + _text.Reply(now, now.Desk.Passenger!.PersonId, answer.Answer) + "\" " + Paid(answer));
                    return true;
                case PassengerStamped stamped:
                    Console.WriteLine("  " + _text.NameOf(stamped.Result.Verdict!.Value) + ". \"" +
                        _text.Reaction(now, stamped.Result.PersonId, stamped.Result.Verdict.Value) + "\"");
                    ShowResult(stamped.Result);
                    return true;
                case DeskActionEvent action:
                    Console.WriteLine("  " + _text.Describe(action) + " " + Paid(action));
                    if (action is PassengerCalled)
                    {
                        Console.WriteLine("  " + _text.Claims(now.Desk.Passenger!));
                    }

                    return true;
                case CitationsChanged _:
                case TrainLeft _:
                    Console.WriteLine("  " + _text.Describe(gameEvent));
                    return true;
                default:
                    return false;
            }
        }

        private static string Paid(DeskActionEvent action) => "(-" + action.PressureSpent + ", " + action.PressureLeft + " Pressure left)";

        private static bool TryNumber(string text, out int number) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

        private static Fact? FactAt(string label, Observation now)
        {
            IReadOnlyList<Fact> facts = label.StartsWith('r') ? now.Desk.Rulebook : now.Desk.Passenger?.Facts ?? Array.Empty<Fact>();
            return label.Length > 1 && "rf".Contains(label[0]) && TryNumber(label.Substring(1), out int index) && index < facts.Count ? facts[index] : null;
        }

        private void ShowPassenger(Observation now, PassengerView person)
        {
            bool isNew = person.PersonId != _shownPerson;
            int first = isNew ? 0 : _shownFacts;
            _shownPerson = person.PersonId;
            _shownFacts = person.Facts.Count;
            FactRef? last = null;
            for (int i = first; i < person.Facts.Count; i++)
            {
                Fact fact = person.Facts[i];
                if (last == null || last.Value.Source != fact.Ref.Source || (fact.Ref.Source == FactSource.Document && last.Value.Index != fact.Ref.Index))
                {
                    ShowHeading(now, person, fact.Ref);
                }

                last = fact.Ref;
                Console.WriteLine("  " + ("f" + i).PadRight(LabelWidth) + LineFor(now, person, fact));
            }

            for (int i = 0; i < person.Citations.Count; i++)
            {
                Citation citation = person.Citations[i];
                Console.WriteLine("  " + _text.NameOf(GameWord.Citation) + " " + i + ": " + Known(citation.First) +
                    (citation.Second == null ? "" : " | " + Known(citation.Second.Value)));
                Console.WriteLine("    " + _text.Claim(now, citation.First, citation.Second));
            }

            TextLine Known(FactRef reference) =>
                _text.Detail(reference.Source == FactSource.Rulebook ? now.Desk.Rulebook[reference.Index] : person.Find(reference)!);
        }

        private void ShowHeading(Observation now, PassengerView person, FactRef first)
        {
            Console.WriteLine(" " + first.Source switch
            {
                FactSource.Document => _text.NameOf(person.Documents[first.Index].Kind),
                FactSource.Answer => first.Index == 0 ? "They say" : "Answers",
                _ => first.Source.ToString(),
            });
            if (first.Source == FactSource.Plate)
            {
                ShowPlaces(person.Plate!);
            }
            else if (first.Source == FactSource.Answer && first.Index == 0)
            {
                Console.WriteLine("  " + "".PadRight(LabelWidth) + "\"" + _text.Greeting(now, person.PersonId) + "\"");
            }
        }

        private string LineFor(Observation now, PassengerView person, Fact fact)
        {
            if (fact.Ref.Source == FactSource.Answer)
            {
                TextLine said = fact.Ref.Index == 0 ? _text.Statement(now, person.PersonId, new[] { fact })[0] : _text.Reply(now, person.PersonId, fact);
                return "\"" + said + "\"";
            }

            return _text.Detail(fact) + (fact.Ref.Field == FactField.Serial ? " (digits add up to " + DigitSum(fact.Value.Number) + ")" : "");
        }

        private void ShowResult(CaseResult result)
        {
            CaseSummary summary = _text.Summary(result);
            Console.WriteLine("  " + summary.Headline);
            foreach (CaseFinding finding in summary.Findings)
            {
                Console.WriteLine("    " + finding.Label + ". " + finding.What);
                Console.WriteLine("      " + finding.Rule);
            }

            foreach (TextLine earned in summary.Earned)
            {
                Console.WriteLine("    " + earned);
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

        private static int DigitSum(int number) => number.ToString(CultureInfo.InvariantCulture).Sum(c => c - '0');
    }
}
