#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.World;
using Calendar = Halt.Core.World.Calendar;

namespace HaltNine.Booth
{
    /// <summary>
    /// Every word on the screen, in one place. This stands in until GameText from W9 is merged, and
    /// then the sentences go away from here. Nothing else in the scene writes text.
    /// </summary>
    internal sealed class Words
    {
        private static readonly string[] Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        private readonly WorldDefinition _world;

        public Words(WorldDefinition world)
        {
            _world = world;
        }

        // Flow.
        public string Dawn(int day) => "Day " + day;

        public string Bulletin(long duty) => "The Board wants " + Number(duty) + " today. Pick a seal to help you, if you like, then let the train in.";

        public string TakenSeal => "The seal is on the rack. Let the train in when you are ready.";

        public string OpenPlatform => "Let the train in";

        public string TrainIsIn(int passengers) => passengers + " passengers are on the train. Call the first one to your window.";

        public string WaitingFor(int left) => left == 0
            ? "Everyone has been seen. The train can go."
            : left == 1 ? "One more passenger is waiting." : left + " more passengers are waiting.";

        public string NoSteam => "There is not enough steam left to call anyone else.";

        public string Call(int called) => called == 0 ? "Call the first passenger" : "Call the next passenger";

        public string SendTrain => "Send the train off";

        public string GoOn => "Go on";

        public string NextDay => "Sleep until tomorrow";

        public string NewRun => "Start a new run";

        public string DayDone(int day) => "Day " + day + " is done";

        public string DutyResult(long total, long duty) => total >= duty
            ? "The Board made " + Number(total) + " of " + Number(duty) + ". The line is content."
            : "The Board made " + Number(total) + " of " + Number(duty) + ". The line has made a note of it.";

        public string RunOver => "The last train of the season has gone.";

        public string PhaseName(Phase phase) => phase switch
        {
            Phase.Dawn => "Dawn",
            Phase.Train => "Train at the platform",
            Phase.Board => "The Board",
            _ => "Evening",
        };

        // Pages.
        public string Pressure => "Steam";

        public string Face => "Face";

        public string Said => "Says";

        public string Scale => "Scale";

        public string Bag => "Bag";

        public string Plate => "X-ray";

        public string Rulebook => "Rulebook";

        public string Patterns => "What scores";

        public string Seals => "Seals";

        public string Evidence => "Evidence";

        public string Maths => "The maths";

        public string Results => "Today";

        public string PageTitle(DocumentKind kind) => kind switch
        {
            DocumentKind.Passport => "Passport",
            DocumentKind.TransitCard => "Transit card",
            DocumentKind.WorkOrder => "Work order",
            DocumentKind.InvitationLetter => "Invitation",
            DocumentKind.FreightWaybill => "Waybill",
            _ => "Medical slip",
        };

        public string NothingInTheBag => "Nothing to see in it yet.";

        public string AllSlices => "Whole depth";

        // Options.
        public string Options => "Options";

        public string TextSize => "Text size";

        public string Motion => "Motion and light";

        public string ReducedMotion => "Less motion";

        public string NoFlash => "No flashes";

        public string Run => "This run";

        public string ReallyNewRun => "This ends the run you are in. Tap again to start over.";

        public string Close => "Close";

        // The desk.
        public string Weigh => "Weigh";

        public string Open => "Open";

        public string XRay => "X-ray";

        public string Pry => "Pry";

        public string PryHint => "Tap the bag where you want to pry it open.";

        public string Ask => "Ask about it";

        public string Prove => "Mark as proof";

        public string PickSecond => "Now tap what it does not fit with, or mark it alone.";

        public string PickFirst => "Tap two details that do not fit together.";

        public string Proof => "Proof";

        public string StampName(Verdict verdict) => verdict switch
        {
            Verdict.Pass => "Pass",
            Verdict.Refuse => "Refuse",
            Verdict.Detain => "Detain",
            Verdict.Settle => "Settle",
            _ => "Seal",
        };

