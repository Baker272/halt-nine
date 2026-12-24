#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Randomness;
using Xunit;

namespace Halt.Tests
{
    public class RandomTests
    {
        [Fact]
        public void Matches_the_published_PCG32_sequence()
        {
            RandomStream stream = RandomStream.Create(42, 54);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            foreach (uint value in expected)
            {
                Assert.Equal(value, stream.NextUInt());
            }
        }

        [Fact]
        public void Range_stays_inside_and_reaches_every_value()
        {
            RandomStream stream = RandomStream.Create(1, 1);
            var counts = new int[6];
            for (int i = 0; i < 6000; i++)
            {
                counts[stream.Range(-2, 4) + 2]++;
            }

            Assert.All(counts, count => Assert.InRange(count, 850, 1150));
        }

        [Fact]
        public void Range_handles_the_widest_span()
        {
            RandomStream stream = RandomStream.Create(1, 1);
            for (int i = 0; i < 1000; i++)
            {
                Assert.InRange(stream.Range(int.MinValue, int.MaxValue), int.MinValue, int.MaxValue - 1);
            }
        }

        [Fact]
        public void An_empty_range_is_refused() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => RandomStream.Create(1, 1).Range(3, 3));

        [Fact]
        public void Every_purpose_day_and_index_gets_its_own_numbers()
        {
            var rolls = new Rolls(77);
            var seen = new HashSet<ulong>();
            foreach (RollPurpose purpose in Enum.GetValues<RollPurpose>())
            {
                for (int day = 1; day <= 18; day++)
                {
                    for (int index = 0; index < 50; index++)
                    {
                        Assert.True(seen.Add(rolls.For(purpose, day, index).NextULong()));
                    }
                }
            }
        }

        [Fact]
        public void The_same_roll_can_be_asked_for_again() =>
            Assert.Equal(
                new Rolls(77).For(RollPurpose.CaseSeed, 3, 1).NextULong(),
                new Rolls(77).For(RollPurpose.CaseSeed, 3, 1).NextULong());
    }
}
