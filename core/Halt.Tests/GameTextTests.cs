#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Halt.Bots.Solver;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Voxels;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class GameTextTests : IClassFixture<PlayedText>
    {
        private const int LongestSpoken = 90;
        private const int LongestRule = 80;
        private const int LongestOther = 120;

        /// <summary>A longer one wraps on the closed phone and pushes the last seal off the screen.</summary>
        private const int LongestSealLine = 46;

        /// <summary>By then everyone has said every version of every line. See <see cref="Voice"/>.</summary>
        private const int EveryVoice = 8 * 16;

        private readonly PlayedText _played;

        public GameTextTests(PlayedText played)
        {
            _played = played;
        }

        private static GameText Text => PlayedText.Text;

        private static WorldDefinition World => PlayedText.Content.Rules.World;

        [Fact]
        public void Everything_a_day_can_show_has_a_text()
        {
            Assert.True(_played.Results.Count >= 2_000);
            CheckAll(_played.Spoken, LongestSpoken);
            CheckAll(_played.Rules, LongestRule);
            CheckAll(_played.Others, LongestOther);
        }

        [Fact]
        public void The_played_days_had_everything_in_them()
        {
            Assert.Equal(Enum.GetValues<TellKind>(), _played.Results.SelectMany(r => r.Tells).Select(t => t.Kind).Distinct().OrderBy(k => k));
            foreach (PassengerType type in Enum.GetValues<PassengerType>())
            {
                Verdict?[] stamps = _played.Results.Where(r => r.Type == type).Select(r => r.Verdict).Distinct().ToArray();
                Assert.Equal(Enum.GetValues<Verdict>().Count(PlayedText.Content.Rules.Desk.IsInUse) + 1, stamps.Length);
            }

            IEnumerable<Type> events = typeof(GameEvent).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(GameEvent)) && !t.IsAbstract);
            Assert.Empty(events.Except(_played.Events));
        }

        [Fact]
        public void Every_name_and_reason_fits_into_every_spoken_line()
        {
            var facts = new List<Fact>();
            foreach (Place place in World.Places)
            {
                facts.Add(Said(FactField.Destination, FactValue.Of(FactKind.Place, place.Term.Id)));
                facts.Add(Said(FactField.BoardedAt, FactValue.Of(FactKind.Place, place.Term.Id)));
                facts.Add(Said(FactField.Landmark, FactValue.Of(FactKind.Landmark, place.Landmark.Id)));
            }

            facts.AddRange(World.Purposes.Select(p => Said(FactField.Purpose, FactValue.Of(FactKind.Purpose, p.Term.Id))));
            facts.Add(Said(FactField.StayDays, FactValue.Of(FactKind.Days, 1)));
            facts.Add(Said(FactField.StayDays, FactValue.Of(FactKind.Days, 88)));
            Observation now = Simulation.StartRun(1, PlayedText.Content.Rules).Observe();
            var lines = new List<(TextLine, IReadOnlyList<Fact>)>();
            for (int id = 0; id < EveryVoice; id++)
            {
                foreach (Fact fact in facts)
                {
                    lines.Add((Text.Statement(now, id, new[] { fact }).Single(), new[] { fact }));
                }

                lines.Add((Text.Greeting(now, id), Array.Empty<Fact>()));
                lines.AddRange(Enum.GetValues<Verdict>().Select(stamp => (Text.Reaction(now, id, stamp), (IReadOnlyList<Fact>)Array.Empty<Fact>())));
                foreach (Reply reply in Enum.GetValues<Reply>())
                {
                    Fact answer = Said(FactField.Reply, FactValue.Of(FactKind.Reply, (int)reply));
                    lines.Add((Text.Reply(now, id, answer), new[] { answer }));
                }
            }

            CheckAll(lines, LongestSpoken);
        }

        [Fact]
        public void Nobody_repeats_themselves_from_one_question_to_the_next()
        {
            Observation now = Simulation.StartRun(1, PlayedText.Content.Rules).Observe();
            for (int id = 0; id < EveryVoice; id++)
            {
                IEnumerable<string> replies = Enumerable.Range(1, Voice.Versions).Select(question => Text.Reply(
                    now, id, new Fact(new FactRef(FactSource.Answer, question, FactField.Reply), FactValue.Of(FactKind.Reply, (int)Reply.GoodReason))).ToString());
                Assert.Equal(Voice.Versions, replies.Distinct().Count());
            }
        }

        [Fact]
        public void Everything_has_a_name()
        {
            CheckNames(Enum.GetValues<DocumentKind>().Select(Text.NameOf));
            CheckNames(Details.Select(Text.NameOf));
            CheckNames(Enum.GetValues<Verdict>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<Suit>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<PatternKind>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<PassengerType>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<TellKind>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<Phase>().Select(Text.NameOf));
            CheckNames(Enum.GetValues<GameWord>().Select(Text.NameOf));
            CheckNames(new[] { Text.NameOf(new Flap(Suit.Goods, 5)), Text.NameOf(Flap.Soot) });
        }

        [Fact]
        public void Everything_has_an_explanation()
        {
            IEnumerable<string> tools = typeof(DeskTool).GetFields(BindingFlags.Public | BindingFlags.Static).Select(f => (string)f.GetValue(null)!);
            CheckSentences(tools.Select(Text.AboutTool));
            CheckSentences(Enum.GetValues<Verdict>().Select(Text.About));
            CheckSentences(Enum.GetValues<Suit>().Select(Text.About));
            CheckSentences(Enum.GetValues<PatternKind>().Select(Text.About));
            CheckSentences(Enum.GetValues<DocumentKind>().Select(Text.About));
            CheckSentences(Details.Select(Text.About));
            CheckSentences(Enum.GetValues<GameWord>().Select(Text.About));
            CheckSentences(Enum.GetValues<Rejection>().Where(r => r != Rejection.None).Select(Text.Refusal));
        }

        [Fact]
        public void Every_seal_says_what_it_changes_today()
        {
            string[] lines = PlayedText.Content.Rules.Seals.Select(Text.Today).ToArray();
            CheckSentences(lines);
            Assert.Equal(lines.Length, lines.Distinct().Count());

            SealEffect[] effects =
            {
                new ProofPerFlap(Suit.Goods, 1), new ProofPerPinnedFlap(Suit.Goods, 1), new PinnedValueAgain(1),
                new WeightPerPattern(null, 1), new WeightPerPattern(PatternKind.ThroughLine, 1),
                new WeightPerPattern(null, 1, Suit.Goods), new WeightPerPattern(PatternKind.ThroughLine, 1, Suit.Goods),
                new WeightPerPatternInRow(1, 1), new WeightPerPatternInRow(1, 1, Suit.Goods),
                new TimesIfSuitsScore(3, 1), new TimesIfPinsScoreInRows(3, 1), new TimesOnPull(3, 1),
            };
            Assert.Equal(Enum.GetValues<SealAskKind>(), effects.Select(e => e.Ask.Kind));
            string[] longest = effects.Select(e => Text.Today(new SealDefinition("seal.x", "X", "X", 1, "common", new[] { e }, null, false))).ToArray();
            CheckSentences(longest);
            Assert.All(lines.Concat(longest), line => Assert.True(line.Length <= LongestSealLine, line));
        }

        [Fact]
        public void Every_hiding_place_has_a_name()
        {
            foreach (ModelDefinition bag in PlayedText.Content.Rules.Bags)
            {
                foreach (ModelSpace space in PlayedText.Content.Rules.EmptyBag(bag.Id).HidingSpaces)
                {
                    var shadow = new Fact(new FactRef(FactSource.Plate, 0, FactField.Shadow), FactValue.Of(FactKind.Number, 0), space.Name);
                    Check(Text.Detail(shadow), new[] { shadow }, LongestOther);
                    CheckNames(new[] { Text.NameOfHidingPlace(space.Name) });
                }
            }
        }

        [Fact]
        public void The_rulebook_shows_every_line_once()
        {
            for (ulong seed = 0; seed < 10; seed++)
            {
                IReadOnlyList<Fact> lines = Simulation.StartRun(seed, PlayedText.Content.Rules).Observe().Desk.Rulebook;
                IReadOnlyList<RulebookSection> sections = Text.Rulebook(lines);
                IEnumerable<Fact> shown = sections.SelectMany(s => s.Lines).SelectMany(l => l.Parts).Where(p => p.Fact != null).Select(p => p.Fact!);
                Assert.Equal(lines.OrderBy(l => l.Ref.Index), shown.OrderBy(l => l.Ref.Index));
                CheckNames(sections.Select(s => s.Title));
                Assert.All(sections, s => Assert.NotEmpty(s.Lines));
                Assert.All(sections, s => Assert.InRange(s.Note?.Length ?? 0, 0, LongestRule));
                Assert.All(sections.SelectMany(s => s.Lines), l => Assert.InRange(l.ToString().Length, 1, LongestRule));
            }
        }

        [Fact]
        public void The_order_of_the_stamps_stays_as_the_rulebook_has_it()
        {
            IReadOnlyList<Fact> lines = Simulation.StartRun(1, PlayedText.Content.Rules).Observe().Desk.Rulebook;
            string[] order = Text.Rulebook(lines).Single(s => s.Lines.All(l => l.Parts.Any(p => p.Fact?.Ref.Field == FactField.StampOrder)))
                .Lines.Select(l => l.ToString()).ToArray();
            Assert.Equal(new[] { "REFUSE", "DETAIN" }, order);
        }

        [Fact]
        public void A_summary_leaves_nothing_out()
        {
            foreach (CaseResult result in _played.Results)
            {
                CaseSummary summary = Text.Summary(result);
                List<TellKind> kinds = result.Tells.Select(t => t.Kind).Distinct().OrderBy(k => k).ToList();
                if (result.Tells.Any(t => t.Kind == TellKind.ForbiddenGoods && t.WasFound) && result.Tells.All(t => t.Kind != TellKind.SomethingHidden || !t.WasFound))
                {
                    kinds.Remove(TellKind.SomethingHidden);
                }

                Assert.Equal(kinds, summary.Findings.Select(f => f.Kind).Distinct().OrderBy(k => k));
                Assert.Equal(result.Tells.Any(t => t.WasFound), summary.Findings.Any(f => f.WasFound));
                Assert.Equal(result.Flaps.Count, summary.Earned.Count);
                Assert.Equal(result.Decisive != null, summary.Findings.Any(f => f.IsDecisive));
                Assert.Equal(summary.Findings.Select(f => f.What.ToString()).Distinct().Count(), summary.Findings.Count);
            }
        }

        [Fact]
        public void Goods_that_were_claimed_answer_for_their_hiding_place()
        {
            CaseResult WithClaims(params TellKind[] claimed)
            {
                PersonRecord person = CaseTests.Smuggler(3, out IReadOnlyList<Tell> tells, out IReadOnlyList<Fact> rulebook);
                Citation[] claims = tells.Where(t => claimed.Contains(t.Kind)).Select(CaseTests.ProofOf).ToArray();
                return Judge.Close(person, Verdict.Pass, tells, rulebook, claims, PlayedText.Content.Rules.Desk, 1, RandomStream.Create(1, 1));
            }

            Assert.Equal(new[] { true }, Shown(TellKind.ForbiddenGoods, TellKind.ForbiddenGoods));
            Assert.Empty(Shown(TellKind.SomethingHidden, TellKind.ForbiddenGoods));
            Assert.Equal(new[] { false }, Shown(TellKind.ForbiddenGoods, TellKind.SomethingHidden));
            Assert.Equal(new[] { true }, Shown(TellKind.SomethingHidden, TellKind.SomethingHidden));
            Assert.Equal(new[] { false }, Shown(TellKind.SomethingHidden));
            Assert.Equal("Not claimed", Text.Summary(WithClaims()).Findings[0].Label);

            IEnumerable<bool> Shown(TellKind kind, params TellKind[] claimed) =>
                Text.Summary(WithClaims(claimed)).Findings.Where(f => f.Kind == kind).Select(f => f.WasFound);
        }

        [Fact]
        public void The_room_for_claims_is_said_up_front()
        {
            Simulation run = TestRules.AtTheDesk(1, PlayedText.Content.Rules);
            run.Execute(new CallNextPassenger());
            Assert.Equal("Claims for this case: 0 of 2.", Text.Claims(run.Observe().Desk.Passenger!).ToString());
            Observation dawn = Simulation.StartRun(1, PlayedText.Content.Rules).Observe();
            Assert.Contains(Text.Bulletin(dawn), line => line.ToString().StartsWith("Each case has room for 2 claims", StringComparison.Ordinal));
        }

        [Fact]
        public void Dawn_says_that_the_rack_is_full_instead_of_offering_a_seal()
        {
            Simulation run = Simulation.StartRun(1, PlayedText.Content.Rules);
            int slots = PlayedText.Content.Rules.Board.RackSlots;
            for (int day = 1; day <= slots + 1; day++)
            {
                string[] lines = Text.Bulletin(run.Observe()).Select(l => l.ToString()).ToArray();
                Assert.Equal(day <= slots, lines.Contains("You may take one seal before the platform opens."));
                Assert.Equal(day > slots, lines.Contains("Your rack is full: 5 seals are all it holds."));
                run.Execute(new TakeSeal(0));
                run.Execute(new OpenPlatform());
                run.Execute(new SendTrain());
                TestRules.PlayBoard(run);
                run.Execute(new EndDay());
            }
        }

        [Fact]
        public void A_summary_names_the_papers_that_disagree()
        {
            TellKind[] kinds = { TellKind.Expired, TellKind.NameSpelledTwoWays, TellKind.PapersDisagree };
            foreach (TellKind kind in kinds)
            {
                CaseResult result = _played.Results.First(r => r.Tells.Count(t => t.Kind == kind) == 1);
                Tell tell = result.Tells.Single(t => t.Kind == kind);
                string what = Text.Summary(result).Findings.Single(f => f.Kind == kind).What.ToString();
                Assert.StartsWith("The " + Text.NameOf(result.Documents[tell.Fact.Ref.Index]).ToLowerInvariant() + " ", what);
                if (kind != TellKind.Expired)
                {
                    Assert.Contains(". The " + Text.NameOf(result.Documents[tell.Against[0].Ref.Index]).ToLowerInvariant() + " says ", what);
                }
            }
        }

        [Fact]
        public void Numbers_have_their_own_forms()
        {
            Assert.Equal("1 day", Text.ValueOf(Said(FactField.StayDays, FactValue.Of(FactKind.Days, 1))));
            Assert.Equal("2 days", Text.ValueOf(Said(FactField.StayDays, FactValue.Of(FactKind.Days, 2))));
            Assert.Equal("The train leaves. 1 passenger was not checked.", Text.Describe(new TrainLeft(_played.Results.Take(1).ToArray())).ToString());
            Assert.Equal("The train leaves. 3 passengers were not checked.", Text.Describe(new TrainLeft(_played.Results.Take(3).ToArray())).ToString());
        }

        [Fact]
        public void A_perfect_day_ends_with_a_good_word()
        {
            Dictionary<string, byte[]> files = ContentTests.RealFiles();
            string board = Encoding.UTF8.GetString(files["rules/board.json"]);
            files["rules/board.json"] = Encoding.UTF8.GetBytes(board.Replace("[800,", "[1,"));
            GameContent easy = ContentLoader.Load(files);
            Simulation run = TestRules.AtTheDesk(3, easy.Rules);
            new CaseSolver(new Catalogue(easy.Rules), Care.Thorough).PlayTrain(run);
            run.Execute(new SendTrain());
            TestRules.PlayBoard(run);
            Assert.Equal(
                new[]
                {
                    "The Duty is met. The lamps stay lit.",
                    "The Board brought in " + run.Observe().Board.Total + " of 1.",
                    "Right stamps: 4 of 4.",
                    "Every stamp was right. Put the kettle on.",
                    easy.Strings[run.Observe().NextTheme!.Id + ".tomorrow"],
                },
                new GameText(easy).DayEnd(run.Observe()).Select(l => l.ToString()));
        }

        /// <summary>Today's numbers and phases never bring these up, but other numbers in the content would.</summary>
        [Fact]
        public void Texts_for_later_days_are_there_too()
        {
            var lines = Enum.GetValues<Phase>().Select(phase => Text.Describe(new PhaseStarted(3, phase))).ToList();
            foreach (int number in new[] { 0, 1, 2 })
            {
                lines.Add(Text.Rule(Line(FactField.PapersToBackAStory, number)));
                lines.Add(Text.Rule(Line(FactField.ShadowAllowance, number)));
            }

            Simulation run = TestRules.AtTheDesk(1, PlayedText.Content.Rules);
            run.Execute(new SendTrain());
            TestRules.PlayBoard(run);
            lines.AddRange(Text.DayEnd(run.Observe()));
            lines.Add(Text.Describe(new BoardClosed(true)));
            lines.Add(Text.Describe(new FlapsFlipped(1, 1, new[] { 3 }, new Flap?[] { null }, 6, 12)));
            lines.Add(Text.Describe(new ScoreStep(
                ScoreStepKind.Seal, null, "seal.iron_rail", Array.Empty<int>(), 4, 3, 1000, 10, 5, Score.Of(10, 5))));
            CheckAll(lines.Select(line => (line, (IReadOnlyList<Fact>)Array.Empty<Fact>())), LongestRule);

            static Fact Line(FactField field, int number) =>
                new Fact(new FactRef(FactSource.Rulebook, 0, field), FactValue.Of(FactKind.Number, number));
        }

        [Theory]
        [InlineData("a {place}", "a Low Lantern.")]
        [InlineData("{Place}", "Low Lantern.")]
        [InlineData("{Thing} here", "The Glass Well here.")]
        [InlineData("see {thing}", "see the Glass Well.")]
        public void A_slot_with_a_capital_starts_with_one(string template, string expected) =>
            Assert.Equal(expected, Template.TryParse(template + ".")!.Fill("test", new Slot("place", "Low Lantern"), new Slot("thing", "the Glass Well")).ToString());

        [Theory]
        [InlineData("a {place")]
        [InlineData("a place}")]
        [InlineData("a {} b")]
        [InlineData("a {{place}}")]
        [InlineData("a {two words}")]
        [InlineData("a {PLACE}")]
        public void Broken_braces_are_noticed(string template)
        {
            Assert.Null(Template.TryParse(template));
            Dictionary<string, byte[]> files = ContentTests.RealFiles();
            files["strings/en/other.json"] = Encoding.UTF8.GetBytes("{ \"other.text\": \"" + template + "\" }");
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Equal("strings/en/other.json:1: The braces in \"other.text\" do not work out.", e.Problems.Single());
        }

        [Fact]
        public void A_key_may_only_be_in_one_file()
        {
            Dictionary<string, byte[]> files = ContentTests.RealFiles();
            files["strings/en/other.json"] = Encoding.UTF8.GetBytes("{ \"suit.paper\": \"Paper\" }");
            var e = Assert.Throws<ContentException>(() => ContentLoader.Load(files));
            Assert.Contains("suit.paper", e.Problems.Single());
        }

        /// <summary>What a passenger can have. The rest of the fields are lines of the rulebook, which are sentences already.</summary>
        private static IEnumerable<FactField> Details => Enum.GetValues<FactField>().Where(f => f < FactField.Today);

        private static Fact Said(FactField field, FactValue value) => new Fact(new FactRef(FactSource.Answer, 0, field), value);

        private static void CheckAll(IEnumerable<(TextLine Line, IReadOnlyList<Fact> Facts)> lines, int longest)
        {
            // The same line comes up many times.
            foreach ((TextLine line, IReadOnlyList<Fact> facts) in lines.GroupBy(l => (l.Line.ToString(), l.Facts.Count)).Select(g => g.First()))
            {
                Check(line, facts, longest);
            }
        }

        /// <summary>Whole, short enough, and with every fact in it so that a tap can pick it up.</summary>
        private static void Check(TextLine line, IReadOnlyList<Fact> facts, int longest)
        {
            string text = line.ToString();
            Assert.True(text.Length <= longest, text.Length + " characters: " + text);
            Assert.True(!Regex.IsMatch(text, @"[{}\u2014]|  |^\s|\s$|(?<!\.)\.\.(?!\.)|^[a-z]") && text.Length > 0, "Badly put together: " + text);
            Assert.True(line.Parts.All(p => p.Text.Length > 0), "An empty slot: " + text);
            Assert.True(facts.All(f => line.Parts.Any(p => p.Fact == f)), "A fact is missing: " + text);
        }

        private static void CheckNames(IEnumerable<string> names)
        {
            string[] all = names.ToArray();
            Assert.All(all, name => Assert.Matches(@"^[A-Z][^{}.]{1,30}$", name));
            Assert.Equal(all.Length, all.Distinct().Count());
        }

        /// <summary>One whole sentence.</summary>
        private static void CheckSentences(IEnumerable<string> sentences)
        {
            string[] all = sentences.ToArray();
            Assert.All(all, sentence => Assert.Matches(@"^[A-Z0-9][^{}]{5,118}\.$", sentence));
            Assert.Equal(all.Length, all.Distinct().Count());
        }
    }
}