        public string StampAgain(Verdict verdict) => verdict switch
        {
            Verdict.Pass => "Let them travel on. Tap again to stamp.",
            Verdict.Refuse => "Send them back. Tap again to stamp.",
            Verdict.Detain => "Keep them here for the guards. Tap again to stamp.",
            Verdict.Settle => "Give them a home at the Halt. Tap again to stamp.",
            _ => "Drop the shutter. Only for what is not human. Tap again to stamp.",
        };

        // Results.
        public string Verdicts(CaseResult result) => result.Verdict == null
            ? "Not checked"
            : result.WasRight ? "Right call" : "Wrong call";

        public string Because(CaseResult result)
        {
            string stamp = result.Verdict is { } verdict ? StampName(verdict) : "";
            if (result.Tells.Count == 0)
            {
                return result.WasRight
                    ? result.Name + " had nothing to hide, and is on the way."
                    : result.Verdict == null
                        ? result.Name + " had nothing to hide, and went on without a stamp."
                        : result.Name + " had nothing to hide. Pass was the right stamp.";
            }

            return result.WasRight
                ? stamp + " was the right stamp for " + result.Name + "."
                : result.Name + " should have had the stamp " + StampName(result.RightVerdict) + ".";
        }

        public string RuleBehind(CaseResult result) => result.WasRight || result.Decisive == null ? "" : "Rulebook: " + Line(result.Decisive.Rule);

        public string Found => "Found";

        public string Missed => "Missed";

        public string Earned => "Earned";

        public string TellName(TellKind kind) => kind switch
        {
            TellKind.Expired => "The paper has run out",
            TellKind.IssuedOnClosedDay => "It was issued on a day the office is closed",
            TellKind.WrongSealShape => "The seal has the wrong shape",
            TellKind.PhotoMismatch => "The photo shows somebody else",
            TellKind.BadSerial => "The serial number does not add up",
            TellKind.NotOnThisLine => "That town is not on this line",
            TellKind.NameSpelledTwoWays => "The name is spelled in two ways",
            TellKind.MissingDocument => "A paper is missing",
            TellKind.PapersDisagree => "Two papers do not agree",
            TellKind.WeightMismatch => "The weight is not what the waybill says",
            TellKind.SomethingHidden => "Something was in a hiding place",
            TellKind.ForbiddenGoods => "There were forbidden goods in the bag",
            TellKind.LeanMismatch => "The bag leaned the wrong way",
            TellKind.WrongStay => "No paper backs how long they said they stay",
            TellKind.WrongLandmark => "They named the wrong sight for that town",
            TellKind.WrongOrigin => "No paper backs where they said they boarded",
            TellKind.WrongPurpose => "No paper backs why they said they travel",
            _ => "No paper backs where they said they are going",
        };

        /// <summary>Which details give the thing away, and where they were.</summary>
        public string TellPlaces(Tell tell)
        {
            string first = Where(tell.Fact) + ": " + Value(tell.Fact);
            return tell.Against.Count == 0 ? first : first + ".  " + Where(tell.Against[0]) + ": " + Value(tell.Against[0]);
        }

        // Facts.
        public string Label(Fact fact) => fact.Ref.Source switch
        {
            FactSource.Scale when fact.Ref.Index == 1 => "Expected " + FieldName(fact.Ref.Field).ToLowerInvariant(),
            FactSource.Plate => Capital(fact.Subject.Replace('_', ' ')),
            FactSource.Answer when fact.Ref.Field == FactField.Reply => "Answer",
            _ => FieldName(fact.Ref.Field),
        };

        /// <summary>The fact in a few words, for the thread and the list of proof.</summary>
        public string Short(Fact fact) => fact.Ref.Source == FactSource.Rulebook ? Line(fact) : Where(fact) + ": " + Value(fact);

