#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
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
                AssertFromPool(run);
            }
        }

        [Theory]
        [InlineData(17, false, 2)]
        [InlineData(18, false, 3)]
        [InlineData(5, false, 0)]
        [InlineData(6, true, 1)]
        public void Free_reflips_go_first_and_then_each_costs_pressure(int pressure, bool isFirstRun, int paid)
        {
            Simulation run = AtTheBoard(9, state => { }, isFirstRun);
            run = Changed(run, TestRules.Default(), state => state.Desk.Pressure = pressure);
            int free = isFirstRun ? 3 : 2;
            Assert.Equal(free, run.Observe().Board.FreeReflipsLeft);
            Assert.Equal(0, run.Observe().Board.ReflipsLeft);

            Assert.Equal(0, Accept(run, new PullLever()).Events.OfType<FlapsFlipped>().Single().Cost);
            for (int used = 0; used < free + paid; used++)
            {
                run = Changed(run, TestRules.Default(), state => { });
                BoardView board = run.Observe().Board;
                Assert.Equal(free + paid - used, board.ReflipsLeft);
                Assert.Equal(Math.Max(0, free - used), board.FreeReflipsLeft);
                int cost = used < free ? 0 : board.ReflipPrice;
                FlapsFlipped flipped = Accept(run, new Reflip()).Events.OfType<FlapsFlipped>().Single();
                Assert.Equal((cost, board.Pressure - cost), (flipped.Cost, flipped.PressureLeft));
                Assert.Equal(flipped.PressureLeft, run.Observe().Board.Pressure);
            }

            AssertRefused(run, new Reflip(), Rejection.NotEnoughPressure);
            AssertRefused(run, new SetLock(1, true), Rejection.NotEnoughPressure);

            // The next pull has its free ones again, but the Pressure is spent for the day.
            Accept(run, new ScoreBoard());
            Accept(run, new PullLever());
            Assert.Equal(free, run.Observe().Board.ReflipsLeft);
        }

        [Fact]
        public void An_exhibit_allows_one_more_pin_on_any_pull_and_two_on_one_at_most()
        {
            Flap[] evidence = Enumerable.Repeat(Goods4, 12).ToArray();
            Simulation run = Changed(AtTheBoard(evidence), TestRules.Default(), state =>
            {
                state.Board.Duty = 1_000_000;
                for (int i = 0; i < 3; i++)
                {
                    state.Desk.Results[i] = Case(TellKind.ForbiddenGoods, personId: state.Desk.Results[i].PersonId);
                }
            });

            Assert.Equal((5, 3), PinsAndExhibits());
            PinRow(4);
            Assert.Equal((5, 2), PinsAndExhibits());
            Accept(run, new Pin(4, 4, Suit.Goods));
            Assert.Equal((5, 1), PinsAndExhibits());
            AssertRefused(run, new Pin(5, 5, Suit.Goods), Rejection.NoPinsLeft);
            Accept(run, new Unpin(4));
            Assert.Equal((5, 2), PinsAndExhibits());
            PullAndScore();

            // One of three is used, so two are left for the next pull and none for the last.
            Assert.Equal((5, 2), PinsAndExhibits());
            PinRow(5);
            PullAndScore();
            Assert.Equal((3, 0), PinsAndExhibits());

            (int Pins, int Exhibits) PinsAndExhibits()
            {
                run = Changed(run, TestRules.Default(), state => { });
                return (run.Observe().Board.PinsAllowed, run.Observe().Board.ExhibitsLeft);
            }

            void PinRow(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    Accept(run, new Pin(i, i, Suit.Goods));
                }
            }

            void PullAndScore()
            {
                Accept(run, new PullLever());
                Accept(run, new ScoreBoard());
            }
        }

        [Fact]
        public void Only_a_right_stamp_with_a_counted_claim_on_forbidden_goods_is_an_exhibit()
        {
            Assert.True(Exhibit.IsEarnedBy(Case(TellKind.ForbiddenGoods)));
            Assert.False(Exhibit.IsEarnedBy(Case(TellKind.ForbiddenGoods, wasFound: false)));
            Assert.False(Exhibit.IsEarnedBy(Case(TellKind.ForbiddenGoods, wasRight: false)));
            Assert.False(Exhibit.IsEarnedBy(Case(TellKind.ForbiddenGoods, wasCancelled: true)));
            Assert.False(Exhibit.IsEarnedBy(Case(TellKind.WeightMismatch)));

            // With a third claim, one on goods could be cancelled while another still counts. Then the case has to say which.
            Assert.Equal(2, Cite.MostForOneCase);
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

        private static CaseResult Case(TellKind kind, bool wasFound = true, bool wasRight = true, bool wasCancelled = false, int personId = 0) => new CaseResult(
            personId, "Somebody", PassengerType.Smuggler, Verdict.Detain, Verdict.Detain, wasRight, wasCancelled, Array.Empty<Flap>(),
            new[] { ATell(kind).AsFound(wasFound) }, Array.Empty<DocumentKind>());

        private static Tell ATell(TellKind kind)
        {
            var fact = new Fact(new FactRef(FactSource.Bag, 0, FactField.Goods), FactValue.Of(FactKind.Number, 1));
            return new Tell(kind, Suit.Goods, fact, fact, Array.Empty<Fact>(), enoughAlone: true);
        }

        private static Simulation AtTheBoard(params Flap[] evidence) => AtTheBoard(9, evidence);

        private static Simulation AtTheBoard(ulong seed, params Flap[] evidence) =>
            AtTheBoard(seed, state => state.Flaps.Evidence.AddRange(evidence));

        private static Simulation AtTheBoard(ulong seed, System.Action<RunState> prepare, bool isFirstRun = false)
        {
            Simulation run = Changed(Simulation.StartRun(seed, TestRules.Default(), new RunOptions(isFirstRun)), TestRules.Default(), prepare);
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
