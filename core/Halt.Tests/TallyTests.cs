#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Xunit;

namespace Halt.Tests
{
    /// <summary>The conductor's tally (decision 103) and what claims pay (decisions 104 and 105).</summary>
    public class TallyTests
    {
        private static readonly Suit[] Suits = { Suit.Paper, Suit.Goods, Suit.Word };

        private static GameRules Rules => RealContent.Rules;

        /// <summary>Somebody who got on after the count is in no row, on every day but the first of a first run.</summary>
        [Fact]
        public void It_counts_people_by_what_the_judge_finds()
        {
            int inTwoRows = 0;
            for (ulong seed = 0; seed < 200; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Rules);
                Assert.Null(run.Observe().Desk.Tally);
                TallyView arrived = run.Execute(new OpenPlatform()).Events.OfType<TrainArrived>().Single().Tally;
                Assert.Equal(Numbers(arrived), Numbers(run.Observe().Desk.Tally!));
                Assert.All(arrived.Rows, row => Assert.Equal(row.Count, row.Left));

                run.Execute(new SendTrain());
                List<CaseResult> results = run.Observe().Desk.Results.SkipLast(1).ToList();
                Assert.Equal(Suits.Select(suit => (suit, CountOf(suit, results), 0)), Numbers(run.Observe().Desk.Tally!));
                Assert.Equal(Suits.Select(suit => CountOf(suit, results)), arrived.Rows.Select(row => row.Count));
                inTwoRows += results.Count(r => r.Tells.Select(t => t.Suit).Distinct().Count() > 1);
            }

            Assert.True(inTwoRows > 0);
        }

        /// <summary>No tool, question, claim or save moves it. Only a closed case does, by just what its card shows.</summary>
        [Fact]
        public void Only_a_closed_case_changes_who_is_left()
        {
            for (ulong seed = 0; seed < 60; seed++)
            {
                Simulation run = TestRules.AtTheDesk(seed, Rules);
                List<(Suit Suit, int Count, int Left)> now = Numbers(run.Observe().Desk.Tally!);
                int closedCases = 0;

                // With every tool in use, the Pressure does not last for the whole train.
                while (run.Execute(new CallNextPassenger()).Accepted)
                {
                    foreach (Command look in new Command[] { new Weigh(), new OpenBag(), new TakeXRay(), new Cut(FaceDirection.Toward, 20, 10) })
                    {
                        run.Execute(look);
                        Assert.Equal(now, Numbers(run.Observe().Desk.Tally!));
                    }

                    foreach (Command words in run.LegalCommands().Where(c => c is Ask || c is Cite))
                    {
                        run.Execute(words);
                        Assert.Equal(now, Numbers(run.Observe().Desk.Tally!));
                    }

                    Assert.Equal(now, Numbers(Simulation.FromSnapshot(run.TakeSnapshot(), Rules).Observe().Desk.Tally!));
                    bool wasCounted = run.Observe().Desk.Passenger!.WasCounted;
                    CaseResult closed = run.Execute(new Stamp(Verdict.Refuse)).Events.OfType<PassengerStamped>().Single().Result;
                    now = now.Select(row => (row.Suit, row.Count, row.Left - (wasCounted && closed.Tells.Any(t => t.Suit == row.Suit) ? 1 : 0))).ToList();
                    Assert.Equal(now, Numbers(run.Observe().Desk.Tally!));
                    closedCases++;
                }

                Assert.True(closedCases >= 2);
                run.Execute(new SendTrain());
                now = Numbers(run.Observe().Desk.Tally!);
                Assert.All(now, row => Assert.Equal(0, row.Left));
            }
        }