        public string Value(Fact fact) => fact.Ref.Source == FactSource.Plate
            ? (fact.Value.Number == 0 ? "Empty" : "Something is in it")
            : Value(fact.Value) + (fact.Ref.Field == FactField.Serial ? "  (digits add up to " + DigitSum(fact.Value.Number) + ")" : "");

        /// <summary>One line of the rulebook as a sentence.</summary>
        public string Line(Fact line)
        {
            string value = Value(line.Value);
            string about = line.Subject.Length > 0 ? _world.NameOf(line.Subject) : "";
            return line.Ref.Field switch
            {
                FactField.Today => "Today is " + value + ".",
                FactField.RequiredDocument => "Everyone needs a " + PageTitle((DocumentKind)line.Value.Number).ToLowerInvariant() + ".",
                FactField.SealShape => "The seal of " + about + " is " + value + ".",
                FactField.ClosedOn => "The office of " + about + " is closed on " + value + "s.",
                FactField.SerialMultiple => "Serial digits from " + about + " add up to a multiple of " + value + ".",
                FactField.GraceDays => line.Value.Number == 0
                    ? "Passports of " + about + " end on their date."
                    : "Passports of " + about + " stay good for " + value + " after their date.",
                FactField.Stop => value + " is a stop on this line.",
                FactField.Landmark => about + " is known for " + value + ".",
                FactField.FreeToChange => "The " + value.ToLowerInvariant() + " may differ from the photo.",
                FactField.HeightAllowance => "A height may be off by up to " + value + ".",
                FactField.WeightAllowance => "A weight may be off by up to " + value + ".",
                FactField.LeanAllowance => "A lean may be off by up to " + value + ".",
                FactField.ShadowAllowance => "Hiding places have to be empty.",
                FactField.StampOrder => line.Value.Number == (int)Verdict.Refuse
                    ? "Refuse is the milder stamp."
                    : "Detain is the stricter stamp. The strictest one that fits counts.",
                FactField.StampForPapers => "Faulty papers: " + value + ".",
                FactField.StampForStory => "A false story: " + value + ".",
                FactField.PapersToBackAStory => "A story is true when at least " + value + " paper backs it.",
                FactField.StampForIdentity => "A photo of somebody else: " + value + ".",
                FactField.StampForHiding => "Anything hidden, or weight nobody can explain: " + value + ".",
                FactField.StampForClassA => "Class A goods: " + value + ".",
                FactField.StampForClassB => "Class B goods: " + value + ".",
                FactField.ForbiddenClassA => Capital(value) + " is forbidden, class A.",
                FactField.ForbiddenClassB => Capital(value) + " is forbidden, class B.",
                _ => FieldName(line.Ref.Field) + ": " + value,
            };
        }

        /// <summary>The chapters of the rulebook, in the order someone at the desk needs them.</summary>
        public IReadOnlyList<(string Title, IReadOnlyList<Fact> Lines)> Chapters(IReadOnlyList<Fact> rulebook)
        {
            var chapters = new List<(string, IReadOnlyList<Fact>)>
            {
                ("Today", Pick(FactField.Today, FactField.RequiredDocument)),
                ("Which stamp", rulebook.Where(l => l.Ref.Field >= FactField.StampForPapers && l.Ref.Field <= FactField.StampOrder).ToList()),
            };
            foreach (IGrouping<string, Fact> region in rulebook.Where(l => l.Ref.Field == FactField.SealShape).GroupBy(l => l.Subject))
            {
                chapters.Add((_world.NameOf(region.Key), rulebook.Where(l => l.Subject == region.Key).ToList()));
            }

            chapters.Add(("Towns on the line", Pick(FactField.Stop, FactField.Landmark)));
            chapters.Add(("What may differ", Pick(FactField.FreeToChange, FactField.HeightAllowance, FactField.WeightAllowance, FactField.LeanAllowance, FactField.ShadowAllowance)));
            chapters.Add(("Forbidden goods", Pick(FactField.ForbiddenClassA).Concat(Pick(FactField.ForbiddenClassB)).ToList()));
            return chapters;

            List<Fact> Pick(params FactField[] fields) => rulebook.Where(l => fields.Contains(l.Ref.Field)).ToList();
        }

