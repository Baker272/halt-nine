#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>The desk while the train is in: papers, tools, proof and stamps.</summary>
    internal static class DeskPhase
    {
        private const int MostSlices = 1000;

        public static readonly Verdict[] Stamps = { Verdict.Pass, Verdict.Refuse, Verdict.Detain, Verdict.Settle, Verdict.Seal };

        public static PhaseContent Build(IDesk desk)
        {
            var content = new PhaseContent { Docked = RulebookPage(desk) };
            if (desk.Now.Desk.Passenger is { } person)
            {
                AddPassenger(desk, person, content);
            }
            else
            {
                AddPlatform(desk, content);
            }

            return content;
        }

        public static Page RulebookPage(IDesk desk) => new Page(Pages.Rules, desk.Words.Rulebook, () => Rulebook(desk), Signs.Get("tool_rulebook"));

        private static void AddPlatform(IDesk desk, PhaseContent content)
        {
            DeskView now = desk.Now.Desk;
            int left = now.PassengersOnTrain - now.PassengersCalled;
            bool canCall = left > 0 && now.Pressure >= now.Costs.Call;
            string text = now.PassengersCalled == 0 ? desk.Words.TrainIsIn(now.PassengersOnTrain)
                : left > 0 && !canCall ? desk.Words.NoSteam : desk.Words.WaitingFor(left);
            content.Pages.Add(new Page("platform", desk.Words.PhaseName(desk.Now.Phase), () =>
                Make.Box("sheet").Holding(Make.Text(desk.Words.PhaseName(desk.Now.Phase), "sheet-title"), Make.Text(text, "body"))));
            if (canCall)
            {
                content.Controls.Add(Make.Button(desk.Words.Call(now.PassengersCalled), () => desk.Do(new CallNextPassenger()), "main"));
            }

            // Leaving someone unchecked is allowed, but it should not be the big button.
            content.Controls.Add(Make.Button(desk.Words.SendTrain, () => desk.Do(new SendTrain()), canCall ? "quiet" : "main"));
        }

        private static void AddPassenger(IDesk desk, PassengerView person, PhaseContent content)
        {
            Words words = desk.Words;
            foreach (DocumentView paper in person.Documents)
            {
                content.Pages.Add(new Page(
                    Pages.OfPaper(paper.Index), words.PageTitle(paper.Kind), () => FactViews.Sheet(desk, words.PageTitle(paper.Kind), paper.Facts)));
            }

            content.Pages.Add(new Page(Pages.Said, words.Said, () => Said(desk, person)));
            content.Pages.Add(new Page(Pages.Face, words.Face, () => FactViews.Sheet(desk, words.Face, person.Face)));
            if (person.Weight != null)
            {
                content.Pages.Add(new Page(
                    Pages.Scale, words.Scale, () => FactViews.Sheet(desk, words.Scale, person.Facts.Where(f => f.Ref.Source == FactSource.Scale)), Signs.Get("tool_weigh")));
            }

            if (person.Bag.Opened != null || person.Bag.Items.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Bag, words.Bag, () => Bag(desk, person.Bag), Signs.Get("tool_open_bag")));
            }

            if (person.Plate != null)
            {
                content.Pages.Add(new Page(Pages.Plate, words.Plate, () => Plate(desk, person.Plate), Signs.Get("tool_xray")));
            }

            content.Strip = Thread(desk, person);
            content.Controls.Add(Tools(desk, person));
            content.Controls.Add(StampRow(desk));
        }

        private static VisualElement Said(IDesk desk, PassengerView person)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Said, "sheet-title"));
            foreach (Fact fact in person.Statement)
            {
                sheet.Add(FactViews.Sentence(desk, fact, desk.Words.Say(fact)));
            }

            foreach (QuestionView question in person.Questions)
            {
                sheet.Add(Make.Box("question").Holding(
                    Make.Text(Describe(desk, person, question.First), "small"),
                    Make.Text(Describe(desk, person, question.Second), "small"),
                    Make.Text(desk.Words.Value(question.Answer), "body")));
            }

            return sheet;
        }

        private static VisualElement Bag(IDesk desk, BagView bag)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Bag, "sheet-title"));
            if (bag.Items.Count == 0)
            {
                sheet.Add(Make.Text(desk.Words.NothingInTheBag, "body"));
            }

            VisualElement fields = Make.Box("fields");
            foreach (BagItemView item in bag.Items)
            {
                fields.Add(FactViews.Field(desk, item.Fact));
            }

            sheet.Add(fields);
            return sheet;
        }

        private static VisualElement Plate(IDesk desk, PlateView plate)
        {
            var slider = new SliceBar(desk.View.Slice, MostSlices, desk.LookThrough);
            VisualElement row = Make.Box("slices").Holding(
                Make.Button(desk.Words.AllSlices, () => desk.Change(view => view.Slice = -1), "small-button").When(desk.View.Slice < 0, "armed"),
                slider);
            VisualElement fields = Make.Box("fields");
            foreach (Fact shadow in plate.Shadows)
            {
                fields.Add(FactViews.Field(desk, shadow));
            }

            return Make.Box("sheet").Holding(Make.Text(desk.Words.Plate, "sheet-title"), row, fields);
        }

        private static VisualElement Rulebook(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet", "book").Holding(Make.Text(desk.Words.Rulebook, "sheet-title"));
            foreach ((string title, IReadOnlyList<Fact> lines) in desk.Words.Chapters(desk.Now.Desk.Rulebook))
            {
                sheet.Add(Make.Text(title, "chapter"));
                foreach (Fact line in lines)
                {
                    sheet.Add(FactViews.Sentence(desk, line, desk.Words.Line(line)));
                }
            }

            return sheet;
        }

        /// <summary>What the player holds against each other, and the proof written down so far.</summary>
        private static VisualElement Thread(IDesk desk, PassengerView person)
        {
            ViewState view = desk.View;
            VisualElement strip = Make.Box("thread");
            for (int i = 0; i < person.Citations.Count; i++)
            {
                int index = i;
                Citation proof = person.Citations[i];
                string text = Describe(desk, person, proof.First) + (proof.Second is { } second ? "  /  " + Describe(desk, person, second) : "");
                strip.Add(Make.Tap(() => desk.Do(new Withdraw(index)), "proof").Holding(
                    Make.Sign(Signs.Get("tool_cite"), "proof-sign"), Make.Text(text, "small", "grow"), Make.Text("x", "proof-close")));
            }

            if (view.IsPrying)
            {
                strip.Add(Make.Text(desk.Words.PryHint, "hint"));
                return strip;
            }

            if (view.Stamp is { } stamp)
            {
                strip.Add(Make.Text(desk.Words.StampAgain(stamp), "hint"));
                return strip;
            }

            if (view.First == null)
            {
                strip.Add(Make.Text(desk.Words.PickFirst, "hint"));
                return strip;
            }

            string held = Describe(desk, person, view.First.Value);
            strip.Add(Make.Text(view.Second is { } other ? held + "  /  " + Describe(desk, person, other) : held, "held"));
            VisualElement actions = Make.Box("row");
            if (view.Second is { } against)
            {
                FactRef first = view.First.Value;
                actions.Add(Action(desk.Words.Ask, desk.Now.Desk.Costs.Ask, "tool_ask", () => desk.Do(new Ask(first, against))));
            }
            else
            {
                actions.Add(Make.Text(desk.Words.PickSecond, "small", "grow"));
            }

            actions.Add(Action(desk.Words.Prove, 0, "tool_cite", () => desk.Do(new Cite(view.First.Value, view.Second))));
            strip.Add(actions);
            return strip;
        }

        private static string Describe(IDesk desk, PassengerView person, FactRef reference)
        {
            Fact? fact = person.Find(reference) ?? FindLine(desk, reference);
            return fact == null ? "" : desk.Words.Short(fact);
        }

        private static Fact? FindLine(IDesk desk, FactRef reference) =>
            reference.Source == FactSource.Rulebook && reference.Index < desk.Now.Desk.Rulebook.Count ? desk.Now.Desk.Rulebook[reference.Index] : null;

        private static VisualElement Action(string text, int cost, string sign, System.Action tapped)
        {
            VisualElement button = Make.Tap(tapped, "button", "action").Holding(Make.Sign(Signs.Get(sign), "action-sign"), Make.Text(text, "button-text"));
            if (cost > 0)
            {
                button.Add(Cost(cost));
            }

            return button;
        }

        private static VisualElement Cost(int cost) => Make.Text(cost.ToString(System.Globalization.CultureInfo.InvariantCulture), "cost");

        private static VisualElement Tools(IDesk desk, PassengerView person)
        {
            DeskCosts costs = desk.Now.Desk.Costs;
            Words words = desk.Words;

            // The Observation does not say how old a plate is, so after a cut a new one is always on offer.
            bool plateIsNew = person.Plate == null || person.Bag.Cuts.Count > 0;
            return Make.Box("row", "tools").Holding(
                Tool(words.Weigh, costs.Weigh, "tool_weigh", person.Weight == null, false, () => desk.Do(new Weigh())),
                Tool(words.Open, costs.OpenBag, "tool_open_bag", person.Bag.Opened == null, false, () => desk.Do(new OpenBag())),
                Tool(words.XRay, costs.XRay, "tool_xray", plateIsNew, false, () => desk.Do(new TakeXRay())),
                Tool(words.Pry, costs.Cut, "tool_pry", true, desk.View.IsPrying, () => PickUpPryBar(desk)));

            VisualElement Tool(string text, int cost, string sign, bool isNew, bool isHeld, System.Action tapped)
            {
                bool isAffordable = desk.Now.Desk.Pressure >= cost;
                return Make.Tap(tapped, "tool").When(!isNew || !isAffordable, "spent").When(isHeld, "armed").Holding(
                    Make.Sign(Signs.Get(sign), "tool-sign"),
                    Make.Text(text, "tool-text"),
                    isNew ? Cost(cost) : Make.Box());
            }
        }

        private static VisualElement StampRow(IDesk desk)
        {
            VisualElement row = Make.Box("row", "stamps");
            foreach (Verdict verdict in Stamps)
            {
                string name = verdict.ToString().ToLowerInvariant();
                row.Add(Make.Tap(() => Press(desk, verdict), "stamp", "stamp-" + name).When(desk.View.Stamp == verdict, "raised").Holding(
                    Make.Sign(Signs.Get("stamp_" + name), "stamp-sign"), Make.Text(desk.Words.StampName(verdict), "stamp-text")));
            }

            return row;
        }

        /// <summary>Takes the pry bar in hand, or puts it back.</summary>
        public static void PickUpPryBar(IDesk desk) => desk.Change(view =>
        {
            bool take = !view.IsPrying;
            view.LetGo();
            view.IsPrying = take;
        });

        /// <summary>The first tap picks the stamp up, the second one brings it down.</summary>
        public static void Press(IDesk desk, Verdict verdict)
        {
            if (desk.View.Stamp == verdict)
            {
                desk.Do(new Stamp(verdict));
                return;
            }

            desk.Change(view =>
            {
                view.LetGo();
                view.Stamp = verdict;
            });
        }
    }
}
