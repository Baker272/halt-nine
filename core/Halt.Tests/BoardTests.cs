#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;
using Xunit;

namespace Halt.Tests
{
    public class BoardTests
    {
        private static readonly Flap Goods4 = new Flap(Suit.Goods, 4);
        private static readonly Flap Word6 = new Flap(Suit.Word, 6);
        private static readonly Flap Coin2 = new Flap(Suit.Coin, 2);
        private static readonly Flap Body3 = new Flap(Suit.Body, 3);

        [Theory]
        [InlineData(1, 800)]
        [InlineData(2, 1120)]
        [InlineData(3, 1600)]
        [InlineData(4, 3600)]
        [InlineData(18, 320000)]
        public void The_duty_follows_the_curve(int day, int duty) => Assert.Equal(duty, TestRules.Board().DutyOnDay(day));

        [Fact]
        public void The_board_follows_the_train_and_its_duty_is_known_before()
        {
            Simulation run = TestRules.AtTheDesk();
            Assert.Equal(800, run.Observe().Board.Duty);
            CommandResult result = run.Execute(new SendTrain());
            Assert.Equal(800, result.Events.OfType<BoardOpened>().Single().Duty);
            Assert.Equal(Phase.Board, run.Observe().Phase);
            Assert.Equal(BoardStage.Pinning, run.Observe().Board.Stage);
        }

        [Fact]
        public void Evidence_can_be_filed_under_any_suit_and_the_true_one_adds_2()
        {
            Simulation run = AtTheBoard(Goods4, Word6);
            var pinned = Accept(run, new Pin(0, 5, Suit.Goods)).Events.OfType<EvidencePinned>().Single();
            Accept(run, new Pin(1, 6, Suit.Goods));

            Assert.Equal(new Flap(Suit.Goods, 6), pinned.Flap);
            CellView[] cells = run.Observe().Board.Cells.ToArray();
            Assert.Equal(new Flap(Suit.Goods, 6), cells[5].Flap);
            Assert.Equal(new Flap(Suit.Goods, 6), cells[6].Flap);
            Assert.Equal(1, cells[6].EvidenceIndex);
        }

        [Fact]
        public void Bad_pins_are_refused()
        {
            Simulation run = AtTheBoard(Goods4, Word6, Coin2, Body3);
            AssertRefused(run, new Pin(4, 0, Suit.Goods), Rejection.NoSuchEvidence);
            AssertRefused(run, new Pin(-1, 0, Suit.Goods), Rejection.NoSuchEvidence);
            AssertRefused(run, new Pin(0, 15, Suit.Goods), Rejection.NoSuchCell);
            AssertRefused(run, new Pin(0, -1, Suit.Goods), Rejection.NoSuchCell);
            AssertRefused(run, new Pin(0, 0, Suit.Soot), Rejection.NoSuchSuit);
            AssertRefused(run, new Pin(0, 0, 0), Rejection.NoSuchSuit);
            AssertRefused(run, new Unpin(0), Rejection.CellIsEmpty);

            Accept(run, new Pin(0, 0, Suit.Goods));
            AssertRefused(run, new Pin(0, 1, Suit.Goods), Rejection.AlreadyPinned);
            AssertRefused(run, new Pin(1, 0, Suit.Goods), Rejection.CellIsTaken);
            Accept(run, new Pin(1, 1, Suit.Goods));
            Accept(run, new Pin(2, 2, Suit.Goods));
            AssertRefused(run, new Pin(3, 3, Suit.Goods), Rejection.NoPinsLeft);

            Accept(run, new Unpin(1));
            Accept(run, new Pin(3, 3, Suit.Goods));
            AssertRefused(run, new Reflip(), Rejection.NotAtThisStage);
            AssertRefused(run, new LeaveBoard(), Rejection.NotAtThisStage);
        }

        [Fact]
        public void Reflips_leave_locked_and_pinned_cells_alone_and_never_double_a_flap()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                Simulation run = AtTheBoard(seed, Goods4);
                Accept(run, new Pin(0, 7, Suit.Goods));
                Accept(run, new PullLever());
                AssertRefused(run, new SetLock(7, true), Rejection.AlreadyPinned);
                AssertRefused(run, new SetLock(0, false), Rejection.NothingChanges);
                Accept(run, new SetLock(0, true));
                AssertRefused(run, new SetLock(0, true), Rejection.NothingChanges);
                Accept(run, new SetLock(14, true));
                Flap?[] before = Shown(run);
                AssertFromPool(run);

                FlapsFlipped flipped = Accept(run, new Reflip()).Events.OfType<FlapsFlipped>().Single();
                Flap?[] after = Shown(run);
                Assert.Equal(Enumerable.Range(1, 13).Where(c => c != 7), flipped.Cells);
                Assert.Equal(flipped.Cells.Select(c => after[c]), flipped.Flaps);
                Assert.Equal(new[] { before[0], before[7], before[14] }, new[] { after[0], after[7], after[14] });
                AssertFromPool(run);

