#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Xunit;

namespace Halt.Tests
{
    public class SealTests
    {
        private const string PaperTrioAndStack = "P4 P5 P6 ** **  P2 ** ** ** **  P3 ** ** ** **";
        private const string CleanSheetAndSlant = "P2 G3 B4 W5 C6  G1 P3 ** B1 G2  C1 B2 P5 W2 W3";

        private const string CleanSheetWithPinnedCoin = "P2 G3 B4 W5 C6!  G1 P3 ** B1 G2  C1 B2 P5 W2 W3";

        private static readonly GameRules Real = ContentLoader.Load(ContentTests.RealFiles()).Rules;

        /// <summary>The golden examples of Master 6.4 that need seals. The others are in <see cref="ScoringTests"/>.</summary>
        [Theory]
        [InlineData("G4! G5! G6! P1 W2  B1 C2 W3 B2 P2  W1 B3 P3 C1 B4", 55, "evidence_locker")]
        [InlineData("B1 C2 W3 B2 P2  G4 G5 G6 P1 W2  W1 B3 ** C1 B4", 100, "iron_rail")]
        [InlineData(CleanSheetAndSlant, 900, "rubber_stamp", "mixed_freight")]
        public void Golden_examples_match_exactly(string board, long expected, params string[] rack) =>
            Assert.Equal(expected, ScoreOf(board, 1, rack).Total.Value);

        // The Trio and the Stack share the Paper 4: (10 + 15 + 10 + 9) x 2 = 88.
        [Theory]
        [InlineData(PaperTrioAndStack, 1, "night_clerk", 44 * 6)]
        [InlineData(PaperTrioAndStack, 1, "meat_hook", 88)]
        [InlineData(PaperTrioAndStack, 1, "red_ink", 88)]
        [InlineData("P4! P5 P6 ** **  P2! ** ** ** **  P3! ** ** ** **", 1, "red_ink", 176)]
        [InlineData("P4! P5 P6 ** **  P2! ** ** ** **  P3 ** ** ** W3!", 1, "red_ink", 88)]
        [InlineData("G4 G5 G6 ** **  G2 ** ** ** **  G3 ** ** ** **", 1, "meat_hook", 44 * 8)]
        [InlineData("G4 G5 G6 ** **  G2 ** ** ** **  G3 ** ** ** **", 1, "night_clerk", 88)]
        [InlineData("** ** ** ** **  ** ** ** ** **  W4 W5 W6 ** **", 1, "loose_tongue", 25 * 5)]
        [InlineData("W4 W5 W6 ** **  ** ** ** ** **  ** ** ** ** **", 1, "loose_tongue", 25)]
        [InlineData("C4! C5! C6 ** **  G4! ** ** ** **  ** ** ** ** **", 1, "fat_purse", 57)]
        [InlineData(PaperTrioAndStack, 1, "plumb_bob", 44 * 5)]
        [InlineData(PaperTrioAndStack, 1, "crooked_frame", 88)]
        [InlineData(PaperTrioAndStack, 1, "rubber_stamp", 44 * 4)]
        [InlineData(PaperTrioAndStack, 1, "iron_rail", 88)]
        [InlineData(PaperTrioAndStack, 1, "mixed_freight", 88)]
        [InlineData(PaperTrioAndStack, 2, "last_whistle", 88)]
        [InlineData(PaperTrioAndStack, 3, "last_whistle", 176)]
        [InlineData(PaperTrioAndStack, 1, "evidence_locker", 88)]
        [InlineData("P4! P5 P6 ** **  P2 ** ** ** **  P3 ** P6! ** **", 1, "evidence_locker", (44 + 16) * 2)]
        [InlineData(CleanSheetAndSlant, 1, "crooked_frame", 75 * 7)]
        [InlineData(CleanSheetAndSlant, 1, "meat_hook", 75 * 4)]
        [InlineData(CleanSheetAndSlant, 1, "loose_tongue", 75 * 4)]
        [InlineData(CleanSheetAndSlant, 1, "fat_purse", 75 * 4)]
        public void Each_seal_does_what_it_says(string board, int pull, string seal, long expected) =>
            Assert.Equal(expected, ScoreOf(board, pull, seal).Total.Value);

