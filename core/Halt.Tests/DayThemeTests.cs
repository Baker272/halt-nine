#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Halt.Content;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    /// <summary>What a day's train is like. Everyone may know it, and it never says who is guilty.</summary>
    public class DayThemeTests
    {
        private const int Runs = 40;

        private static WorldDefinition World => RealContent.Rules.World;

        [Fact]
        public void Every_theme_comes_up_once_before_one_comes_again()
        {
            int count = World.Themes.Count;
            Assert.True(count >= 6);
            for (ulong seed = 0; seed < 500; seed++)
            {
                DayTheme[] days = Enumerable.Range(2, RunLayout.Days - 1).Select(day => On(day, seed)!).ToArray();
                Assert.Null(On(1, seed));
                Assert.Null(On(RunLayout.Days + 1, seed));
                for (int i = 0; i < days.Length; i += count)
                {
                    DayTheme[] round = days.Skip(i).Take(count).ToArray();
                    Assert.Equal(round.Length, round.Distinct().Count());
                }

                Assert.All(days.Zip(days.Skip(1)), pair => Assert.NotSame(pair.First, pair.Second));
            }

            Assert.Equal(count, Enumerable.Range(0, 200).Select(seed => On(2, (ulong)seed)).Distinct().Count());
        }

        [Fact]
        public void Things_without_a_weight_still_turn_up()
        {
            var odds = new Odds(new Dictionary<string, int> { ["b"] = 80 });
            RandomStream random = RandomStream.Create(1, 1);
            string[] picked = Enumerable.Range(0, 10_000).Select(_ => odds.Pick(new[] { "a", "b", "new" }, id => id, random)).ToArray();
            Assert.InRange(picked.Count(id => id == "b"), 7_800, 8_200);
            Assert.InRange(picked.Count(id => id == "new"), 850, 1_150);

            var shuffled = new List<string> { "a", "b", "new" };
            odds.Shuffle(shuffled, id => id, random);
            Assert.Equal(new[] { "a", "b", "new" }, shuffled.OrderBy(id => id));
        }

        /// <summary>The honest part is made before anyone looks at the type, so a smuggler fits in exactly as well as the honest person they started as.</summary>
        [Fact]
        public void The_theme_fits_everyone_alike()
        {
            foreach (DayTheme theme in World.Themes)
            {
                for (int stream = 0; stream < 60; stream++)
                {
                    CaseDraft honest = Draft(PassengerType.Clean, theme, stream);
                    foreach (PassengerType type in new[] { PassengerType.PaperFault, PassengerType.Smuggler, PassengerType.Liar })
                    {
                        CaseDraft guilty = Draft(type, theme, stream);
                        Assert.Equal((honest.BagModelId, honest.BodyId, honest.Face[FactField.Hat]), (guilty.BagModelId, guilty.BodyId, guilty.Face[FactField.Hat]));
                    }
                }
            }
        }

        [Fact]
        public void Two_people_a_day_mention_it_and_their_seats_come_from_the_seed_alone()
        {
            for (ulong seed = 0; seed < Runs; seed++)
            {
                List<Seen> run = PlayRun(seed);
                Assert.DoesNotContain(run, p => p.Day == 1 && p.Person.MentionsTheme);
                Assert.All(run.Where(p => p.Day > 1).GroupBy(p => p.Day), day => Assert.Equal(2, day.Count(p => p.Person.MentionsTheme)));
                Assert.All(
                    run.Where(p => p.Day > 1),
                    p => Assert.Equal(ThemeOfDay.Mentions(p.Person.Number - 1, RealContent.Rules.Desk.PassengersOnDay(p.Day), p.Day, new Rolls(seed)), p.Person.MentionsTheme));
            }
        }

        [Fact]
        public void The_evening_names_the_train_that_dawn_and_two_passengers_talk_about()
        {
            GameText text = PlayedText.Text;
            for (ulong seed = 0; seed < 6; seed++)
            {
                Simulation run = Simulation.StartRun(seed, RealContent.Rules);
                string? promised = null;
                for (int day = 1; day <= RunLayout.Days; day++)
                {
                    Observation dawn = run.Observe();
                    Assert.Equal(promised, dawn.Theme?.Id);
                    Assert.Null(dawn.NextTheme);
                    if (promised != null)
                    {
                        Assert.Contains(PlayedText.Content.Strings[promised + ".today"], text.Bulletin(dawn).Select(l => l.ToString()));
                    }

                    var heard = new List<string>();
                    run.Execute(new OpenPlatform());
                    while (run.Execute(new CallNextPassenger()).Accepted)
                    {
                        Observation now = run.Observe();
                        string said = text.Greeting(now, now.Desk.Passenger!.PersonId).ToString();
                        if (now.Desk.Passenger.MentionsTheme)
                        {
                            Assert.Contains(PlayedText.Content.Strings, s => s.Value == said && s.Key.Contains("." + promised + ".", StringComparison.Ordinal));
                            heard.Add(said);
                        }

                        run.Execute(new Stamp(Verdict.Pass));
                    }

                    Assert.Equal(heard.Count, heard.Distinct().Count());
                    run.Execute(new SendTrain());
                    TestRules.PlayBoard(run);
                    Observation evening = run.Observe();
                    promised = evening.NextTheme?.Id;
                    Assert.Equal(day == RunLayout.Days, promised == null);
                    if (promised != null)
                    {
                        Assert.Equal(PlayedText.Content.Strings[promised + ".tomorrow"], text.DayEnd(evening).Last().ToString());
                    }

                    run.Execute(new EndDay());
                }
            }
        }

        [Fact]
        public void Every_manner_has_its_own_lines_about_every_theme()
        {
            var lines = new List<string>();
            foreach (DayTheme theme in World.Themes)
            {
                string[] said = Enumerable.Range(0, Voice.MannerCount * Voice.ThemeVersions).Select(id => PlayedText.Text.AboutTheTrain(theme.Term, id, 0).ToString()).ToArray();
                Assert.All(said, line => Assert.InRange(line.Length, 1, 90));
                lines.AddRange(said);
            }

            Assert.Equal(lines.Count, lines.Distinct().Count());
        }

        /// <summary>
        /// Somebody who only knows how likely things are on each kind of day guesses the theme from the reasons,
        /// towns, hats and bags of one train. If they can, a day feels like its theme.
        /// </summary>
        [Fact]
        public void One_days_passengers_tell_which_theme_it_was()
        {
            int right = 0;
            int all = 0;
            for (ulong seed = 0; seed < Runs; seed++)
            {
                foreach (IGrouping<int, Seen> day in PlayRun(seed).Where(p => p.Day > 1).GroupBy(p => p.Day))
                {
                    DayTheme guess = World.Themes.OrderByDescending(theme => day.Sum(p => Fit(p.Person, theme))).First();
                    right += guess == On(day.Key, seed) ? 1 : 0;
                    all++;
                }
            }

            Assert.True(right >= all * 0.95, right + " of " + all);

            static double Fit(PassengerView person, DayTheme theme) =>
                Chance(theme.Purposes, World.Purposes.Select(p => p.Term.Id), person.Statement.Single(f => f.Ref.Field == FactField.Purpose).Value.Text) +
                Chance(theme.Destinations, World.Places.Where(p => p.IsOnLine).Select(p => p.Term.Id), person.Statement.Single(f => f.Ref.Field == FactField.Destination).Value.Text) +
                Chance(theme.Hats, World.People.Hats.Select(h => h.Id), person.HatId) +
                Chance(theme.Bags, RealContent.Rules.Bags.Select(b => b.Id), person.Bag.ModelId) +
                person.Bag.Items.Sum(i => Math.Log(theme.Belongings.WeightOf(i.Fact.Value.Text)));

            static double Chance(Odds odds, IEnumerable<string> ids, string id) => Math.Log((double)odds.WeightOf(id) / ids.Sum(odds.WeightOf));
        }

        [Theory]
        [InlineData("purpose.wedding\": 300", "purpose.weding\": 300", "There is no purpose \"purpose.weding\".")]
        [InlineData("place.candle_row", "place.greywater", "There is no stop on the line \"place.greywater\".")]
        [InlineData("goods.loaf", "goods.service_pistol", "There is no harmless thing \"goods.service_pistol\".")]
        [InlineData("model.instrument_case", "model.boots", "There is no bag \"model.boots\".")]
        [InlineData("hat.fur_hat", "hat.crown", "There is no hat \"hat.crown\".")]
        [InlineData("purpose.wedding\": 300", "purpose.wedding\": 0", "must be from 1 to 1000.")]
        [InlineData("\"hats\": {\"hat.fur_hat\": 80}", "\"bodies\": {\"rig.porter\": 80}", "Unknown field \"bodies\".")]
        public void A_theme_can_only_weigh_what_it_may(string good, string bad, string problem)
        {
            Dictionary<string, byte[]> files = RealContent.Files();
            string themes = Encoding.UTF8.GetString(files["world/themes.json"]);
            Assert.Contains(good, themes, StringComparison.Ordinal);
            files["world/themes.json"] = Encoding.UTF8.GetBytes(themes.Replace(good, bad, StringComparison.Ordinal));
            Assert.Contains(problem, Assert.Throws<ContentException>(() => ContentLoader.Load(files)).Problems.Single(), StringComparison.Ordinal);
        }

        private static DayTheme? On(int day, ulong seed) => ThemeOfDay.Of(day, new Rolls(seed), World.Themes);

        private static CaseDraft Draft(PassengerType type, DayTheme theme, int stream) => CaseBuilder.Build(
            type, "Ada Marrable", theme, RulebookWriter.Write(2, new Rolls((ulong)stream), RealContent.Rules), RandomStream.Create((ulong)stream, 9), RealContent.Rules);

        /// <summary>Opens every bag and passes everyone.</summary>
        private static List<Seen> PlayRun(ulong seed)
        {
            var seen = new List<Seen>();
            Simulation run = Simulation.StartRun(seed, RealContent.Rules);
            for (int day = 1; day <= RunLayout.Days; day++)
            {
                run.Execute(new OpenPlatform());
                while (run.Execute(new CallNextPassenger()).Accepted)
                {
                    run.Execute(new OpenBag());
                    seen.Add(new Seen(day, run.Observe().Desk.Passenger!));
                    run.Execute(new Stamp(Verdict.Pass));
                }

                run.Execute(new SendTrain());
                TestRules.PlayBoard(run);
                run.Execute(new EndDay());
            }

            return seen;
        }

        private sealed class Seen
        {
            public Seen(int day, PassengerView person)
            {
                Day = day;
                Person = person;
            }

            public int Day { get; }

            public PassengerView Person { get; }
        }
    }
}