        /// <summary>The last one is not counted (decision 121), and somebody who was counted has a wrong bag (decision 120).</summary>
        [Fact]
        public void The_last_one_got_on_after_the_count_and_a_counted_bag_is_wrong()
        {
            var text = new GameText(PlayedText.Content);
            var kinds = new HashSet<Suit>();
            int honest = 0;
            for (ulong seed = 0; seed < 100; seed++)
            {
                Simulation run = TestRules.AtTheDesk(seed, Rules);
                DeskView desk = run.Observe().Desk;
                Assert.True(desk.MissesTheLast && desk.Tally!.Rows.Single(r => r.Suit == Suit.Goods).Count > 0);
                for (int left = desk.PassengersOnTrain; left > 0; left--)
                {
                    PassengerCalled called = run.Execute(new CallNextPassenger()).Events.OfType<PassengerCalled>().Single();
                    desk = run.Observe().Desk;
                    Assert.Equal((left > 1, left > 1), (called.WasCounted, desk.Passenger!.WasCounted));
                    Assert.Equal(left == 1, text.Describe(called).ToString().EndsWith("The conductor had already counted when they got on."));
                    Assert.Equal((true, true), (desk.Tally!.HasUncounted, desk.Tally.IsUncountedLeft));
                    Assert.EndsWith("The tally knows no more than that.", text.Uncounted(desk.Tally)!.ToString());
                    if (left == 1)
                    {
                        Assert.All(desk.Tally.Rows, row => Assert.Equal(0, row.Left));
                    }

                    CaseResult closed = run.Execute(new Stamp(Verdict.Refuse)).Events.OfType<PassengerStamped>().Single().Result;
                    if (left == 1)
                    {
                        kinds.UnionWith(closed.Tells.Select(t => t.Suit));
                        honest += closed.Tells.Count == 0 ? 1 : 0;
                    }
                }

                TallyView after = run.Observe().Desk.Tally!;
                Assert.Equal((true, false), (after.HasUncounted, after.IsUncountedLeft));
                Assert.EndsWith("has been seen.", text.Uncounted(after)!.ToString());
                Assert.DoesNotContain("after the count", text.Tally(after).ToString());
            }

            Assert.Equal(3, kinds.Count);
            Assert.InRange(honest, 30, 60);
        }

        [Fact]
        public void On_the_first_day_of_a_first_run_everybody_was_counted()
        {
            var text = new GameText(PlayedText.Content);
            Simulation run = Simulation.StartRun(5, Rules, new RunOptions(isFirstRun: true));
            TrainArrived arrived = run.Execute(new OpenPlatform()).Events.OfType<TrainArrived>().Single();
            Assert.Equal((false, false), (arrived.Tally.HasUncounted, arrived.Tally.IsUncountedLeft));
            Assert.False(run.Observe().Desk.MissesTheLast);
            Assert.Null(text.Uncounted(arrived.Tally));
            Assert.DoesNotContain("after the count", text.Describe(arrived).ToString());
            run.Execute(new SendTrain());
            IReadOnlyList<CaseResult> results = run.Observe().Desk.Results;
            Assert.Equal(Suits.Select(suit => CountOf(suit, results)), arrived.Tally.Rows.Select(row => row.Count));
        }

        /// <summary>A seat changes hands only when nobody counted smuggles, and what its passenger was makes no difference.</summary>
        [Fact]
        public void Every_counted_seat_is_as_likely_to_get_the_wrong_bag()
        {
            const PassengerType Clean = PassengerType.Clean;
            const PassengerType Fault = PassengerType.PaperFault;
            const PassengerType Smuggler = PassengerType.Smuggler;
            Assert.Equal(new[] { Clean, Smuggler, Fault }, After(0, 0, Clean, Smuggler, Fault));
            Assert.Equal(new[] { Fault, Smuggler, Clean }, After(0, 1, Fault, Clean, Clean));
            Assert.Equal(new[] { Fault, Clean }, After(0, 1, Fault, Clean));
            Assert.Equal(new[] { Clean }, After(0, 0, Clean));

            var picked = new int[5];
            for (ulong seed = 0; seed < 4_000; seed++)
            {
                PassengerType[] rolled = { Clean, Fault, PassengerType.Liar, Clean, Smuggler };
                PassengerType[] now = After(seed, 0, rolled);
                int seat = Assert.Single(Enumerable.Range(0, 5), i => now[i] != rolled[i]);
                Assert.Equal(Smuggler, now[seat]);
                picked[seat]++;
            }

            Assert.Equal(0, picked[4]);
            Assert.All(picked.Take(4), times => Assert.InRange(times, 900, 1_100));

            static PassengerType[] After(ulong seed, int booked, params PassengerType[] rolled)
            {
                var types = (PassengerType[])rolled.Clone();
                ConductorsCount.EnsureWrongBag(types, booked, 1, new Rolls(seed));
                return types;
            }
        }

