#nullable enable
using System.Linq;
using Halt.Core.Modifiers;
using Xunit;

namespace Halt.Tests
{
    public class ModifierTests
    {
        [Fact]
        public void Adding_comes_first_then_multiplying_then_limits()
        {
            ResolvedValue result = ResolvedValue.Of(44, new[]
            {
                new Modifier("limit", ModifierKind.AtMost, 40),
                new Modifier("cold", ModifierKind.Multiply, 750),
                new Modifier("clerk", ModifierKind.Add, 11),
            });

            // (44 + 11) x 0.75 = 41.25, rounded down to 41, then at most 40.
            Assert.Equal(new[] { 55, 41, 40 }, result.Steps.Select(s => s.After));
            Assert.Equal(new[] { "clerk", "cold", "limit" }, result.Steps.Select(s => s.Modifier.SourceId));
            Assert.Equal(40, result.Value);
        }

        [Fact]
        public void Rounding_goes_down_after_every_multiplier()
        {
            var half = new Modifier("half", ModifierKind.Multiply, 500);
            Assert.Equal(1, ResolvedValue.Of(7, new[] { half, half }).Value);
            Assert.Equal(-4, ResolvedValue.Of(-7, new[] { half }).Value);
        }

        [Fact]
        public void Without_modifiers_nothing_changes()
        {
            ResolvedValue result = ResolvedValue.Of(44, new Modifier[0]);
            Assert.Equal(44, result.Value);
            Assert.Empty(result.Steps);
        }

        [Fact]
        public void A_lower_limit_lifts_the_result() =>
            Assert.Equal(1, ResolvedValue.Of(2, new[]
            {
                new Modifier("cheap", ModifierKind.Add, -5),
                new Modifier("limit", ModifierKind.AtLeast, 1),
            }).Value);
    }
}
