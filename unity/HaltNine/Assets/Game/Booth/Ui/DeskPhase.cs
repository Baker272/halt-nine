#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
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

        public static Page RulebookPage(IDesk desk) => new Page(Pages.Rules, desk.Words.Ui("page.rules"), () => Rulebook(desk), Signs.Get("tool_rulebook"));

        private static void AddPlatform(IDesk desk, PhaseContent content)
        {
            DeskView now = desk.Now.Desk;
            int left = now.PassengersOnTrain - now.PassengersCalled;
            bool canCall = left > 0 && now.Pressure >= now.Costs.Call;
            string text = now.PassengersCalled == 0 ? "platform.all"
                : left > 0 && !canCall ? "platform.no_pressure" : left == 0 ? "platform.zero" : left == 1 ? "platform.one" : "platform.many";
            content.Pages.Add(new Page("platform", desk.Words.Ui("page.platform"), () =>
            {
                VisualElement sheet = Make.Box("sheet").Holding(
                    Make.Text(desk.Words.Ui("page.platform"), "sheet-title", "tab-title"), Make.Text(desk.Words.Ui(text, ("number", left)), "body"));
                if (now.Tally is { } tally)
                {
                    sheet.Add(Make.Text(desk.Words.Game.Tally(tally).ToString(), "body"));
                }

                return sheet;
            }));
            if (canCall)
            {
                content.Controls.Add(Make.Button(desk.Words.Ui(now.PassengersCalled == 0 ? "call.first" : "call.next"), () => desk.Do(new CallNextPassenger()), "main"));
            }

            // Leaving someone unchecked is allowed, but it should not be the big button.
            string send = !desk.View.IsSendingTrain || left == 0 ? "send_train" : left == 1 ? "send_train.again.one" : "send_train.again.many";
            content.Controls.Add(Make.Button(desk.Words.Ui(send, ("number", left)), () => SendOff(desk), canCall && !desk.View.IsSendingTrain ? "quiet" : "main"));
        }

        private static void AddPassenger(IDesk desk, PassengerView person, PhaseContent content)
        {
            Words words = desk.Words;
            foreach (DocumentView paper in person.Documents)
            {
                content.Pages.Add(new Page(
                    Pages.OfPaper(paper.Index), words.Game.NameOf(paper.Kind), () => FactViews.Sheet(desk, words.Game.NameOf(paper.Kind), paper.Facts, "paper-" + paper.Kind.ToString().ToLowerInvariant())));
            }

            content.Pages.Add(new Page(Pages.Said, words.Ui("page.said"), () => Said(desk, person)));
            content.Pages.Add(new Page(Pages.Face, words.Ui("page.face"), () => FactViews.Sheet(desk, words.Ui("page.face"), person.Face)));
            if (person.Weight != null)
            {
                content.Pages.Add(new Page(
                    Pages.Scale, words.Ui("page.scale"), () => Scale(desk, person), Signs.Get("tool_weigh")));
            }

            if (person.Bag.Opened != null || person.Bag.Items.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Bag, words.Ui("page.bag"), () => Bag(desk, person.Bag), Signs.Get("tool_open_bag")));
            }

            if (person.Plate != null)
            {
                content.Pages.Add(new Page(Pages.Plate, words.Ui("page.plate"), () => Plate(desk, person.Plate), Signs.Get("tool_xray")));
            }

            content.Claims = Claims(desk, person);
            content.Strip = Thread(desk, person);
            content.Controls.Add(Tools(desk, person));
            content.Controls.Add(StampRow(desk));
        }

        private static VisualElement Said(IDesk desk, PassengerView person)
        {
            GameText text = desk.Words.Game;
            VisualElement sheet = Make.Box("sheet").Holding(
                Make.Text(desk.Words.Ui("page.said"), "sheet-title", "tab-title"), Make.Text(text.Greeting(desk.Now, person.PersonId).ToString(), "quote"));
            foreach (TextLine line in text.Statement(desk.Now, person.PersonId, person.Statement))
            {
                sheet.Add(FactViews.Sentence(desk, line, "speech"));
            }

            foreach (QuestionView question in person.Questions)
            {
                sheet.Add(Make.Box("question").Holding(
                    Make.Text(Describe(desk, person, question.First), "small"),
                    Make.Text(Describe(desk, person, question.Second), "small"),
                    Make.Text(text.Reply(desk.Now, person.PersonId, question.Answer).ToString(), "quote")));
            }

            return sheet;
        }

        private static VisualElement Scale(IDesk desk, PassengerView person)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Ui("page.scale"), "sheet-title", "tab-title"));
            foreach (Fact fact in person.Facts.Where(f => f.Ref.Source == FactSource.Scale))
            {
                sheet.Add(FactViews.Sentence(desk, desk.Words.Game.Detail(fact)));
            }

            return sheet;
        }

        private static VisualElement Bag(IDesk desk, BagView bag)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Ui("page.bag"), "sheet-title", "tab-title"));
            if (bag.Items.Count == 0)
            {
                sheet.Add(Make.Text(desk.Words.Ui("bag.empty"), "body"));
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
                Make.Button(desk.Words.Ui("plate.all"), () => desk.Change(view => view.Slice = -1), "small-button").When(desk.View.Slice < 0, "armed"),
                slider);
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Ui("page.plate"), "sheet-title", "tab-title"), row);
            foreach (Fact shadow in plate.Shadows)
            {
                sheet.Add(FactViews.Sentence(desk, desk.Words.Game.Detail(shadow)));
            }

            return sheet;
        }

        private static VisualElement Rulebook(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet", "book").Holding(Make.Text(desk.Words.Ui("page.rules"), "sheet-title", "tab-title"));
            IReadOnlyList<RulebookSection> sections = desk.Words.Game.Rulebook(desk.Now.Desk.Rulebook);
            for (int i = 0; i < sections.Count; i++)
            {
                int chapter = i;
                RulebookSection section = sections[i];
                bool isOpen = desk.View.Chapters.Contains(i);
                sheet.Add(Make.Tap(
                    () => desk.Change(view =>
                    {
                        if (!view.Chapters.Remove(chapter))
                        {
                            view.Chapters.Add(chapter);
                        }
                    }),
                    "chapter-row").When(isOpen, "chapter-open").Holding(Make.Text(section.Title, "chapter-title")));
                if (!isOpen)
                {
                    continue;
                }

                if (section.Note != null)
                {
                    sheet.Add(Make.Text(section.Note, "small"));
                }

                foreach (TextLine line in section.Lines)
                {
                    sheet.Add(FactViews.Sentence(desk, line));
                }
            }

            return sheet;
        }

        private static VisualElement? Claims(IDesk desk, PassengerView person)
        {
            VisualElement claims = Make.Box("claims").Holding(
                Make.Text(desk.Words.Ui("claims.wrong", ("claims", desk.Words.Game.Claims(person).ToString())), "small", "claims-rule"));
            for (int i = 0; i < person.Citations.Count; i++)
            {
                int index = i;
                Citation proof = person.Citations[i];
                string text = desk.Words.Game.Claim(desk.Now, proof.First, proof.Second).ToString();
                claims.Add(Make.Tap(() => desk.Do(new Withdraw(index)), "proof").Holding(
                    Make.Sign(Signs.Get("tool_cite"), "proof-sign"), Make.Text(text, "small", "grow"), Make.Text("x", "proof-close")));
            }

            return person.Citations.Count == 0 ? null : claims;
        }

        /// <summary>What the player holds against each other, or what to do with the thing in hand.</summary>
        private static VisualElement Thread(IDesk desk, PassengerView person)
        {
            ViewState view = desk.View;
            VisualElement strip = Make.Box("thread");
            if (view.IsPrying)
            {
                strip.Add(Make.Text(desk.Words.Ui("pry.hint"), "hint"));
                return strip;
            }

            if (view.Stamp is { } stamp)
            {
                strip.Add(Make.Text(desk.Words.Ui("stamp.again", ("about", desk.Words.Game.About(stamp))), "hint"));
                if (person.Citations.Count == 0 && (stamp == Verdict.Refuse || stamp == Verdict.Detain))
                {
                    // Said when it matters, because a right stamp alone earns next to nothing.
                    strip.Add(Make.Text(desk.Words.Ui("stamp.no_claim"), "held", "no-claim"));
                }

                return strip;
            }

            if (view.First == null)
            {
                strip.Add(Make.Text(desk.Words.Ui("pick.first"), "hint"));
                return strip;
            }

            VisualElement held = Make.Box("held-row").Holding(Make.Text(Describe(desk, person, view.First.Value), "held"));
            if (view.Second is { } other)
            {
                held.Holding(new HangingThread(view.ThreadIsNew), Make.Text(Describe(desk, person, other), "held", "held-right"));
            }

            strip.Add(held);

            // What the claim would say, before anybody makes it. It says nothing about whether it is true.
            strip.Add(Make.Text(desk.Words.Game.Claim(desk.Now, view.First.Value, view.Second).ToString(), "small", "claim-says"));
            VisualElement actions = Make.Box("row");
            if (view.Second is { } against)
            {
                FactRef first = view.First.Value;
                actions.Add(Action(desk.Words.Ui("ask"), desk.Now.Desk.Costs.Ask, "tool_ask", () => desk.Do(new Ask(first, against))));
            }
            else
            {
                actions.Add(Make.Text(desk.Words.Ui("pick.second"), "small", "grow"));
            }

            actions.Add(Action(desk.Words.Ui("claim"), 0, "tool_cite", () => desk.Do(new Cite(view.First.Value, view.Second))));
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
            bool plateIsNew = person.Plate == null || person.Plate.AfterCuts != person.Bag.Cuts.Count;
            return Make.Box("row", "tools").Holding(
                Tool(words.Ui("tool.weigh"), costs.Weigh, "tool_weigh", DeskTool.Scale, person.Weight == null, false, () => desk.Do(new Weigh())),
                Tool(words.Ui("tool.open"), costs.OpenBag, "tool_open_bag", DeskTool.Bag, person.Bag.Opened == null, false, () => desk.Do(new OpenBag())),
                Tool(words.Ui("tool.xray"), costs.XRay, "tool_xray", DeskTool.XRay, plateIsNew, false, () => desk.Do(new TakeXRay())),
                Tool(words.Ui("tool.pry"), costs.Cut, "tool_pry", DeskTool.PryBar, true, desk.View.IsPrying, () => PickUpPryBar(desk)));

            VisualElement Tool(string text, int cost, string sign, string id, bool isNew, bool isHeld, System.Action tapped)
            {
                bool isAffordable = desk.Now.Desk.Pressure >= cost;
                return Make.Tap(tapped, "tool").When(!isNew || !isAffordable, "spent").When(isHeld, "armed").Holding(
                    Make.Sign(Signs.Get(sign), "tool-sign"),
                    Make.Text(text, "tool-text"),
                    isNew ? Cost(cost) : Make.Box()).Explained(desk, () => words.Game.AboutTool(id));
            }
        }

        private static VisualElement StampRow(IDesk desk)
        {
            VisualElement row = Make.Box("row", "stamps");
            foreach (Verdict verdict in Stamps)
            {
                string name = verdict.ToString().ToLowerInvariant();
                bool isInUse = IsInUse(desk, verdict);
                row.Add(Make.Tap(() => Press(desk, verdict), "stamp", "stamp-" + name)
                    .When(desk.View.Stamp == verdict, "raised")
                    .When(!isInUse, "locked")
                    .Holding(Make.Sign(Signs.Get("stamp_" + name), "stamp-sign"), Make.Text(desk.Words.Game.NameOf(verdict), "stamp-text"))
                    .Explained(desk, () => isInUse ? desk.Words.Game.About(verdict) : desk.Words.Game.WhyNotInUse(verdict)));
            }

            return row;
        }

        private static bool IsInUse(IDesk desk, Verdict verdict)
        {
            foreach (StampView stamp in desk.Now.Desk.Stamps)
            {
                if (stamp.Verdict == verdict)
                {
                    return stamp.IsInUse;
                }
            }

            return false;
        }

        /// <summary>Takes the pry bar in hand, or puts it back.</summary>
        public static void PickUpPryBar(IDesk desk) => desk.Change(view =>
        {
            bool take = !view.IsPrying;
            view.LetGo();
            view.IsPrying = take;
        });

        /// <summary>With people still waiting the first tap only asks, because the train does not come back.</summary>
        public static void SendOff(IDesk desk)
        {
            DeskView now = desk.Now.Desk;
            if (now.PassengersOnTrain == now.PassengersCalled)
            {
                desk.Do(new SendTrain());
            }
            else if (!desk.View.IsSendingTrain)
            {
                desk.Change(view =>
                {
                    view.LetGo();
                    view.IsSendingTrain = true;
                });
            }
            else if (desk.IsStampSteady)
            {
                desk.Do(new SendTrain());
            }
        }

        /// <summary>The first tap picks the stamp up, the second one brings it down.</summary>
        public static void Press(IDesk desk, Verdict verdict)
        {
            if (!IsInUse(desk, verdict))
            {
                desk.Explain(desk.Words.Game.WhyNotInUse(verdict));
                return;
            }

            if (desk.View.Stamp == verdict)
            {
                if (desk.IsStampSteady)
                {
                    desk.Do(new Stamp(verdict));
                }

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
