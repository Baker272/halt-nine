#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Debugging;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Halt.Debugging;
using Xunit;

namespace Halt.Tests
{
    /// <summary>Debug commands do what they say, replay like all others and never reach a real run.</summary>
    public class DebugTests
    {
        private static readonly GameContent Content =
            ContentLoader.Load(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content")));

        private static GameRules Rules => Content.Rules;

        public static IEnumerable<object[]> Faults() => Enum.GetValues<TellKind>().Select(kind => new object[] { kind });

        public static IEnumerable<object[]> Places() =>
            from day in new[] { 1, 2, 7, RunLayout.Days }
            from phase in new[] { Phase.Dawn, Phase.Train, Phase.Board, Phase.DayOver, Phase.RunOver }
            select new object[] { day, phase };

        [Fact]
        public void A_real_run_refuses_every_debug_command_and_stays_as_it_is()
        {
            GameSession run = GameSession.Start(9, Rules);
            run.Execute(new OpenPlatform());
            run.Execute(new CallNextPassenger());
            ulong before = run.StateHash();
            foreach (Command command in OneOfEach())
            {
                Assert.False(run.Execute(command).Accepted, command.GetType().Name);
            }

            Assert.Equal(before, run.StateHash());
            Assert.Throws<InvalidOperationException>(() => run.Truth());
        }

        [Fact]
        public void A_copy_is_marked_and_leaves_the_real_run_alone()
        {
            GameSession real = GameSession.Start(9, Rules);
            ulong before = real.StateHash();
            GameSession copy = real.CopyForDebugging();
            Accept(copy, new JumpTo(3, Phase.Board));
            Assert.False(real.IsDebugRun);
            Assert.True(copy.IsDebugRun);
            Assert.Equal(before, real.StateHash());
        }

        [Fact]
        public void The_mark_survives_a_save_and_the_two_kinds_of_slots_never_mix()
        {
            var files = new Dictionary<string, byte[]>();
            var storage = new Files(files);
            var real = new SaveSlot(storage, "run");
            var debug = new SaveSlot(storage, "debug-run") { IsForDebugRuns = true };
            GameSession run = GameSession.Start(9, Rules);
            GameSession copy = run.CopyForDebugging();
            real.SaveCheckpoint(run);
            debug.SaveCheckpoint(copy);
            Assert.True(debug.Load(Rules)!.Session.IsDebugRun);
            Assert.False(real.Load(Rules)!.Session.IsDebugRun);

            byte[] kept = files["run.hsav"];
            Assert.Throws<SaveException>(() => real.Save(copy));
            Assert.Throws<SaveException>(() => real.SaveCheckpoint(copy));
            Assert.Throws<SaveException>(() => debug.Save(run));
            Assert.Same(kept, files["run.hsav"]);

            // A file that somebody put in the wrong place.
            var moved = new SaveSlot(new Files(new Dictionary<string, byte[]> { ["run.hsav"] = files["debug-run.hsav"] }), "run");
            Assert.Throws<SaveException>(() => moved.Load(Rules));
        }

        [Fact]
        public void The_same_seed_and_commands_give_the_same_run_and_a_save_can_be_replayed()
        {
            string[] lines =
            {
                "run 34", "jump 4 train", "pressure 50", "bring smuggler", "solve", "bring weight-mismatch", "skip", "evidence goods 9 2",
                "seal " + Rules.Seals[0].Id, "unseal all", "finish right", "miss", "next", "next", "jump 2 board", "win",
            };
            GameSession first = Play(lines).Session;
            Assert.Equal(first.StateHash(), Play(lines).Session.StateHash());
            SaveData save = SaveCodec.Decode(SaveCodec.Encode(first.ToSave()));
            Assert.True(save.CommandCount > lines.Length);
            Assert.True(save.ReplayMatches(Rules));
            Assert.Equal(first.StateHash(), GameSession.Resume(save, Rules).StateHash());
        }

        [Theory]
        [MemberData(nameof(Places))]
        public void A_jump_lands_in_a_run_that_goes_on(int day, Phase phase)
        {
            GameSession run = GameSession.StartDebugRun(5, Rules);
            Accept(run, new JumpTo(3, Phase.Board));
            Accept(run, new PullLever());
            Accept(run, new JumpTo(day, phase));
            Observation now = run.Observe();
            Assert.Equal((day, phase), (now.Day, now.Phase));
            Assert.Equal(phase == Phase.Train, now.Desk.PassengersCalled == 0 && now.Desk.Pressure > 0 && now.Phase == Phase.Train);
            Assert.Equal(run.StateHash(), GameSession.Resume(run.ToSave(), Rules).StateHash());

            for (int step = 0; step < 400 && run.LegalCommands().Count > 0; step++)
            {
                IReadOnlyList<Command> legal = run.LegalCommands();
                Accept(run, legal[step * 7 % legal.Count]);
            }
        }

        [Theory]
        [MemberData(nameof(Faults))]
        public void Every_fault_can_be_brought_to_the_desk_and_solved(TellKind fault)
        {
            foreach (string seed in new[] { "1", "2", "3" })
            {
                DebugRuns runs = Play("run " + seed, "jump 2 train", "bring " + DebugKey(fault));
                PassengerTruth truth = runs.Session.Truth().Single(t => t.Place == PassengerPlace.AtTheDesk);
                Assert.Contains(truth.Case.Tells, tell => tell.Kind == fault);
                CaseResult result = Accept(runs.Session, new StampRight()).Events.OfType<PassengerStamped>().Single().Result;
                Assert.True(result.WasRight);
                Assert.Contains(result.Tells, tell => tell.WasFound);
                Assert.False(result.WasProofCancelled);
                Assert.DoesNotContain(Flap.Soot, result.Flaps);
            }
        }

        [Fact]
        public void Everybody_can_be_stamped_right_at_once()
        {
            Observation now = Play("run 21", "jump 6 train", "call", "finish right").Session.Observe();
            Assert.Equal(Phase.Board, now.Phase);
            Assert.Equal(now.Desk.PassengersOnTrain, now.Desk.Results.Count);
            Assert.All(now.Desk.Results, result => Assert.True(result.WasRight && result.Verdict != null));
            Assert.All(now.Desk.Tally!.Rows, row => Assert.Equal(0, row.Left));
        }

        [Theory]
        [InlineData("win", true)]
        [InlineData("miss", false)]
        public void The_board_ends_as_wanted(string line, bool isMet)
        {
            foreach (string before in new[] { "jump 2 dawn", "jump 2 train", "jump 2 board", "jump 2 evening" })
            {
                BoardView board = Play("run 9", before, line).Session.Observe().Board;
                Assert.Equal((BoardStage.Closed, isMet), (board.Stage, board.DutyMet));
            }

            DebugRuns pulled = Play("run 9", "jump 2 board");
            Accept(pulled.Session, new PullLever());
            Accept(pulled.Session, new ScoreBoard());
            Assert.True(ConsoleFor(pulled).Run(line).Worked);
            Assert.Equal(isMet, pulled.Session.Observe().Board.DutyMet);
        }

        [Fact]
        public void The_console_never_touches_the_real_run()
        {
            GameSession real = GameSession.Start(9, Rules);
            real.Execute(new OpenPlatform());
            real.Execute(new CallNextPassenger());
            ulong before = real.StateHash();
            foreach (string line in AllButtons().Select(button => button.Line).Concat(new[] { "solve", "win", "bring" }))
            {
                var runs = new DebugRuns(real, Rules);
                DebugConsole console = ConsoleFor(runs);
                console.Run(line);
                Assert.True(runs.Session == real ? !real.IsDebugRun : runs.Session.IsDebugRun, line);
                Assert.Equal(before, real.StateHash());
                console.Run("leave");
                Assert.Same(real, runs.Session);
            }
        }

        [Fact]
        public void Every_button_of_the_menu_works_where_it_belongs()
        {
            foreach (DebugButton button in AllButtons())
            {
                DebugRuns runs = Play("run 9", "jump 2 train", "call", "seal " + Rules.Seals[Rules.Seals.Count - 1].Id);
                if (button.Label == Rules.Seals[Rules.Seals.Count - 1].Name)
                {
                    ConsoleFor(runs).Run("unseal all");
                }

                if (button.Line == "call")
                {
                    ConsoleFor(runs).Run("skip");
                }

                DebugReply reply = ConsoleFor(runs).Run(button.Line);
                Assert.True(reply.Worked, button.Line + ": " + reply.Text);
                Assert.NotEmpty(reply.Text);
            }
        }

        [Fact]
        public void Nonsense_gets_an_answer_and_changes_nothing()
        {
            DebugRuns runs = Play("run 9", "jump 2 train");
            ulong before = runs.Session.StateHash();
            string[] lines =
            {
                "dance", "jump", "jump 0", "jump 19", "jump 2 moon", "pressure", "pressure -1", "pressure 1000", "pressure 99999999999", "evidence",
                "evidence soot 1", "evidence goods", "evidence goods 0", "evidence goods 100", "evidence goods 5 21", "seal", "seal nothing", "unseal all",
                "bring", "bring nobody", "solve", "skip", "run x",
            };
            Assert.All(lines, line =>
            {
                DebugReply reply = ConsoleFor(runs).Run(line);
                Assert.False(reply.Worked, line);
                Assert.NotEmpty(reply.Text);
            });
            Assert.Equal(before, runs.Session.StateHash());
            Assert.True(ConsoleFor(runs).Run("  ; ").Worked);
        }

        [Fact]
        public void The_truth_is_nowhere_in_what_the_player_may_know()
        {
            // Everything public that an Observation leads to.
            var seen = new HashSet<Type>();
            var open = new Queue<Type>(new[] { typeof(Observation) });
            while (open.Count > 0)
            {
                Type type = open.Dequeue();
                if (!seen.Add(type))
                {
                    continue;
                }

                foreach (Type next in type.GetProperties().Select(p => p.PropertyType).SelectMany(t => t.GetGenericArguments().Append(t.GetElementType() ?? t)))
                {
                    if (next.Assembly == typeof(Observation).Assembly)
                    {
                        open.Enqueue(next);
                    }
                }
            }

            Assert.Contains(typeof(PassengerView), seen);
            Assert.DoesNotContain(seen, type => type.Namespace == typeof(PassengerTruth).Namespace);
        }

        [Fact]
        public void Bots_never_get_a_debug_command()
        {
            GameSession run = GameSession.StartDebugRun(9, Rules);
            Assert.DoesNotContain(run.LegalCommands(), command => command.GetType().Namespace == typeof(JumpTo).Namespace);
        }

        private static IEnumerable<Command> OneOfEach() => new Command[]
        {
            new JumpTo(2, Phase.Train), new SetPressure(5), new GiveEvidence(Suit.Goods, 5), new GiveSeal(Rules.Seals[0].Id), new RemoveSeal(Rules.Seals[0].Id),
            new BringPassenger(PassengerType.Clean), new SkipPassenger(), new StampRight(), new FinishTrainRight(), new CloseBoard(true),
        };

        private static IEnumerable<DebugButton> AllButtons() =>
            DebugMenu.Tabs(new GameText(Content), Rules).SelectMany(tab => tab.Groups).SelectMany(group => group.Buttons);

        private static string DebugKey(TellKind fault) => AllButtons().Single(button => button.Label == new GameText(Content).NameOf(fault) && button.Line.StartsWith("bring ", StringComparison.Ordinal)).Line.Substring(6);

        private static DebugConsole ConsoleFor(DebugRuns runs) => new DebugConsole(runs, new GameText(Content), Rules, () => 77);

        private static DebugRuns Play(params string[] lines)
        {
            var runs = new DebugRuns(GameSession.Start(9, Rules), Rules);
            DebugConsole console = ConsoleFor(runs);
            foreach (string line in lines)
            {
                DebugReply reply = console.Run(line);
                Assert.True(reply.Worked, line + ": " + reply.Text);
            }

            return runs;
        }

        private static CommandResult Accept(GameSession run, Command command)
        {
            CommandResult result = run.Execute(command);
            Assert.True(result.Accepted, command.GetType().Name + ": " + result.Rejection);
            return result;
        }

        private sealed class Files : ISaveStorage
        {
            private readonly Dictionary<string, byte[]> _files;

            public Files(Dictionary<string, byte[]> files)
            {
                _files = files;
            }

            public byte[]? Read(string name) => _files.TryGetValue(name, out byte[]? file) ? file : null;

            public void Write(string name, byte[] data) => _files[name] = data;
        }
    }
}