        /// <summary>What the passenger says for one stated fact.</summary>
        public string Say(Fact fact)
        {
            string value = Value(fact.Value);
            return fact.Ref.Field switch
            {
                FactField.Destination => "I am going to " + value + ".",
                FactField.Landmark => "I want to see " + value + ".",
                FactField.StayDays => "I am staying for " + value + ".",
                FactField.Purpose => "I am travelling for " + value + ".",
                FactField.BoardedAt => "I got on at " + value + ".",
                _ => value,
            };
        }

        // The Board.
        public string SuitName(Suit suit) => suit.ToString();

        public string PatternName(PatternKind kind) => kind switch
        {
            PatternKind.ThroughLine => "Through Line",
            PatternKind.CleanSheet => "Clean Sheet",
            _ => kind.ToString(),
        };

        public string PatternShape(PatternKind kind) => kind switch
        {
            PatternKind.Trio => "3 of a kind side by side",
            PatternKind.Quad => "4 of a kind side by side",
            PatternKind.ThroughLine => "a full row of one kind",
            PatternKind.Stack => "a full column of one kind",
            PatternKind.Slant => "3 of a kind on a diagonal",
            PatternKind.CleanSheet => "a row with all five kinds",
            _ => "a plus of 5 of a kind",
        };

        public string PatternWorth(PatternValue value) => "+" + value.Proof + " Proof, +" + value.Weight + " Weight";

        public string Scoring => "Every flap in a pattern adds its number to the Proof. The score is Proof times Weight. Without a pattern only the highest number counts.";

        public string PinHint(int pins, int evidence) => evidence == 0
            ? "Pull the lever. Three of a kind in a row is where scores begin."
            : "Tap a piece of Evidence, choose what it proves, then tap a place on the Board. Up to " + pins + " for each pull.";

        public string FlipHint => "Tap the flaps you want to keep, then flip the others. Or take the score.";

        public string Closed(bool met) => met
            ? "The duty is met. You may put one piece of Evidence into your pool for good."
            : "No pulls are left. You may put one piece of Evidence into your pool for good.";

        public string Pull(int number, int of) => "Pull the lever  " + number + "/" + of;

        public string Flip(int left) => "Flip the rest  " + left + " left";

        public string TakeScore(Score score) => "Take " + score;

        public string LeaveBoard => "Leave the Board";

        public string FileIt => "Put it in the pool";

        public string FileAs => "It proves";

        public string TrueSuit(int bonus) => "true, +" + bonus;

        public string Duty => "Duty";

        public string ScoreSoFar => "Made";

        public string RightNow(Score score) => "Worth " + score + " right now";

        public string StepName(ScoreStep step, Func<string, string> sealName) => step.Kind switch
        {
            ScoreStepKind.Pattern => PatternName(step.Pattern!.Value),
            ScoreStepKind.Flap => "Flap",
            ScoreStepKind.HighestFlap => "No pattern, so the highest flap",
            _ => sealName(step.SealId!),
        };

        public string StepAdds(ScoreStep step)
        {
            if (step.Kind == ScoreStepKind.Multiplier)
            {
                return "x" + (step.Multiplier / 1000m).ToString("0.###", CultureInfo.InvariantCulture);
            }

            string proof = step.Proof > 0 ? "+" + step.Proof + " Proof" : "";
            string weight = step.Weight > 0 ? "+" + step.Weight + " Weight" : "";
            return proof.Length > 0 && weight.Length > 0 ? proof + ", " + weight : proof + weight;
        }

        public string StepTotal(ScoreStep step) => step.ProofAfter + " x " + step.WeightAfter + " = " + step.TotalAfter;

