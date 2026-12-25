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
using Halt.Core.Flow;
using Halt.Core.Rules;
using Xunit;

namespace Halt.Tests
{
    /// <summary>What a first run explains along the way.</summary>
    public class HintTests
    {
        private const int LongestLine = 120;

        /// <summary>More than a train has Pressure for.</summary>
        private const int MostReflips = 12;

        private static readonly GameText Text = new GameText(PlayedText.Content);

        private static GameRules Rules => PlayedText.Content.Rules;

        [Fact]
        public void The_first_day_leads_through_one_pull_and_then_stays_quiet()
        {
            Simulation run = Simulation.StartRun(4417, Rules, new RunOptions(isFirstRun: true));
            Assert.Null(Text.HintFor(run.Observe()));
            Assert.Equal(HintKind.Pressure, After(new OpenPlatform()));
            Assert.Equal(HintKind.Pressure, After(new CallNextPassenger()));
            Assert.Null(After(new Stamp(Verdict.Pass)));
            Assert.Equal(HintKind.Pin, After(new SendTrain()));
            Assert.Equal(HintKind.Pull, After(new Pin(0, 0, Suit.Coin)));
            Assert.Equal(HintKind.Lock, After(new PullLever()));
            Assert.Equal(HintKind.Reflip, After(new SetLock(1, true)));
            Assert.Equal(HintKind.Lock, After(new SetLock(1, false)));
            HintKind? next = HintKind.Lock;
            while (run.Observe().Board.ReflipsLeft > 0)
            {
                Assert.Equal(HintKind.Lock, next);
                next = After(new Reflip());
            }

            Assert.Equal(HintKind.Score, next);
            Assert.Null(After(new ScoreBoard()));
            Assert.Null(After(new PullLever()));

            HintKind? After(Command command)
            {
                Assert.True(run.Execute(command).Accepted);
                Hint? hint = Text.HintFor(run.Observe());
                Hint? loaded = Text.HintFor(Simulation.FromSnapshot(run.TakeSnapshot(), Rules).Observe());
                Assert.Equal(hint?.Lines.Select(l => l.ToString()), loaded?.Lines.Select(l => l.ToString()));
                return hint?.Kind;
            }
        }

        [Fact]
        public void Every_hint_fits_and_no_other_run_has_one()
        {
            var lines = new Dictionary<HintKind, HashSet<string>>();
            int withPattern = 0;
            for (ulong seed = 0; seed < 60; seed++)
            {
                Simulation first = Simulation.StartRun(seed, Rules, new RunOptions(isFirstRun: true));
                Simulation other = Simulation.StartRun(seed, Rules);
                foreach (Command command in Day())
                {
                    first.Execute(command);
                    other.Execute(command);
                    Assert.Null(Text.HintFor(other.Observe()));
                    Observation now = first.Observe();
                    if (Text.HintFor(now) is { } hint)
                    {
                        lines.TryAdd(hint.Kind, new HashSet<string>());
                        lines[hint.Kind].UnionWith(hint.Lines.Select(l => l.ToString()));
                        Assert.All(hint.Cells, cell => Assert.NotNull(now.Board.Cells[cell].Flap));
                        withPattern += hint.Cells.Count > 0 ? 1 : 0;
                        Assert.True(now.Phase != Phase.DayOver || !now.Board.DutyMet);
                    }
                }
            }

            Assert.Equal(Enum.GetValues<HintKind>(), lines.Keys.OrderBy(k => k));
            Assert.All(lines.Values.SelectMany(l => l), line => Assert.InRange(line.Length, 10, LongestLine));
            Assert.True(withPattern > 0);
        }

        private static IEnumerable<Command> Day()
        {
            yield return new OpenPlatform();
            yield return new CallNextPassenger();
            yield return new Stamp(Verdict.Pass);
            yield return new SendTrain();
            for (int pull = 0; pull < 3; pull++)
            {
                yield return new Pin(0, 0, Suit.Paper);
                yield return new PullLever();
                yield return new SetLock(1, true);
                for (int i = 0; i < MostReflips; i++)
                {
                    yield return new Reflip();
                }

                yield return new ScoreBoard();
            }

            yield return new LeaveBoard();
        }
    }
}
