#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Bots.Solver;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Cli
{
    /// <summary>
    /// Plays runs in which every day has the same theme, one theme after the other. For each it prints
    /// whether the solver settles every case, and whether careful smugglers look like honest people,
    /// as Markdown. A theme that fitted one group better than the other would be a hint about guilt.
    /// </summary>
    internal static class ThemeReport
    {
        /// <summary>
        /// Standard deviations. About a hundred things are compared for each theme, and the largest of so
        /// many differences is seldom above this by luck alone.
        /// </summary>
        private const double SurelyNotLuck = 4.5;

        /// <summary>
        /// The largest gap on the scale that SolverTests allow. Where luck alone can make a larger one, too few
        /// careful smugglers carried that bag to say anything. Play more cases then.
        /// </summary>
        private const double LargestGap = 0.2;

        /// <returns>True when nothing was unfair.</returns>
        public static bool Print(GameRules rules, int casesPerTheme)
        {
            bool isFair = true;
            Console.WriteLine("| Theme | Cases | Not fair | Honest | Careful | Largest gap on the scale | From luck | Largest difference in what shows |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|");
            foreach (DayTheme theme in rules.World.Themes)
            {
                GameRules always = WithOnly(theme, rules);
                FairnessAudit audit = FairnessAudit.Run(always, casesPerTheme);
                IReadOnlyList<BagSpread> bags = BagSpread.Of(audit.Thorough);
                (BagSpread bag, BagSpread.Row row) = bags.SelectMany(b => b.Rows.Select(r => (b, r))).OrderByDescending(p => p.r.Gap / p.b.GapFromLuck).First();
                List<Look> looks = Enumerable.Range(0, casesPerTheme / PassengersPerRun(rules)).AsParallel().AsOrdered()
                    .SelectMany(seed => PlayRun((ulong)seed, always)).ToList();
                List<Look> honest = looks.Where(l => l.Result.Type == PassengerType.Clean).ToList();
                List<Look> careful = looks.Where(l => IsCareful(l.Result)).ToList();
                (string what, double inHonest, double inCareful, double deviations) = LargestDifference(honest, careful);
                Console.WriteLine("| " + theme.Term.Name + " | " + audit.Sensible.Count + " | " + audit.Disagreements.Count + " | " + honest.Count + " | " + careful.Count +
                    " | " + Number(row.Gap) + " (" + row.Name + ", " + bag.BagModelId + ") | " + Number(bag.GapFromLuck) +
                    " | " + what + ": " + Percent(inHonest) + " and " + Percent(inCareful) + ", " + Number(deviations) + " deviations |");
                isFair &= audit.Disagreements.Count == 0 && deviations < SurelyNotLuck &&
                    bags.All(b => b.GapFromLuck > LargestGap || b.Rows.All(r => r.Gap <= LargestGap));
            }

            return isFair;
        }

        /// <summary>The same game in which every day after the first has this theme.</summary>
        private static GameRules WithOnly(DayTheme theme, GameRules rules)
        {
            WorldDefinition world = rules.World;
            var narrow = new WorldDefinition(world.Regions, world.Places, world.Purposes, world.People, world.Goods, new[] { theme });
            return new GameRules(rules.Desk, narrow, rules.Board, rules.Materials, rules.Models, rules.Seals, rules.ContentHash);
        }

        private static int PassengersPerRun(GameRules rules) => Enumerable.Range(1, RunLayout.Days).Sum(rules.Desk.PassengersOnDay);

        /// <summary>Hides something, and the scale says nothing about it.</summary>
        private static bool IsCareful(CaseResult result) =>
            result.Tells.Any(t => t.Kind == TellKind.SomethingHidden) && result.Tells.All(t => t.Fact.Ref.Source != FactSource.Scale);

        private static (string What, double InHonest, double InCareful, double Deviations) LargestDifference(List<Look> honest, List<Look> careful)
        {
            Dictionary<(string Kind, string What), int> inHonest = Count(honest);
            Dictionary<(string Kind, string What), int> inCareful = Count(careful);
            return inHonest.Keys.Union(inCareful.Keys).OrderBy(key => key).Select(key =>
            {
                int allHonest = honest.Count(l => l.Kinds.Contains(key.Kind));
                int allCareful = careful.Count(l => l.Kinds.Contains(key.Kind));
                double a = (double)inHonest.GetValueOrDefault(key) / allHonest;
                double b = (double)inCareful.GetValueOrDefault(key) / allCareful;
                double all = (double)(inHonest.GetValueOrDefault(key) + inCareful.GetValueOrDefault(key)) / (allHonest + allCareful);
                double spread = Math.Sqrt(all * (1 - all) * ((1.0 / allHonest) + (1.0 / allCareful)));
                return (key.Kind + " " + key.What, a, b, spread == 0 ? 0 : Math.Abs(a - b) / spread);
            }).OrderByDescending(d => d.Item4).First();
        }

        private static Dictionary<(string Kind, string What), int> Count(List<Look> looks) =>
            looks.SelectMany(l => l.Shown).GroupBy(shown => shown).ToDictionary(g => g.Key, g => g.Count());

        /// <summary>Weighs and opens every bag, notes what shows, and passes everyone.</summary>
        private static List<Look> PlayRun(ulong seed, GameRules rules)
        {
            var looks = new List<Look>();
            Simulation run = Simulation.StartRun(seed, rules);
            for (int day = 1; day <= RunLayout.Days; day++)
            {
                Do(new OpenPlatform());
                for (int left = run.Observe().Desk.PassengersOnTrain; left > 0; left--)
                {
                    Do(new CallNextPassenger());
                    Do(new Weigh());
                    Do(new OpenBag());
                    PassengerView person = run.Observe().Desk.Passenger!;
                    Do(new Stamp(Verdict.Pass));
                    if (day > 1)
                    {
                        looks.Add(new Look(person, run.Observe().Desk.Results.Last()));
                    }
                }

                Do(new SendTrain());
                while (run.Observe().Board.Stage == BoardStage.Pinning)
                {
                    Do(new PullLever());
                    Do(new ScoreBoard());
                }

                Do(new LeaveBoard());
                Do(new EndDay());
            }

            return looks;

            void Do(Command command)
            {
                Rejection rejection = run.Execute(command).Rejection;
                if (rejection != Rejection.None)
                {
                    throw new InvalidOperationException(command.GetType().Name + " was refused: " + rejection + ".");
                }
            }
        }

        private static string Number(double value) => value.ToString("0.00", CultureInfo.InvariantCulture);

        private static string Percent(double share) => (100 * share).ToString("0.0", CultureInfo.InvariantCulture) + "%";

        /// <summary>
        /// What there is to see and hear about one person. A town or a reason that is itself wrong is left
        /// out, because the papers beside it already show that.
        /// </summary>
        private sealed class Look
        {
            public Look(PassengerView person, CaseResult result)
            {
                Result = result;
                var shown = new HashSet<(string, string)>
                {
                    ("bag", person.Bag.ModelId),
                    ("body", person.BodyId),
                    ("hat", person.HatId),
                    ("scar", person.ScarId),
                    ("things", person.Bag.Items.Count.ToString(CultureInfo.InvariantCulture)),
                    ("mentions the theme", person.MentionsTheme.ToString()),
                };
                shown.UnionWith(person.Bag.Items.Select(i => ("in the bag", i.Fact.Value.Text)));
                var wrong = new HashSet<string>(result.Tells.SelectMany(t => t.Against.Append(t.Fact)).Select(f => f.Value.Text));
                shown.UnionWith(person.Statement
                    .Where(f => (f.Value.Kind == FactKind.Purpose || f.Value.Kind == FactKind.Place) && !wrong.Contains(f.Value.Text))
                    .Select(f => (f.Ref.Field.ToString(), f.Value.Text)));
                Shown = shown;
                Kinds = new HashSet<string>(shown.Select(s => s.Item1)) { "in the bag" };
            }

            public IReadOnlyCollection<(string Kind, string What)> Shown { get; }

            /// <summary>What can be compared.</summary>
            public HashSet<string> Kinds { get; }

            public CaseResult Result { get; }
        }
    }
}