        public string PullTitle(int number, Score score) => "Pull " + number + ": " + score;

        /// <summary>Why something cannot be done right now.</summary>
        public string WhyNot(Rejection rejection) => rejection switch
        {
            Rejection.NotEnoughPressure => "Not enough steam left for that.",
            Rejection.NothingNew => "That would show nothing new.",
            Rejection.NothingToCut => "The pry bar finds nothing solid there.",
            Rejection.NotComparable => "Those two are about different things.",
            Rejection.TooManyCitations => "Two pieces of proof are the most. Take one back first.",
            Rejection.NoPinsLeft => "No more pins for this pull.",
            Rejection.AlreadyPinned => "That Evidence is on the Board already.",
            Rejection.CellIsTaken => "Something is pinned there already.",
            Rejection.NoReflipsLeft => "No flips are left. Take the score.",
            Rejection.NothingToFlip => "Every flap is kept, so nothing would flip.",
            Rejection.SomeoneIsWaiting => "Someone is still at the window.",
            Rejection.UnknownFact => "You have not found that yet.",
            _ => "That does not work right now.",
        };

        public string Number(long number) => number.ToString("#,0", CultureInfo.InvariantCulture);

        private string Where(Fact fact) => fact.Ref.Source switch
        {
            FactSource.Rulebook => "Rulebook, " + FieldName(fact.Ref.Field).ToLowerInvariant(),
            FactSource.Plate => "X-ray, " + fact.Subject.Replace('_', ' '),
            FactSource.Bag => "In the bag",
            FactSource.Face => "Face, " + FieldName(fact.Ref.Field).ToLowerInvariant(),
            FactSource.Answer => "Said, " + FieldName(fact.Ref.Field).ToLowerInvariant(),
            _ => Label(fact),
        };

        private string Value(FactValue value) => value.Kind switch
        {
            FactKind.Date => Weekdays[Calendar.WeekdayOf(value.Number)].Substring(0, 3) + " " + Calendar.DayOfMonth(value.Number) + "." +
                Calendar.MonthOf(value.Number) + "." + Calendar.YearOf(value.Number),
            FactKind.Weekday => Weekdays[value.Number],
            FactKind.Weight => Number(value.Number) + " g",
            FactKind.Days => value.Number == 1 ? "1 day" : value.Number + " days",
            FactKind.Height => value.Number + " cm",
            FactKind.Number => value.Number.ToString(CultureInfo.InvariantCulture),
            FactKind.Name => value.Text,
            FactKind.SideLean => value.Number == 0 ? "level" : Number(Math.Abs(value.Number)) + " g to the " + (value.Number > 0 ? "right" : "left"),
            FactKind.DepthLean => value.Number == 0 ? "level" : Number(Math.Abs(value.Number)) + " g to the " + (value.Number > 0 ? "back" : "front"),
            FactKind.Field => FieldName((FactField)value.Number),
            FactKind.Verdict => StampName((Verdict)value.Number),
            FactKind.Document => PageTitle((DocumentKind)value.Number),
            FactKind.Reply => (Reply)value.Number switch
            {
                Reply.NothingToExplain => "\"Those say the same, don't they?\"",
                Reply.GoodReason => "\"There is a good reason for that.\"",
                _ => "They look away and say nothing.",
            },
            _ => _world.NameOf(value.Text),
        };

        private static string FieldName(FactField field) => field switch
        {
            FactField.SealShape => "Seal",
            FactField.StayDays => "Stay",
            FactField.BoardedAt => "Boarded at",
            FactField.SideLean => "Side lean",
            FactField.DepthLean => "Depth lean",
            FactField.Purpose => "Reason",
            FactField.Goods => "Thing",
            _ => field.ToString(),
        };

        private static int DigitSum(int number) => number.ToString(CultureInfo.InvariantCulture).Sum(c => c - '0');

        private static string Capital(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }
}