                Accept(run, new Reflip());
                AssertRefused(run, new Reflip(), Rejection.NoReflipsLeft);
                AssertRefused(run, new SetLock(1, true), Rejection.NoReflipsLeft);
            }
        }

        [Fact]
        public void A_reflip_with_every_cell_locked_is_refused()
        {
            Simulation run = AtTheBoard();
            Accept(run, new PullLever());
            for (int cell = 0; cell < BoardGrid.Cells; cell++)
            {
                Accept(run, new SetLock(cell, true));
            }

            AssertRefused(run, new Reflip(), Rejection.NothingToFlip);
        }

        [Fact]
        public void Scoring_uses_up_what_was_pinned_and_leaving_archives_the_rest()
        {
            Simulation run = AtTheBoard(Goods4, Word6, Coin2, Body3);
            Accept(run, new Pin(0, 5, Suit.Word));
            Accept(run, new Pin(2, 6, Suit.Word));
            Accept(run, new PullLever());
            Flap?[] board = Shown(run);
            Score preview = run.Observe().Board.Preview!.Total;

            Accept(run, new ScoreBoard());
            Observation now = run.Observe();
            Assert.Equal(new[] { Word6, Body3 }, now.Flaps.Evidence);
            PullResult result = Assert.Single(now.Board.Results);
            Assert.Equal(board, result.Cells.Select(c => c.Flap));
            Assert.Equal(new[] { 5, 6 }, Enumerable.Range(0, 15).Where(c => result.Cells[c].IsPinned));
            Assert.Equal(preview, result.Sheet.Total);
            Assert.Equal(preview, now.Board.Total);

            while (run.Observe().Board.Stage != BoardStage.Closed)
            {
                Accept(run, new PullLever());
                Accept(run, new ScoreBoard());
            }

            Assert.Equal(new[] { Word6, Body3 }, run.Observe().Flaps.Evidence);
            Assert.Equal(2, Accept(run, new LeaveBoard()).Events.OfType<EvidenceArchived>().Single().Count);
            Assert.Equal(Phase.DayOver, run.Observe().Phase);
            Assert.Empty(run.Observe().Flaps.Evidence);
            Assert.NotEmpty(run.Observe().Board.Results);
            Accept(run, new EndDay());
            Assert.Empty(run.Observe().Board.Results);
            Assert.Equal(1120, run.Observe().Board.Duty);
        }

        [Fact]
        public void The_board_closes_after_three_pulls_or_as_soon_as_the_duty_is_met()
        {
            var endings = new HashSet<(int Pulls, bool Met)>();
            for (ulong seed = 0; seed < 300; seed++)
            {
                Simulation run = AtTheBoard(seed);
                BoardClosed? closed = null;
                while (closed == null)
                {
                    Assert.True(run.Observe().Board.Total.Value < 800);
                    Accept(run, new PullLever());
                    closed = Accept(run, new ScoreBoard()).Events.OfType<BoardClosed>().SingleOrDefault();
                }

                BoardView board = run.Observe().Board;
                Assert.Equal(board.Total.Value >= 800, closed.DutyMet);
                Assert.Equal(closed.DutyMet, board.DutyMet);
                Assert.True(closed.DutyMet || board.Results.Count == 3);
                AssertRefused(run, new PullLever(), Rejection.NotAtThisStage);
                endings.Add((board.Results.Count, closed.DutyMet));
            }

            Assert.Contains((3, false), endings);
            Assert.Contains(endings, e => e.Met && e.Pulls < 3);
        }

        [Fact]
        public void One_flap_can_be_filed_into_the_pool_under_its_true_suit()
        {
            Simulation run = AtTheBoard(Goods4, Word6);
            while (run.Observe().Board.Stage != BoardStage.Closed)
            {
                Accept(run, new PullLever());
                Accept(run, new ScoreBoard());
            }

            AssertRefused(run, new FileIntoPool(2), Rejection.NoSuchEvidence);
            Assert.Equal(1, Accept(run, new FileIntoPool(1)).Events.OfType<EvidenceArchived>().Single().Count);
            Observation now = run.Observe();
            Assert.Equal(Phase.DayOver, now.Phase);
            Assert.Empty(now.Flaps.Evidence);
            Assert.Equal(31, now.Flaps.Pool.Count);
            Assert.Equal(2, now.Flaps.Pool.Count(f => f.Equals(Word6)));
        }

        [Fact]
        public void When_the_pool_runs_short_the_last_cells_stay_empty()
        {
            Simulation run = AtTheBoard(1, state => state.Flaps.Pool.RemoveRange(10, 20));
            Accept(run, new PullLever());
            Assert.Equal(10, Shown(run).Count(f => f != null));
            AssertRefused(run, new SetLock(14, true), Rejection.CellIsEmpty);
            Accept(run, new SetLock(0, true));
            Accept(run, new Reflip());
            Flap?[] shown = Shown(run);
            Assert.All(shown.Take(10), f => Assert.NotNull(f));
            Assert.All(shown.Skip(10), f => Assert.Null(f));
            AssertFromPool(run);

            for (int cell = 1; cell < 10; cell++)
            {
                Accept(run, new SetLock(cell, true));
            }

            AssertRefused(run, new Reflip(), Rejection.NothingToFlip);
            Accept(run, new ScoreBoard());
        }

        [Fact]
        public void Reflips_never_change_the_luck_of_the_next_pull()
        {
            Simulation plain = AtTheBoard();
            Simulation flipped = AtTheBoard();
            Accept(plain, new PullLever());
            Accept(flipped, new PullLever());
            Accept(flipped, new Reflip());
            foreach (Simulation run in new[] { plain, flipped })
            {
                Accept(run, new ScoreBoard());
                Accept(run, new PullLever());
            }

            Assert.Equal(Shown(plain), Shown(flipped));
        }

        /// <summary>
        /// Plays arbitrary commands from the first Dawn on, most of them wrong, and saves and loads
        /// after each. Evidence is slipped in at every train, because nobody is judged here.
        /// </summary>
        [Fact]
        public void Random_commands_never_break_the_board_and_every_state_can_be_saved()
        {
            GameRules rules = ContentLoader.Load(ContentTests.RealFiles()).Rules;
            var accepted = new HashSet<string>();
            for (ulong seed = 0; seed < 40; seed++)
            {
                Simulation run = Simulation.StartRun(seed, rules);
                RandomStream choice = RandomStream.Create(seed, 5);
                for (int i = 0; i < 300; i++)
                {
                    Observation now = run.Observe();
                    if (now.Phase == Phase.Train && now.Flaps.Evidence.Count == 0)
                    {
                        run = Changed(run, rules, state => state.Flaps.Evidence.AddRange(new[] { Goods4, Word6, Coin2, Body3 }));
                    }

                    int cell = choice.Range(-1, 16);
                    int evidence = choice.Range(-1, 5);
                    Command[] any =
                    {
                        new Pin(evidence, cell, (Suit)choice.Range(0, 8)), new Unpin(cell), new PullLever(), new SetLock(cell, choice.Range(0, 2) == 0),
                        new Reflip(), new ScoreBoard(), new FileIntoPool(evidence), new LeaveBoard(), new TakeSeal(choice.Range(-1, 4)),
                        new OpenPlatform(), new SendTrain(), new EndDay(),
                    };
                    Command command = any[choice.Range(0, any.Length)];
                    ulong before = run.StateHash();
                    if (run.Execute(command).Accepted)
                    {
                        accepted.Add(command.GetType().Name);
                    }
                    else
                    {
                        Assert.Equal(before, run.StateHash());
                    }

                    Assert.NotEmpty(run.LegalCommands());
                    Simulation copy = Simulation.FromSnapshot(run.TakeSnapshot(), rules);
                    Assert.Equal(run.StateHash(), copy.StateHash());
                    Assert.Equal(Shown(run), Shown(copy));
                    run = copy;
                }
            }

            // Every kind of command got through at least once, so none was only ever refused.
            Assert.Equal(12, accepted.Count);
        }

        private static Simulation AtTheBoard(params Flap[] evidence) => AtTheBoard(9, evidence);

        private static Simulation AtTheBoard(ulong seed, params Flap[] evidence) =>
            AtTheBoard(seed, state => state.Flaps.Evidence.AddRange(evidence));

        private static Simulation AtTheBoard(ulong seed, System.Action<RunState> prepare)
        {
            Simulation run = Changed(Simulation.StartRun(seed, TestRules.Default()), TestRules.Default(), prepare);
            Accept(run, new OpenPlatform());
            Accept(run, new SendTrain());
            return run;
        }

        /// <summary>The same run with something changed behind the back of the rules.</summary>
        private static Simulation Changed(Simulation run, GameRules rules, System.Action<RunState> change)
        {
            RunState state = RunState.Read(new StateReader(run.TakeSnapshot()));
            change(state);
            var writer = new StateWriter();
            state.Write(writer);
            return Simulation.FromSnapshot(writer.ToArray(), rules);
        }

        private static Flap?[] Shown(Simulation run) => run.Observe().Board.Cells.Select(c => c.Flap).ToArray();

        /// <summary>The start pool holds every flap once, so a flap that shows twice was dealt twice.</summary>
        private static void AssertFromPool(Simulation run)
        {
            Observation now = run.Observe();
            Flap?[] dealt = now.Board.Cells.Where(c => !c.IsPinned && c.Flap != null).Select(c => c.Flap).ToArray();
            Assert.Equal(dealt.Length, dealt.Distinct().Count());
            Assert.All(dealt, f => Assert.Contains(f!.Value, now.Flaps.Pool));
        }

        private static CommandResult Accept(Simulation run, Command command)
        {
            CommandResult result = run.Execute(command);
            Assert.Equal(Rejection.None, result.Rejection);
            return result;
        }

        private static void AssertRefused(Simulation run, Command command, Rejection reason)
        {
            ulong before = run.StateHash();
            Assert.Equal(reason, run.Execute(command).Rejection);
            Assert.Equal(before, run.StateHash());
        }
    }
}