        /// <summary>Phase 1 has every tool. Later a count must never promise a hunt that cannot succeed.</summary>
        [Fact]
        public void What_no_tool_of_today_can_find_does_not_count()
        {
            var hidden = new List<IReadOnlyList<Tell>>();
            var open = new List<IReadOnlyList<Tell>>();
            for (int stream = 0; stream < 200; stream++)
            {
                CaseTests.Smuggler(stream, out IReadOnlyList<Tell> tells, out _);
                List<Tell> goods = tells.Where(t => t.Suit == Suit.Goods).ToList();
                (goods.Any(t => t.Kind == TellKind.ForbiddenGoods && !t.WasHidden) ? open : hidden).Add(goods);
            }

            Assert.Equal((hidden.Count, open.Count), (Count(hidden, DeskTools.All), Count(open, DeskTools.All)));
            Assert.Equal((0, open.Count), (Count(hidden, DeskTools.Bag), Count(open, DeskTools.Bag)));
            Assert.Equal((hidden.Count, 0), (Count(hidden, DeskTools.XRay), Count(open, DeskTools.XRay)));
            Assert.Equal((0, 0), (Count(hidden, DeskTools.PryBar), Count(open, DeskTools.PryBar)));

            static int Count(IReadOnlyList<IReadOnlyList<Tell>> people, DeskTools owned) =>
                new TallyView(new IReadOnlyList<Tell>[0], people, owned, false, false).Rows.Single(r => r.Suit == Suit.Goods).Left;
        }

        [Fact]
        public void A_claim_on_something_hidden_always_earns_the_most()
        {
            NumberRange values = Rules.Desk.EvidenceValue;
            int hiddenClaims = 0;
            int lower = 0;
            for (int stream = 0; stream < 200; stream++)
            {
                PersonRecord person = CaseTests.Smuggler(stream, out IReadOnlyList<Tell> tells, out IReadOnlyList<Fact> rulebook);
                Verdict right = Judge.RightVerdict(tells, rulebook);
                foreach (Tell tell in tells)
                {
                    IReadOnlyList<Flap> flaps = Close(right, tell);
                    Assert.Equal(new[] { tell.Suit, tell.Suit }, flaps.Select(f => f.Suit));
                    Flap forMistake = Assert.Single(Close(Verdict.Pass, tell));
                    if (tell.WasHidden)
                    {
                        hiddenClaims++;
                        Assert.Equal((values.High, values.High), (flaps[0].Value, forMistake.Value));
                    }
                    else
                    {
                        lower += flaps[0].Value < values.High ? 1 : 0;
                    }
                }

                // A mistake pays one flap, and the hidden thing is the one it pays for.
                Tell? hidden = tells.FirstOrDefault(t => t.WasHidden);
                Tell? other = tells.FirstOrDefault(t => !t.WasHidden);
                if (hidden != null && other != null)
                {
                    Assert.Equal(new[] { new Flap(Suit.Goods, values.High) }, Close(Verdict.Pass, other, hidden));
                }

                IReadOnlyList<Flap> Close(Verdict stamp, params Tell[] claimed) => Judge.Close(
                    person, stamp, tells, rulebook, claimed.Select(CaseTests.ProofOf).ToArray(), Rules.Desk, 1, RandomStream.Create((ulong)stream, 1)).Flaps;
            }

            Assert.True(hiddenClaims > 0 && lower > 0);
        }

        /// <summary>Otherwise guessing two claims for everybody pays half of what a full check does.</summary>
        [Fact]
        public void A_wrong_claim_cancels_a_right_one()
        {
            var text = new GameText(PlayedText.Content);
            NumberRange values = Rules.Desk.EvidenceValue;
            int provenTwice = 0;
            for (int stream = 0; stream < 200; stream++)
            {
                PersonRecord person = CaseTests.Smuggler(stream, out IReadOnlyList<Tell> tells, out IReadOnlyList<Fact> rulebook);
                Verdict right = Judge.RightVerdict(tells, rulebook);
                Citation proof = CaseTests.ProofOf(tells[0]);
                var wrong = new Citation(rulebook[0].Ref, rulebook[1].Ref);
                Assert.DoesNotContain(tells, t => t.IsProvenBy(wrong.First, wrong.Second));

                foreach (Citation[] claims in new[] { new[] { proof, wrong }, new[] { wrong, proof } })
                {
                    CaseResult cancelled = Close(right, claims);
                    Assert.True(cancelled.WasRight && cancelled.WasProofCancelled);
                    Assert.Equal(new[] { new Flap(Suit.Goods, values.Low) }, cancelled.Flaps);
                    Assert.Contains(cancelled.Tells, t => t.WasFound);
                    Assert.EndsWith("Right stamp, but a wrong claim cancelled the right one.", text.Summary(cancelled).Headline.ToString());
                    Assert.EndsWith("The right claim alone would have paid two flaps.", Assert.Single(text.Summary(cancelled).Earned).ToString());

                    CaseResult mistake = Close(Verdict.Pass, claims);
                    Assert.Equal(new[] { Flap.Soot }, mistake.Flaps);
                    Assert.StartsWith("A wrong claim cancelled the right one.", Assert.Single(text.Summary(mistake).Earned).ToString());
                }

                // Two ways to prove one thing are no wrong claim, and a wrong claim alone cancels nothing.
                Tell? shownTwice = tells.FirstOrDefault(t => t.Against.Count > 1);
                if (shownTwice != null)
                {
                    CaseResult twice = Close(right, shownTwice.Against.Take(2).Select(f => new Citation(shownTwice.Fact.Ref, f.Ref)).ToArray());
                    Assert.Equal((2, false), (twice.Flaps.Count, twice.WasProofCancelled));
                    provenTwice++;
                }

                CaseResult onlyWrong = Close(right, wrong);
                Assert.Equal(new[] { new Flap(Suit.Goods, values.Low) }, onlyWrong.Flaps);
                Assert.False(onlyWrong.WasProofCancelled);

                CaseResult Close(Verdict stamp, params Citation[] claims) =>
                    Judge.Close(person, stamp, tells, rulebook, claims, Rules.Desk, 1, RandomStream.Create((ulong)stream, 1));
            }

            Assert.True(provenTwice > 0);
        }

