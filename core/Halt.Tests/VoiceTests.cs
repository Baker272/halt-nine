#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Halt.Content;
using Halt.Core.Desk.Cases;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    /// <summary>How somebody talks must never say anything about the case.</summary>
    public class VoiceTests : IClassFixture<PlayedText>
    {
        private const int Topics = 20;

        private readonly PlayedText _played;

        public VoiceTests(PlayedText played)
        {
            _played = played;
        }

        [Fact]
        public void Every_manner_and_version_is_heard_equally_often()
        {
            for (int topic = 0; topic < Topics; topic++)
            {
                int run = 37 * topic;
                var heard = Enumerable.Range(0, Voice.MannerCount * Voice.Versions * Voice.Versions)
                    .Select(id => Voice.Of(id, run)).GroupBy(v => (v.Manner, v.VersionFor(topic))).ToArray();
                Assert.Equal(Voice.MannerCount * Voice.Versions, heard.Length);
                Assert.All(heard, h => Assert.Equal(Voice.Versions, h.Count()));
            }
        }

        [Fact]
        public void The_people_on_a_train_talk_differently()
        {
            for (int id = 1; id < 200; id++)
            {
                Assert.NotEqual(Voice.Of(id, 0).Manner, Voice.Of(id + 1, 0).Manner);
            }
        }

        /// <summary>
        /// For each type of passenger, counts how often each manner and each version comes up. All of them
        /// have to stay within what chance does with an even spread, which is 4 standard deviations.
        /// </summary>
        [Fact]
        public void Voices_are_spread_the_same_way_over_every_type_of_passenger()
        {
            foreach (PassengerType type in Enum.GetValues<PassengerType>())
            {
                Voice[] voices = _played.Results.Where(r => r.Type == type).Select(r => Voice.Of(r.PersonId, 0)).ToArray();
                CheckEven(type + " by manner", voices.Select(v => v.Manner), Voice.MannerCount);
                for (int topic = 0; topic < Topics; topic++)
                {
                    CheckEven(type + " by version of topic " + topic, voices.Select(v => v.VersionFor(topic).ToString()), Voice.Versions);
                }
            }
        }

        [Fact]
        public void The_first_passenger_of_a_run_can_talk_in_any_manner() =>
            Assert.Equal(Voice.MannerCount, Enumerable.Range(0, 1024).Select(run => Voice.Of(1, run).Manner).Distinct().Count());

        /// <summary>
        /// Small talk that names a thing, a town, a number or a day could be taken for a clue. Only SEAL
        /// may make them speak of the bell, because it really rings.
        /// </summary>
        [Fact]
        public void Small_talk_names_nothing_that_could_be_a_clue()
        {
            WorldDefinition world = PlayedText.Content.Rules.World;
            IEnumerable<string> names = world.Places.SelectMany(p => new[] { p.Term.Name, p.Landmark.Name })
                .Concat(world.Regions.SelectMany(r => new[] { r.Term.Name, r.SealShape.Name }))
                .Concat(world.Purposes.Select(p => p.Term.Name))
                .Concat(world.Goods.Select(g => g.Term.Name))
                .Concat(world.People.Hats.Concat(world.People.Scars).Select(t => t.Name));
            const string NumbersAndDays =
                "one|two|three|four|five|six|seven|eight|nine|ten|twelve|hundred|dozen|once|twice|first|second|third|" +
                "monday|tuesday|wednesday|thursday|friday|saturday|sunday|yesterday|tomorrow|week|month";
            const string Clues = "papers?|passport|card|bag|luggage|suitcase|photo|scar|honest|swear|promise|truth|lie|secret|hide|hiding|guilty|innocent|smuggl\\w+";
            string forbidden = string.Join("|", names.Select(n => Regex.Escape(Regex.Replace(n, "^(a|an|the|no) ", "", RegexOptions.IgnoreCase))));
            var clue = new Regex(@"\d|\b(" + forbidden + "|" + NumbersAndDays + "|" + Clues + @")\b", RegexOptions.IgnoreCase);
            KeyValuePair<string, string>[] said = PlayedText.Content.Strings.Where(s => s.Key.StartsWith("say.", StringComparison.Ordinal)).ToArray();
            Assert.Equal(Voice.MannerCount * ((Voice.Versions * 14) + (Voice.ThemeVersions * world.Themes.Count)), said.Length);
            Assert.All(said.Where(line => !line.Key.Contains(".seal.")), line => Assert.False(clue.IsMatch(line.Value), line.Key + ": " + line.Value + " (" + clue.Match(line.Value).Value + ")"));
            Assert.Equal(said.Length, said.Select(s => s.Value).Distinct().Count());
        }

        private static void CheckEven(string what, IEnumerable<string> values, int kinds)
        {
            int[] counts = values.GroupBy(v => v).Select(g => g.Count()).ToArray();
            int all = counts.Sum();
            Assert.Equal(kinds, counts.Length);
            Assert.All(counts, count =>
            {
                double expected = (double)all / kinds;
                Assert.True(Math.Abs(count - expected) <= 4 * Math.Sqrt(expected), what + ": " + count + " instead of about " + expected);
            });
        }
    }
}
