#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Bots.Solver
{
    /// <summary>
    /// Plays whole runs with the solver and holds every case against the Fairness Contract
    /// (Master 5.5). Each train is played twice, once sensibly and once looking at everything.
    /// </summary>
    public sealed class FairnessAudit
    {
        /// <summary>Contract point 3.</summary>
        public const int MostForFirstTell = 4;

        /// <summary>Contract point 2.</summary>
        private const int FewestTells = 2;

        private FairnessAudit(IReadOnlyList<SolvedCase> sensible, IReadOnlyList<SolvedCase> thorough, IReadOnlyList<Disagreement> disagreements)
        {
            Sensible = sensible;
            Thorough = thorough;
            Disagreements = disagreements;
        }

        /// <summary>In the same order as <see cref="Thorough"/>, so the same place is the same person.</summary>
        public IReadOnlyList<SolvedCase> Sensible { get; }

        public IReadOnlyList<SolvedCase> Thorough { get; }

        public IReadOnlyList<Disagreement> Disagreements { get; }

        /// <summary>Plays full runs, one per seed from 0, until there are at least this many cases.</summary>
        public static FairnessAudit Run(GameRules rules, int cases)
        {
            var catalogue = new Catalogue(rules);
            return Joined(Seeds(rules, cases).Select(seed => PlayRun(Simulation.StartRun(seed, rules), seed, RunLayout.Days, rules, catalogue)));
        }

        /// <summary>Plays only the first day of a player's very first run, once per seed from 0.</summary>
        public static FairnessAudit RunFirstDays(GameRules rules, int days)
        {
            var catalogue = new Catalogue(rules);
            var options = new RunOptions(isFirstRun: true);
            return Joined(Enumerable.Range(0, days).AsParallel().AsOrdered()
                .Select(seed => PlayRun(Simulation.StartRun((ulong)seed, rules, options), (ulong)seed, 1, rules, catalogue)));
        }

        /// <summary>Plays the same runs once with one kind of solver. For balance reports.</summary>
        public static IReadOnlyList<SolvedCase> Play(GameRules rules, int cases, Care care, int? pressurePerPassenger = null)
        {
            var catalogue = new Catalogue(rules);
            return Seeds(rules, cases).SelectMany(seed =>
            {
                var solved = new List<SolvedCase>();
                PlayDays(Simulation.StartRun(seed, rules), RunLayout.Days, run => solved.AddRange(new CaseSolver(catalogue, care, pressurePerPassenger).PlayTrain(run)));
                return solved;
            }).ToList();
        }

        /// <summary>Lets one player work the first days of many runs, one per seed from 0, and gives back its cases run by run.</summary>
        public static IReadOnlyList<IReadOnlyList<SolvedCase>> PlayRuns(GameRules rules, int runs, int days, RunOptions options, IDeskPlayer player) =>
            Enumerable.Range(0, runs).AsParallel().AsOrdered().Select(seed =>
            {
                var solved = new List<SolvedCase>();
                PlayDays(Simulation.StartRun((ulong)seed, rules, options), days, run => solved.AddRange(player.PlayTrain(run)));
                return (IReadOnlyList<SolvedCase>)solved;
            }).ToList();

        /// <summary>True when the game accepts these facts as proof of that tell.</summary>
        public static bool Proves(Finding finding, Tell tell) => Proves(finding.Wrong, finding.Against, tell);

        internal static bool Proves(FactRef wrong, FactRef? against, Tell tell)
        {
            if (against == null)
            {
                return tell.EnoughAlone && wrong.Equals(tell.Fact.Ref);
            }

            return (wrong.Equals(tell.Fact.Ref) && tell.Against.Any(f => f.Ref.Equals(against.Value))) ||
                (against.Value.Equals(tell.Fact.Ref) && tell.Against.Any(f => f.Ref.Equals(wrong)));
        }

        private static FairnessAudit Joined(IEnumerable<FairnessAudit> runs)
        {
            FairnessAudit[] parts = runs.ToArray();
            return new FairnessAudit(
                parts.SelectMany(p => p.Sensible).ToList(),
                parts.SelectMany(p => p.Thorough).ToList(),
                parts.SelectMany(p => p.Disagreements).ToList());
        }

        private static FairnessAudit PlayRun(Simulation start, ulong seed, int days, GameRules rules, Catalogue catalogue)
        {
            var sensible = new List<SolvedCase>();
            var thorough = new List<SolvedCase>();
            var disagreements = new List<Disagreement>();
            PlayDays(start, days, run =>
            {
                Simulation copy = Simulation.FromSnapshot(run.TakeSnapshot(), rules);
                TallyView tally = run.Observe().Desk.Tally!;
                int first = thorough.Count;
                IReadOnlyList<SolvedCase> train = new CaseSolver(catalogue, Care.Sensible).PlayTrain(run);
                foreach (SolvedCase solved in train)
                {
                    sensible.Add(solved);
                    CheckStamp(solved, Report(solved));
                    SolvedCase whole = LookAtEverything(copy, solved, catalogue);
                    thorough.Add(whole);
                    CheckTells(whole, Report(whole));
                    if (whole != solved)
                    {
                        CheckStamp(whole, Report(whole));
                    }
                }

                CheckTally(run.Observe().Day, tally, thorough.Skip(first).ToList());
            });
            return new FairnessAudit(sensible, thorough, disagreements);

            // The rulebook says that the tally is right about everybody it counts, so the solver counts for itself.
            void CheckTally(int day, TallyView tally, List<SolvedCase> train)
            {
                List<SolvedCase> inTally = tally.HasUncounted ? train.Take(train.Count - 1).ToList() : train;
                foreach (TallyRow row in tally.Rows)
                {
                    int counted = inTally.Count(c => c.Findings.Any(f => f.Suit == row.Suit));
                    if (row.Count != counted || row.Left != counted)
                    {
                        disagreements.Add(new Disagreement(seed, day, 0, 5, "The tally says " + row.Count + " for " + row.Suit + " and the solver counted " + counted + "."));
                    }
                }
            }

            Action<int, string> Report(SolvedCase solved) => (point, what) =>
                disagreements.Add(new Disagreement(seed, solved.Day, solved.Result.PersonId, point, what));
        }

        private static ParallelQuery<ulong> Seeds(GameRules rules, int cases)
        {
            int perRun = Enumerable.Range(1, RunLayout.Days).Sum(day => rules.Desk.PassengersOnDay(day));
            return Enumerable.Range(0, (cases + perRun - 1) / perRun).AsParallel().AsOrdered().Select(seed => (ulong)seed);
        }

        /// <summary>Plays that many days of a new run and hands it over each morning when the train stands at the platform.</summary>
        internal static void PlayDays(Simulation run, int days, Action<Simulation> playTrain)
        {
            for (int day = 1; day <= days; day++)
            {
                Do(run, new OpenPlatform());
                playTrain(run);
                Do(run, new SendTrain());
                PlayBoard(run);
                Do(run, new EndDay());
            }
        }

        /// <summary>Someone in whom the solver found nothing was looked at with every tool the first time already.</summary>
        private static SolvedCase LookAtEverything(Simulation copy, SolvedCase first, Catalogue catalogue)
        {
            if (first.Findings.Count > 0)
            {
                return new CaseSolver(catalogue, Care.Thorough).PlayNext(copy);
            }

            Do(copy, new CallNextPassenger());
            Do(copy, new Stamp(first.Stamp));
            return first;
        }

        /// <summary>Point 7: every case can be settled.</summary>
        private static void CheckStamp(SolvedCase solved, Action<int, string> report)
        {
            if (!solved.Result.WasRight)
            {
                report(7, "The solver stamped " + solved.Stamp + " and the game wanted " + solved.Result.RightVerdict +
                    ". Solver: " + Join(solved.Findings) + ". Game: " + Join(solved.Result.Tells.Select(t => t.Kind)) + ".");
            }
        }

        private static void CheckTells(SolvedCase solved, Action<int, string> report)
        {
            IReadOnlyList<Tell> tells = solved.Result.Tells;
            foreach (Finding finding in solved.Findings.Where(f => !tells.Any(t => Proves(f, t))))
            {
                report(7, "The solver found something the game does not know. " + finding);
            }

            foreach (Tell tell in tells.Where(t => !solved.Findings.Any(f => Proves(f, t))))
            {
                report(5, "The solver could not find " + tell.Kind + " at " + tell.Fact.Ref + " from the rulebook.");
            }

            if (solved.Bag is { GameAgrees: false })
            {
                report(5, "The solver expects the bag to lean another way than the game says.");
            }

            foreach (Finding cited in solved.Cited.Where(f => tells.Any(t => Proves(f, t) && !t.WasFound)))
            {
                report(6, "A right citation was not marked as found. " + cited);
            }

            if (solved.Result.Type == PassengerType.Clean)
            {
                if (tells.Count > 0)
                {
                    report(4, "A clean person has " + Join(tells.Select(t => t.Kind)) + ".");
                }

                return;
            }

            int independent = CountIndependent(tells, solved.Findings);
            if (independent < FewestTells)
            {
                report(2, "Only " + independent + " independent tells: " + Join(tells.Select(t => t.Kind)) + ".");
            }

            List<int> costs = solved.Findings.Where(f => tells.Any(t => Proves(f, t))).Select(f => f.Cost).ToList();
            if (costs.Count == 0 || costs.Min() > MostForFirstTell)
            {
                report(3, "The cheapest tell costs " + (costs.Count == 0 ? "more than there is" : costs.Min().ToString()) + ".");
            }
        }

        /// <summary>
        /// The weight and the lean come from the same mass, and a shadow and the goods cut out from
        /// under it are the same thing. Each such pair counts once.
        /// </summary>
        private static int CountIndependent(IReadOnlyList<Tell> tells, IReadOnlyList<Finding> findings)
        {
            var roots = new HashSet<string>();
            foreach (Tell tell in tells)
            {
                bool isHidden = tell.Fact.Ref.Source == FactSource.Plate ||
                    (tell.Fact.Ref.Source == FactSource.Bag && findings.Any(f => f.IsHidden && f.Wrong.Equals(tell.Fact.Ref)));
                roots.Add(isHidden ? "hidden" : tell.Fact.Ref.Source == FactSource.Scale ? "scale" : tell.Fact.Ref.ToString());
            }

            return roots.Count;
        }

        /// <summary>Gets through the Board without trying to win.</summary>
        private static void PlayBoard(Simulation run)
        {
            while (run.Observe().Board.Stage == BoardStage.Pinning)
            {
                Do(run, new PullLever());
                Do(run, new ScoreBoard());
            }

            Do(run, new LeaveBoard());
        }

        private static string Join<T>(IEnumerable<T> parts)
        {
            string text = string.Join(", ", parts);
            return text.Length == 0 ? "nothing" : text;
        }

        private static void Do(Simulation run, Command command)
        {
            Rejection rejection = run.Execute(command).Rejection;
            if (rejection != Rejection.None)
            {
                throw new InvalidOperationException(command.GetType().Name + " was refused: " + rejection + ".");
            }
        }
    }
}
