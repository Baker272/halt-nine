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
            IReadOnlyList<Fact> lines = now.Desk.Rulebook;
            for (int i = 0; i < lines.Count; i++)
            {
                Console.WriteLine("  " + ("r" + i).PadRight(LabelWidth) + Describe(lines[i]));
            }
        }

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
            BagWeighed weighed => "The scale shows " + Value(weighed.Weight.Value) + ". " + Paid(weighed),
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
            FactRef? last = null;
            for (int i = 0; i < person.Facts.Count; i++)
            {
                Fact fact = person.Facts[i];
                if (last == null || last.Value.Source != fact.Ref.Source || (fact.Ref.Source == FactSource.Document && last.Value.Index != fact.Ref.Index))
                {
                    Console.WriteLine(" " + Heading(person, fact.Ref));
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
            string.Concat(result.Tells.Select(t => "\n    " + (t.WasFound ? "Found: " : "Missed: ") + Words(t.Kind.ToString()) + ". " +
                Describe(t.Fact) + (t.Against.Count == 0 ? "" : " against " + Describe(t.Against[0]))));

        private string Describe(Fact fact) =>
            Words(fact.Ref.Field.ToString()) + (fact.Subject.Length == 0 ? "" : " of " + SubjectOf(fact)) + ": " + Value(fact.Value);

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