        [Fact]
        public void Without_a_pattern_seals_do_nothing()
        {
            ScoreSheet sheet = ScoreOf("G4 P5 W6 ** **  ** ** ** ** **  ** ** ** ** **", 3, "last_whistle", "rubber_stamp");
            Assert.Equal(6, sheet.Total.Value);
            Assert.Single(sheet.Steps);
        }

        [Fact]
        public void Proof_comes_before_weight_and_weight_before_multipliers()
        {
            ScoreSheet sheet = ScoreOf(CleanSheetWithPinnedCoin, 3, "last_whistle", "rubber_stamp", "fat_purse", "mixed_freight");
            Assert.Equal(
                new[] { "seal.fat_purse", "seal.rubber_stamp", "seal.last_whistle", "seal.mixed_freight" },
                sheet.Steps.Select(s => s.SealId).Where(id => id != null));

            Assert.Equal((75 + 16) * 6 * 2 * 2, sheet.Total.Value);
        }

        [Fact]
        public void Multipliers_act_in_rack_order_and_round_down_after_each()
        {
            SealDefinition half = Seal("seal.half", new TimesOnPull(1, 500));
            SealDefinition third = Seal("seal.third", new TimesOnPull(1, 1500));

            // 25 x 0.5 = 12, then x 1.5 = 18. The other way round, 25 x 1.5 = 37, then x 0.5 = 18.
            // 27 tells them apart: 13 then 19, against 40 then 20.
            Assert.Equal(new long[] { 13, 19 }, Totals(half, third));
            Assert.Equal(new long[] { 40, 20 }, Totals(third, half));

            static long[] Totals(params SealDefinition[] rack) => Scoring.Score(Cells("G5 G6 G6 ** **  ** ** ** ** **  ** ** ** ** **"), rack, new ScoreContext(TestRules.Board(), 1))
                .Steps.Where(s => s.Kind == ScoreStepKind.Multiplier).Select(s => s.TotalAfter.Value).ToArray();
        }

        [Fact]
        public void With_random_racks_the_steps_agree_with_the_total()
        {
            RandomStream luck = RandomStream.Create(2, 2);
            for (int i = 0; i < 20000; i++)
            {
                var board = new CellFlap[BoardGrid.Cells];
                for (int cell = 0; cell < board.Length; cell++)
                {
                    board[cell] = new CellFlap(new Flap((Suit)luck.Range(1, 4), luck.Range(1, 9)), luck.Range(0, 5) == 0);
                }

                SealDefinition[] rack = Enumerable.Range(0, luck.Range(0, 6)).Select(_ => Real.Seals[luck.Range(0, Real.Seals.Count)]).ToArray();
                ScoreSheet sheet = Scoring.Score(board, rack, new ScoreContext(Real.Board, luck.Range(1, 4)));
                long proof = 0;
                long weight = 0;
                long total = 0;
                foreach (ScoreStep step in sheet.Steps)
                {
                    proof += step.Proof;
                    weight += step.Weight;
                    total = step.Kind == ScoreStepKind.Multiplier ? total * step.Multiplier / 1000 : proof * weight;
                    Assert.Equal((proof, weight, total), (step.ProofAfter, step.WeightAfter, step.TotalAfter.Value));
                }

                Assert.Equal(total, sheet.Total.Value);
            }
        }