        [Fact]
        public void Goods_in_plain_sight_were_not_hidden()
        {
            var seen = new HashSet<bool>();
            for (int stream = 0; stream < 200; stream++)
            {
                PersonRecord person = CaseTests.Smuggler(stream, out IReadOnlyList<Tell> tells, out _);
                var bag = new BagContents(person.Bag, Rules);
                foreach (Tell goods in tells.Where(t => t.Kind == TellKind.ForbiddenGoods))
                {
                    int item = Enumerable.Range(0, person.Bag.Items.Count).Single(i => person.Bag.Items[i].FactIndex == goods.Fact.Ref.Index);
                    Assert.Equal(!bag.LiesOpen(item), goods.WasHidden);
                    seen.Add(goods.WasHidden);
                }

                Assert.All(tells.Where(t => t.Kind != TellKind.ForbiddenGoods), t => Assert.Equal(t.Kind == TellKind.SomethingHidden, t.WasHidden));
            }

            Assert.Equal(2, seen.Count);
        }

        [Fact]
        public void The_words_say_the_numbers()
        {
            var text = new GameText(PlayedText.Content);
            Simulation run = Simulation.StartRun(4, PlayedText.Content.Rules);
            TrainArrived arrived = run.Execute(new OpenPlatform()).Events.OfType<TrainArrived>().Single();
            int[] n = arrived.Tally.Rows.Select(r => r.Count).ToArray();
            Assert.Equal("The conductor's tally of what is wrong: papers " + n[0] + ", bags " + n[1] + ", stories " + n[2] + ". One passenger got on after the count.", text.Describe(arrived).ToString());
            Assert.Equal(
                "Still waiting: wrong papers " + n[0] + " of " + n[0] + ", bags " + n[1] + " of " + n[1] + ", stories " + n[2] + " of " + n[2] + ". One passenger got on after the count.",
                text.Tally(arrived.Tally).ToString());
            Assert.Equal("Wrong bags: " + n[1] + " of " + n[1] + " still waiting.", text.Tally(arrived.Tally.Rows[1]).ToString());

            PersonRecord person = CaseTests.Smuggler(3, out IReadOnlyList<Tell> tells, out IReadOnlyList<Fact> rulebook);
            CaseResult guessed = Judge.Close(
                person, Judge.RightVerdict(tells, rulebook), tells, rulebook, new Citation[0], Rules.Desk, 1, RandomStream.Create(1, 1));
            Assert.EndsWith("Right stamp, nothing shown.", text.Summary(guessed).Headline.ToString());
            Assert.EndsWith("Claim what is wrong before you stamp, and it pays two flaps.", Assert.Single(text.Summary(guessed).Earned).ToString());

            CaseResult shown = Judge.Close(
                person, Judge.RightVerdict(tells, rulebook), tells, rulebook, new[] { CaseTests.ProofOf(tells[0]) }, Rules.Desk, 1, RandomStream.Create(1, 1));
            Assert.Equal(2, shown.Flaps.Count);
            Assert.All(shown.Flaps.Zip(text.Summary(shown).Earned), pair => Assert.EndsWith("flap worth " + pair.First.Value + ".", pair.Second.ToString()));
        }

        private static int CountOf(Suit suit, IReadOnlyList<CaseResult> results) => results.Count(r => r.Tells.Any(t => t.Suit == suit));

        private static List<(Suit Suit, int Count, int Left)> Numbers(TallyView tally) => tally.Rows.Select(r => (r.Suit, r.Count, r.Left)).ToList();
    }
}
