#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Halt.Bots.Solver;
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
                        Assert.InRange(hint.Lines.Count, 1, 3);
                        withPattern += hint.Cells.Count > 0 ? 1 : 0;
                        Assert.True(now.Phase != Phase.DayOver || !now.Board.DutyMet);
                    }
                }
            }

            // Nobody looks into a bag here. The next test finds something in one.
            Assert.Equal(Enum.GetValues<HintKind>().Where(k => k != HintKind.Exhibit), lines.Keys.OrderBy(k => k));
            Assert.All(lines.Values.SelectMany(l => l), line => Assert.InRange(line.Length, 10, LongestLine));
            Assert.True(withPattern > 0);
        }

        [Fact]
        public void An_exhibit_is_explained_until_its_pin_is_used()
        {
            var solver = new CaseSolver(new Catalogue(Rules), Care.Thorough);
            int exhibits = 0;
            int withThePin = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Rules, new RunOptions(isFirstRun: true));
                run.Execute(new OpenPlatform());
                solver.PlayTrain(run);
                run.Execute(new SendTrain());
                Observation now = run.Observe();
                exhibits += now.Desk.Results.Count(Exhibit.IsEarnedBy);
                Assert.Equal(now.Board.ExhibitsLeft, now.Desk.Results.Count(result => Text.Summary(result).Exhibit != null));
                bool hadExhibit = now.Board.ExhibitsLeft > 0;
                Assert.Equal(HintKind.Pin, Text.HintFor(now)?.Kind);
                for (int i = 0; i < now.Flaps.Evidence.Count && run.Observe().Board.ExhibitsLeft > 0; i++)
                {
                    Assert.True(run.Execute(new Pin(i, i, Suit.Goods)).Accepted);
                    Observation next = run.Observe();
                    bool canPin = next.Board.ExhibitsLeft > 0 && i + 1 < now.Flaps.Evidence.Count && i + 1 < next.Board.PinsAllowed;
                    Hint hint = Text.HintFor(next)!;
                    Assert.Equal(canPin ? HintKind.Exhibit : HintKind.Pull, hint.Kind);
                    Assert.All(hint.Lines, line => Assert.InRange(line.ToString().Length, 10, LongestLine));
                    Assert.True(!canPin || hint.Lines[1].ToString().Contains(" " + next.Board.PinsAllowed + " pins"));
                }

                withThePin += hadExhibit && run.Observe().Board.ExhibitsLeft == 0 ? 1 : 0;
            }

            Assert.True(exhibits > 0);
            Assert.True(withThePin > 0);
        }

        [Fact]
        public void Reflips_are_explained_with_the_price_that_counts()
        {
            Simulation run = Simulation.StartRun(4417, Rules, new RunOptions(isFirstRun: true));
            run.Execute(new OpenPlatform());
            BoardView board = run.Observe().Board;
            Assert.Contains(" " + board.ReflipPrice + " Pressure", Lines(run).Last());
            run.Execute(new SendTrain());
            run.Execute(new PullLever());
            board = run.Observe().Board;
            Assert.Equal(board.FreeReflipsLeft == 0, Lines(run).Contains("A re-flip costs " + board.ReflipPrice + " Pressure, and you have " + board.Pressure + " left."));
            run.Execute(new SetLock(1, true));
            while (run.Observe().Board.ReflipsLeft > 0)
            {
                board = run.Observe().Board;
                Assert.Contains(" " + board.ReflipPrice + " Pressure", string.Join(" ", Lines(run)));
                Assert.Contains(board.FreeReflipsLeft > 0 ? board.FreeReflipsLeft + " free" : "You have " + board.Pressure + " Pressure left", Lines(run)[0]);
                run.Execute(new Reflip());
            }

            board = run.Observe().Board;
            Assert.Contains(board.ReflipPrice + " Pressure, and you have " + board.Pressure + " left", Lines(run)[0]);
        }

        [Fact]
        public void Nothing_speaks_of_a_price_or_an_exhibit_that_the_rules_do_not_have()
        {
            Dictionary<string, byte[]> files = ContentTests.RealFiles();
            string board = Encoding.UTF8.GetString(files["rules/board.json"]);
            foreach ((string field, int value) in new[] { ("reflip_price", 0), ("most_exhibit_pins", 0), ("reflips_per_pull", 2) })
            {
                board = Regex.Replace(board, "(\"" + field + "\": )\\d+", "${1}" + value);
            }

            files["rules/board.json"] = Encoding.UTF8.GetBytes(board);
            GameContent content = ContentLoader.Load(files);
            Assert.Equal((0, 0, 2), (content.Rules.Board.ReflipPrice, content.Rules.Board.MostExhibitPins, content.Rules.Board.ReflipsPerPull));
            var text = new GameText(content);
            Simulation run = Simulation.StartRun(1, content.Rules, new RunOptions(isFirstRun: true));
            Assert.Equal(Text.Rulebook(run.Observe().Desk.Rulebook).Count - 1, text.Rulebook(run.Observe().Desk.Rulebook).Count);
            foreach (Command command in Day())
            {
                run.Execute(command);
                Hint? hint = text.HintFor(run.Observe());
                Assert.All(hint?.Lines ?? Array.Empty<TextLine>(), line => Assert.DoesNotContain("0 Pressure", line.ToString()));
                Assert.True(hint?.Kind != HintKind.Pressure || hint.Lines.Count == 2);
                Assert.True(hint?.Kind != HintKind.Reflip || hint.Lines.Count == 1);
            }
        }

        private static string[] Lines(Simulation run) => Text.HintFor(run.Observe())!.Lines.Select(l => l.ToString()).ToArray();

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