        /// <summary>The text has to hold exactly the numbers, suits and patterns of the effects, so neither can change alone.</summary>
        [Fact]
        public void The_text_of_every_seal_says_the_numbers_of_its_effects()
        {
            List<string> seals = ContentTests.RealFiles().Where(f => f.Key.StartsWith("seals/", StringComparison.Ordinal)).Select(f => Encoding.UTF8.GetString(f.Value)).ToList();
            Assert.Equal(12, seals.Count);
            foreach (string json in seals)
            {
                using JsonDocument seal = JsonDocument.Parse(json);
                string text = seal.RootElement.GetProperty("text").GetString()!;
                var numbers = new List<string>();
                foreach (JsonProperty field in seal.RootElement.GetProperty("effects").EnumerateArray().SelectMany(e => e.EnumerateObject()))
                {
                    switch (field.Name)
                    {
                        case "multiplier":
                            numbers.Add("x" + (field.Value.GetInt32() / 1000m).ToString("0.###", CultureInfo.InvariantCulture));
                            break;
                        case "suit":
                        case "pattern":
                        case "row":
                            Assert.Contains(field.Value.GetString()!.Replace('_', ' '), text, StringComparison.OrdinalIgnoreCase);
                            break;
                        case "proof":
                        case "weight":
                            numbers.Add("+" + field.Value.GetInt32() + " " + field.Name);
                            break;
                        case "kind":
                            break;
                        default:
                            numbers.Add(field.Value.GetInt32().ToString(CultureInfo.InvariantCulture));
                            break;
                    }
                }

                IEnumerable<string> said = Regex.Matches(text, @"x[\d.]*\d|\+\d+ \w+|\d+").Select(m => m.Value.ToLowerInvariant());
                Assert.Equal(numbers.OrderBy(n => n, StringComparer.Ordinal), said.OrderBy(n => n, StringComparer.Ordinal));
            }
        }

        [Fact]
        public void One_of_three_seals_can_be_taken_at_dawn()
        {
            Simulation run = Simulation.StartRun(9, Real);
            string[] offer = OfferOf(run);
            Assert.Equal(3, offer.Distinct().Count());
            Assert.Equal(Rejection.NotOnOffer, run.Execute(new TakeSeal(3)).Rejection);
            Assert.Equal(Rejection.NotOnOffer, run.Execute(new TakeSeal(-1)).Rejection);

            Assert.Equal(offer[1], run.Execute(new TakeSeal(1)).Events.OfType<SealTaken>().Single().SealId);
            Assert.Equal(new[] { offer[1] }, run.Observe().Board.Rack.Select(s => s.Id));
            Assert.Empty(OfferOf(run));
            Assert.Equal(Rejection.NotOnOffer, run.Execute(new TakeSeal(0)).Rejection);

            run.Execute(new OpenPlatform());
            Assert.Equal(Rejection.NotInThisPhase, run.Execute(new TakeSeal(0)).Rejection);
        }

        [Fact]
        public void Opening_the_platform_without_a_seal_ends_the_offer()
        {
            Simulation run = Simulation.StartRun(9, Real);
            Assert.True(run.Execute(new OpenPlatform()).Accepted);
            Assert.Empty(OfferOf(run));
            Assert.Empty(run.Observe().Board.Rack);
        }

        [Fact]
        public void A_seal_is_never_offered_twice_and_a_full_rack_gets_no_offer()
        {
            for (ulong seed = 0; seed < 30; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Real);
                for (int day = 1; day <= 7; day++)
                {
                    string[] rack = run.Observe().Board.Rack.Select(s => s.Id).ToArray();
                    Assert.Equal(Math.Min(day - 1, 5), rack.Length);
                    Assert.Equal(day <= 5 ? 3 : 0, OfferOf(run).Length);
                    Assert.Empty(OfferOf(run).Intersect(rack));
                    run.Execute(new TakeSeal(day % 3));
                    run.Execute(new OpenPlatform());
                    run.Execute(new Halt.Core.Desk.SendTrain());
                    TestRules.PlayBoard(run);
                    run.Execute(new EndDay());
                }
            }
        }

