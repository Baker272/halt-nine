#nullable enable
using System;
using System.Linq;
using Halt.Core.Modifiers;
using Xunit;

namespace Halt.Tests
{
    public class ModifierTests
    {
        private static ResolvedValue Resolve(long start, Modifier[] modifiers) =>
            ResolvedValue.Of(start, modifiers, long.MinValue, long.MaxValue);

        [Fact]
        public void Huge_effects_stop_at_a_ceiling_instead_of_failing()
        {
            var times = new Modifier("times", ModifierKind.Multiply, long.MaxValue);
            var add = new Modifier("add", ModifierKind.Add, long.MaxValue);
            long most = Resolve(long.MaxValue, new[] { add, times, times }).Value;
            Assert.True(most > int.MaxValue);
            Assert.Equal(most, Resolve(most, new[] { add, times }).Value);
            Assert.Equal(3_000_000_000, Resolve(3_000_000, new[] { new Modifier("x1000", ModifierKind.Multiply, 1_000_000) }).Value);
        }

        [Fact]
        public void Leaving_the_allowed_range_shows_up_as_a_step()
        {
            ResolvedValue result = ResolvedValue.Of(44, new[] { new Modifier("cold", ModifierKind.Add, -60) }, 0, 100);
            Assert.Equal(0, result.Value);
            Assert.Equal(new long[] { -16, 0 }, result.Steps.Select(s => s.After));
            Assert.Equal(ResolvedValue.RangeSourceId, result.Steps.Last().Modifier.SourceId);
        }

        [Fact]
        public void Adding_comes_first_then_multiplying_then_limits()
        {
            ResolvedValue result = Resolve(44, new[]
            {
                new Modifier("limit", ModifierKind.AtMost, 40),
                new Modifier("cold", ModifierKind.Multiply, 750),
                new Modifier("clerk", ModifierKind.Add, 11),
            });

            // (44 + 11) x 0.75 = 41.25, rounded down to 41, then at most 40.
            Assert.Equal(new long[] { 55, 41, 40 }, result.Steps.Select(s => s.After));
            Assert.Equal(new[] { "clerk", "cold", "limit" }, result.Steps.Select(s => s.Modifier.SourceId));
            Assert.Equal(40, result.Value);
        }

        [Fact]
        public void Rounding_goes_down_after_every_multiplier()
        {
            var half = new Modifier("half", ModifierKind.Multiply, 500);
            Assert.Equal(1, Resolve(7, new[] { half, half }).Value);
            Assert.Equal(-4, Resolve(-7, new[] { half }).Value);
        }

        [Fact]
        public void Every_kind_of_query_has_a_range()
        {
            foreach (QueryKind kind in Enum.GetValues<QueryKind>().Where(k => k != QueryKind.None))
            {
                (long lowest, long highest) = Queries.RangeOf(kind);
                Assert.True(lowest < highest);
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => Queries.RangeOf(QueryKind.None));
        }

        [Fact]
        public void Without_modifiers_nothing_changes()
        {
            ResolvedValue result = Resolve(44, new Modifier[0]);
            Assert.Equal(44, result.Value);
            Assert.Empty(result.Steps);
        }

        [Fact]
        public void A_lower_limit_lifts_the_result() =>
            Assert.Equal(1, Resolve(2, new[]
            {
                new Modifier("cheap", ModifierKind.Add, -5),
                new Modifier("limit", ModifierKind.AtLeast, 1),
            }).Value);
    }
}
