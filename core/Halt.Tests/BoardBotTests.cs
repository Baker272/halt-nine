#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Bots.Board;
using Halt.Bots.Solver;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Xunit;

namespace Halt.Tests
{
    public class BoardBotTests
    {
        private static readonly GameRules Real = ContentLoader.Load(ContentTests.RealFiles()).Rules;

        /// <summary>What a sensible day at the desk leaves for re-flips.</summary>
        private const int SomePressure = 30;

        [Fact]
        public void Every_bot_plays_every_board_to_its_end()
        {
            for (ulong seed = 0; seed < 12; seed++)
            {
                List<Flap> evidence = EvidenceDraw.FlawlessTrain(4, RandomStream.Create(seed, 1));
                string[] rack = { Real.Seals[(int)seed].Id };
                foreach (BoardBot bot in new BoardBot[] { new CasualBot(seed), new CarefulBot(seed, Real), new OneLineBot(seed, Real, Suit.Paper) })
                {
                    Simulation run = BoardPractice.Start(seed, 1 + ((int)seed % 3), rack, evidence, Real);
                    bot.Play(run);
                    BoardView board = run.Observe().Board;
                    Assert.Equal(BoardStage.Closed, board.Stage);
                    Assert.True(board.DutyMet || board.Results.Count == 3);
                    Assert.All(board.Results, r => Assert.InRange(r.Cells.Count(c => c.IsPinned), 0, 3));
                }
            }
        }

        [Fact]
        public void The_same_bot_plays_the_same_run_twice()
        {
            ulong[] hashes = Enumerable.Range(0, 2).Select(_ =>
            {
                Simulation run = BoardPractice.Start(3, 2, new string[0], EvidenceDraw.FromGuilty(4, RandomStream.Create(3, 1)), Real, SomePressure);
                new CarefulBot(3, Real).Play(run);
                return run.StateHash();
            }).ToArray();
            Assert.Equal(hashes[0], hashes[1]);
        }

        /// <summary>The second new player won three days in a row with this line. It has to stay luck, as long as no seal asks for it.</summary>
        [Theory]
        [InlineData(Suit.Paper)]
        [InlineData(Suit.Coin)]
        public void Everything_as_one_suit_in_the_top_row_is_no_way_to_win(Suit suit)
        {
            const int Days = 600;
            Assert.True(DaysMet(seed => new OneLineBot(seed, Real, suit)) + (Days / 5) < DaysMet(seed => new CasualBot(seed)));

            static int DaysMet(System.Func<ulong, BoardBot> bot) => Enumerable.Range(0, Days).AsParallel().Count(i =>
            {
                ulong seed = (ulong)i;
                Simulation run = BoardPractice.Start(
                    seed, 3, new[] { "seal.evidence_locker", "seal.crooked_frame" }, EvidenceDraw.FlawlessTrain(4, RandomStream.Create(seed, 1)), Real, SomePressure);
                bot(seed).Play(run);
                return run.Observe().Board.DutyMet;
            });
        }

        /// <summary>From the desk to the last pull, with a save in between.</summary>
        [Fact]
        public void A_player_who_hunts_makes_no_mistake_and_brings_extra_pins()
        {
            var hunter = new CaseSolver(new Catalogue(Real), Care.WithTally, plan: new BagPlan(search: 0, hunt: 0, plate: 0));
            int fullPulls = 0;
            for (ulong seed = 0; seed < 40; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Real);
                run.Execute(new OpenPlatform());
                IReadOnlyList<SolvedCase> cases = hunter.PlayTrain(run);
                Assert.All(cases, c => Assert.True(c.Result.WasRight));
                run.Execute(new SendTrain());
                run = Simulation.FromSnapshot(run.TakeSnapshot(), Real);

                BoardView board = run.Observe().Board;
                Assert.Equal(cases.Count(c => Exhibit.IsEarnedBy(c.Result)), board.ExhibitsLeft);
                Assert.Equal(3 + System.Math.Min(2, board.ExhibitsLeft), board.PinsAllowed);
                new CasualBot(seed).Play(run);
                fullPulls += run.Observe().Board.Results.Count(r => r.Cells.Count(c => c.IsPinned) > 3);
            }

            Assert.InRange(fullPulls, 5, 40);
        }

        [Fact]
        public void Practice_starts_at_the_board_with_what_was_asked_for()
        {
            var evidence = new[] { new Flap(Suit.Goods, 7) };
            Observation now = BoardPractice.Start(1, 3, new[] { "seal.iron_rail" }, evidence, Real, SomePressure).Observe();
            Assert.Equal(BoardStage.Pinning, now.Board.Stage);
            Assert.Equal(1600, now.Board.Duty);
            Assert.Equal(SomePressure, now.Board.Pressure);
            Assert.Equal(evidence, now.Flaps.Evidence);
            Assert.Equal("seal.iron_rail", now.Board.Rack.Single().Id);
        }
    }
}
