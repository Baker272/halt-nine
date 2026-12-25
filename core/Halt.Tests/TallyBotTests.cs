#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Bots.Solver;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Xunit;

namespace Halt.Tests
{
    /// <summary>
    /// The conductor's tally (decision 103) has to make the desk better and must not replace it. That
    /// its numbers are right is checked in <see cref="SolverTests"/>, where the solver counts for itself.
    /// </summary>
    public class TallyBotTests
    {
        private const int Runs = 40;
        private const int FirstDays = 1_000;

        private static readonly RunOptions FirstRun = new RunOptions(isFirstRun: true);

        private static GameRules Rules => RealContent.Rules;

        [Fact]
        public void Skipping_what_is_at_zero_saves_Pressure_and_costs_no_right_stamp()
        {
            List<SolvedCase> sweep = Play(new CaseSolver(new Catalogue(Rules), Care.Sensible), isFirstDay: false);
            List<SolvedCase> hunt = Play(new CaseSolver(new Catalogue(Rules), Care.WithTally), isFirstDay: false);
            Assert.All(hunt, c => Assert.True(c.Result.WasRight));

            // The tally cannot save anything on the one who got on after the count.
            Assert.True(hunt.Average(c => c.Spent) < sweep.Average(c => c.Spent) - 0.9);
            Assert.True(hunt.Average(c => c.Checks) < sweep.Average(c => c.Checks) / 1.5);
        }

        [Theory]
        [InlineData(false, ClaimHabit.Honest)]
        [InlineData(false, ClaimHabit.Random)]
        [InlineData(true, ClaimHabit.Honest)]
        [InlineData(true, ClaimHabit.Random)]
        public void Stamping_by_elimination_earns_less_than_half(bool isFirstDay, ClaimHabit claims)
        {
            int days = isFirstDay ? 1 : RunLayout.Days;
            int lessons = isFirstDay ? 2 * FirstDays : 3 * Runs;
            var guesser = new Guesser(Rules, lessons, days, isFirstDay ? FirstRun : RunOptions.Default, Hints.Tally, claims);
            double guessed = Evidence(Play(guesser, isFirstDay));
            double worked = Evidence(Play(new CaseSolver(new Catalogue(Rules), Care.WithTally), isFirstDay));
            Assert.InRange(guessed / worked, 0, 0.5);

            static int Evidence(List<SolvedCase> played) => played.Sum(c => c.Result.Flaps.Count(f => f.Suit != Suit.Soot));
        }

        [Fact]
        public void A_save_and_a_backup_bring_the_same_tally_back()
        {
            int trains = Enumerable.Range(0, 112).AsParallel().Sum(seed =>
            {
                GameSession session = GameSession.Start((ulong)seed, Rules);
                for (int day = 1; day <= RunLayout.Days; day++)
                {
                    Do(session, new OpenPlatform());
                    var storage = new Files();
                    var slot = new SaveSlot(storage, "run");
                    slot.SaveCheckpoint(session);
                    StampNext(session);
                    slot.Save(session);
                    List<(Suit, int, int)> early = Numbers(session);

                    slot.SaveCheckpoint(session);
                    StampNext(session);
                    slot.Save(session);
                    Assert.Equal(Numbers(session), Numbers(slot.Load(Rules)!.Session));

                    storage.DamageNewest();
                    LoadedRun backup = slot.Load(Rules)!;
                    Assert.Equal(1, backup.Backup);
                    Assert.Equal(early, Numbers(backup.Session));
                    FinishDay(session);
                }

                return RunLayout.Days;
            });
            Assert.True(trains >= 2_000);
        }

        private static List<SolvedCase> Play(IDeskPlayer player, bool isFirstDay) => (isFirstDay
            ? FairnessAudit.PlayRuns(Rules, FirstDays, 1, FirstRun, player)
            : FairnessAudit.PlayRuns(Rules, Runs, RunLayout.Days, RunOptions.Default, player)).SelectMany(run => run).ToList();

        private static void StampNext(GameSession session)
        {
            Do(session, new CallNextPassenger());
            Do(session, new Stamp(Verdict.Pass));
        }

        private static void FinishDay(GameSession session)
        {
            Do(session, new SendTrain());
            while (session.Observe().Board.Stage == BoardStage.Pinning)
            {
                Do(session, new PullLever());
                Do(session, new ScoreBoard());
            }

            Do(session, new LeaveBoard());
            Do(session, new EndDay());
        }

        private static List<(Suit, int, int)> Numbers(GameSession session) =>
            session.Observe().Desk.Tally!.Rows.Select(r => (r.Suit, r.Count, r.Left)).ToList();

        private static void Do(GameSession session, Command command) => Assert.Equal(Rejection.None, session.Execute(command).Rejection);

        private sealed class Files : ISaveStorage
        {
            private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
            private string _newest = "";

            public byte[]? Read(string name) => _files.TryGetValue(name, out byte[]? data) ? data : null;

            public void Write(string name, byte[] data)
            {
                _files[name] = data;
                _newest = name;
            }

            public void DamageNewest() => _files[_newest] = _files[_newest].Take(_files[_newest].Length / 2).ToArray();
        }
    }
}
