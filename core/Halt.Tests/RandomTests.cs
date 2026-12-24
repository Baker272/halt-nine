#nullable enable
using System;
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
        public void Drawing_from_the_shop_never_changes_the_cases()
        {
            RandomStreams quiet = RandomStreams.FromSeed(77);
            RandomStreams busy = RandomStreams.FromSeed(77);
            for (int i = 0; i < 100; i++)
            {
                busy.Shop.NextUInt();
            }

            Assert.Equal(quiet.Cases.NextULong(), busy.Cases.NextULong());
        }
    }
}