        [Fact]
        public void The_offers_of_a_thousand_dawns_ask_for_different_things()
        {
            int dawns = 0;
            for (ulong seed = 0; seed < 200; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Real);
                for (int day = 1; day <= Real.Board.RackSlots; day++, dawns++)
                {
                    IReadOnlyList<SealDefinition> offer = run.Observe().Board.Offer;
                    Assert.Equal(3, offer.Count);
                    AssertAllDiffer(offer, ask => ask.Suit);
                    AssertAllDiffer(offer, ask => ask.Row);
                    AssertAllDiffer(offer, ask => ask.Pattern);
                    run.Execute(new TakeSeal((int)(seed + (ulong)day) % 3));
                    run.Execute(new OpenPlatform());
                    run.Execute(new Halt.Core.Desk.SendTrain());
                    TestRules.PlayBoard(run);
                    run.Execute(new EndDay());
                }
            }

            Assert.Equal(1000, dawns);

            static void AssertAllDiffer<T>(IReadOnlyList<SealDefinition> offer, Func<SealAsk, T?> want)
                where T : struct
            {
                T[] wanted = offer.SelectMany(seal => seal.Effects).Select(effect => want(effect.Ask)).OfType<T>().ToArray();
                Assert.Equal(wanted.Length, wanted.Distinct().Count());
            }
        }

        [Fact]
        public void Seals_that_ask_for_the_same_are_offered_when_nothing_else_is_left()
        {
            SealDefinition[] seals =
            {
                Seal("seal.a", new ProofPerFlap(Suit.Paper, 1)),
                Seal("seal.b", new ProofPerPinnedFlap(Suit.Paper, 1)),
                Seal("seal.c", new WeightPerPatternInRow(0, 1, Suit.Paper)),
                Seal("seal.d", new TimesOnPull(3, 2000)),
            };
            var rules = new GameRules(Real.Desk, Real.World, Real.Board, Real.Materials, Real.Models, seals, Real.ContentHash);
            for (ulong seed = 0; seed < 50; seed++)
            {
                string[] offer = OfferOf(Simulation.StartRun(seed, rules));
                Assert.Equal(3, offer.Distinct().Count());
                Assert.Contains("seal.d", offer.Take(2));
            }
        }

        [Fact]
        public void Every_seal_turns_up_on_the_first_day()
        {
            var seen = new HashSet<string>();
            for (ulong seed = 0; seed < 100; seed++)
            {
                seen.UnionWith(OfferOf(Simulation.StartRun(seed, Real)));
            }

            Assert.Equal(Real.Seals.Count, seen.Count);
        }

        [Fact]
        public void A_saved_seal_that_no_longer_exists_is_refused()
        {
            Simulation run = Simulation.StartRun(9, Real);
            run.Execute(new TakeSeal(0));
            byte[] snapshot = run.TakeSnapshot();
            Assert.Equal(run.StateHash(), Simulation.FromSnapshot(snapshot, Real).StateHash());
            Assert.Throws<DataFormatException>(() => Simulation.FromSnapshot(snapshot, TestRules.Default()));
        }

        [Fact]
        public void Random_legal_commands_with_the_real_content_reach_the_end_of_the_run()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Real);
                RandomStream choice = RandomStream.Create(seed, 98);
                for (int steps = 0; run.Observe().Phase != Phase.RunOver; steps++)
                {
                    Assert.True(steps < 10000, "The run never ends.");
                    IReadOnlyList<Command> legal = run.LegalCommands();
                    Assert.True(run.Execute(legal[choice.Range(0, legal.Count)]).Accepted);
                }
            }
        }

        private static string[] OfferOf(Simulation run) => run.Observe().Board.Offer.Select(s => s.Id).ToArray();

        private static ScoreSheet ScoreOf(string board, int pull, params string[] rack) => Scoring.Score(
            Cells(board), rack.Select(id => Real.Seals.Single(s => s.Id == "seal." + id)).ToArray(), new ScoreContext(Real.Board, pull));

        private static CellFlap[] Cells(string board) =>
            board.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ScoringTests.ReadCell).ToArray();

        private static SealDefinition Seal(string id, params SealEffect[] effects) =>
            new SealDefinition(id, id, id, 1, "common", effects, null, false);
    }
}
