#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Randomness;
using Xunit;

namespace Halt.Tests
{
    /// <summary>Boards are written as 15 cells: a suit letter and a value, "**" for Soot, "--" for an empty cell.</summary>
    public class ScoringTests
    {
        /// <summary>The golden examples of Master 6.4 that need no seal.</summary>
        [Theory]
        [InlineData("G4 G5 G6 P1 W2  B1 C2 W3 B2 P2  W1 B3 P3 C1 B4", 25)]
        [InlineData("P2 P3 P4 P5 P6  G1 B2 W1 C1 B1  C2 W2 B3 G2 W3", 480)]
        [InlineData("P2 G3 B4 W5 C6  G1 P3 ** B1 G2  C1 B2 P5 W2 W3", 300)]
        public void Golden_examples_match_exactly(string board, long expected) => Assert.Equal(expected, ScoreOf(board).Total.Value);

        [Theory]
        [InlineData("G4 G5 G6 G1 W2  B1 C2 W3 B2 P2  W1 B3 P3 C1 B4", "Quad 0 1 2 3")]
        [InlineData("W2 G5 G6 G1 G2  B1 C2 W3 B2 P2  W1 B3 P3 C1 B4", "Quad 1 2 3 4")]
        [InlineData("G4 G5 G6 G1 G2  B1 C2 W3 B2 P2  W1 B3 P3 C1 B4", "ThroughLine 0 1 2 3 4")]
        [InlineData("G4 P5 G6 P1 W2  B1 C2 G3 G4 G2  W1 B3 P3 C1 B4", "Trio 7 8 9")]
        [InlineData("G4 P5 W6 P1 W2  G1 C2 ** B4 P2  G2 B3 P3 C1 B4", "Stack 0 5 10")]
        [InlineData("G4 P5 W6 P1 W2  B1 G2 W3 B4 P2  W2 B3 G3 C1 B4", "Slant 0 6 12")]
        [InlineData("W4 P5 W6 P1 G2  B1 P2 W3 G4 P2  W2 B3 G3 C1 B4", "Slant 4 8 12")]
        [InlineData("G4 P5 B6 W1 C2  B1 P2 W3 B4 P2  W2 G3 ** C1 **", "CleanSheet 0 1 2 3 4")]
        public void Each_shape_is_found_once(string board, string expected) => Assert.Equal(new[] { expected }, PatternsOn(board));

        [Fact]
        public void A_crossing_also_holds_a_trio_and_a_stack()
        {
            const string board = "W1 G1 P1 B1 P2  G2 G3 G4 W2 B2  P3 G5 ** B3 C1";
            Assert.Equal(new[] { "Trio 5 6 7", "Stack 1 6 11", "Crossing 1 5 6 7 11" }, PatternsOn(board));

            // Proof: 10 + 9, 10 + 9 and 40 + 15. Weight: 1 + 1 + 4.
            Assert.Equal(93 * 6, ScoreOf(board).Total.Value);
        }

        [Fact]
        public void A_shared_flap_counts_once_in_each_of_its_patterns()
        {
            ScoreSheet sheet = ScoreOf("G6 G1 G2 P1 W2  G3 C2 ** B2 P2  G4 B3 P3 C1 **");
            Assert.Equal(2, sheet.Steps.Count(s => s.Kind == ScoreStepKind.Flap && s.Cells.Single() == 0));
            Assert.Equal((10 + 9 + 10 + 13) * 2, sheet.Total.Value);
        }

        [Theory]
        [InlineData("G4 G5 ** G6 G1  G1 C2 W3 W2 P2  G1 B3 P3 C1 B4", "Stack 0 5 10")]
        [InlineData("G4 G5 -- G6 G1  G1 C2 W3 W2 P2  G1 B3 P3 C1 B4", "Stack 0 5 10")]
        [InlineData("** ** ** ** **  ** ** ** ** **  ** ** ** ** G4", "")]
        [InlineData("-- -- -- -- --  -- -- -- -- --  -- -- -- -- G4", "")]
        [InlineData("G1 B2 W3 C4 **  -- -- -- -- --  -- -- -- -- G4", "")]
        public void Soot_and_empty_cells_match_nothing(string board, string expected) =>
            Assert.Equal(expected, string.Join(",", PatternsOn(board)));

        [Theory]
        [InlineData("G4 P5 W6 P1 W2  B1 C2 W3 B4 P2  W2 B3 G3 C1 B4", 6, "2")]
        [InlineData("** ** ** ** **  ** ** ** ** **  ** ** ** ** **", 0, "")]
        [InlineData("-- -- -- -- --  -- -- -- -- --  -- -- -- -- --", 0, "")]
        public void Without_a_pattern_the_highest_flap_is_the_score(string board, long expected, string cell)
        {
            ScoreSheet sheet = ScoreOf(board);
            ScoreStep step = Assert.Single(sheet.Steps);
            Assert.Equal(ScoreStepKind.HighestFlap, step.Kind);
            Assert.Equal(cell, string.Join(" ", step.Cells));
            Assert.Equal(expected, sheet.Total.Value);
        }

        [Fact]
        public void A_huge_total_stops_at_the_ceiling()
        {
            Score most = Score.Of(long.MaxValue, long.MaxValue);
            Assert.Equal(Score.Ceiling, most.Value);
            Assert.Equal(most, most + most);
            Assert.Equal(most, Score.Of(Score.Ceiling, 1));
            Assert.Equal(0, Score.Of(long.MaxValue, 0).Value);
        }

        /// <summary>Adds the maths up again in a second way, from a list of every possible shape.</summary>
        [Fact]
        public void On_100000_random_boards_the_steps_agree_with_the_total()
        {
            BoardRules rules = TestRules.Board();
            RandomStream luck = RandomStream.Create(1, 1);
            int withPattern = 0;
            for (int i = 0; i < 100000; i++)
            {
                // Fewer suits make more patterns, so sweep from one suit to all of them with gaps.
                int suits = 1 + (i % 7);
                var board = new CellFlap[BoardGrid.Cells];
                for (int cell = 0; cell < board.Length; cell++)
                {
                    int suit = luck.Range(1, suits + 1);
                    Flap? flap = suit == 7 ? (Flap?)null : suit == 6 ? Flap.Soot : new Flap((Suit)suit, luck.Range(1, 9));
                    board[cell] = new CellFlap(flap, false);
                }

                ScoreSheet sheet = Scoring.Score(board, Array.Empty<SealDefinition>(), new ScoreContext(rules, 1));
                long proof = 0;
                long weight = 0;
                foreach (ScoreStep step in sheet.Steps)
                {
                    proof += step.Proof;
                    weight += step.Weight;
                    Assert.Equal(proof * weight, step.TotalAfter.Value);
                }

                Assert.Equal(proof * weight, sheet.Total.Value);
                Assert.Equal(ReferenceScore(board, rules), sheet.Total.Value);
                withPattern += sheet.Steps[0].Kind == ScoreStepKind.Pattern ? 1 : 0;
            }

            Assert.InRange(withPattern, 30000, 99999);
        }

        private static long ReferenceScore(CellFlap[] board, BoardRules rules)
        {
            var shapes = new List<(PatternKind Kind, int[] Cells)>();
            for (int row = 0; row < 15; row += 5)
            {
                shapes.Add((PatternKind.ThroughLine, new[] { row, row + 1, row + 2, row + 3, row + 4 }));
                shapes.AddRange(Enumerable.Range(row, 2).Select(c => (PatternKind.Quad, new[] { c, c + 1, c + 2, c + 3 })));
                shapes.AddRange(Enumerable.Range(row, 3).Select(c => (PatternKind.Trio, new[] { c, c + 1, c + 2 })));
            }

            shapes.AddRange(Enumerable.Range(0, 5).Select(c => (PatternKind.Stack, new[] { c, c + 5, c + 10 })));
            shapes.AddRange(Enumerable.Range(0, 3).Select(c => (PatternKind.Slant, new[] { c, c + 6, c + 12 })));
            shapes.AddRange(Enumerable.Range(2, 3).Select(c => (PatternKind.Slant, new[] { c, c + 4, c + 8 })));
            shapes.AddRange(Enumerable.Range(1, 3).Select(c => (PatternKind.Crossing, new[] { c, c + 4, c + 5, c + 6, c + 10 })));

            var suits = board.Select(c => c.Flap?.Suit ?? Suit.Soot).ToArray();
            var values = board.Select(c => (long)(c.Flap?.Value ?? 0)).ToArray();
            var scoring = new List<(PatternKind Kind, int[] Cells)>();
            foreach ((PatternKind kind, int[] cells) in shapes)
            {
                bool matches = suits[cells[0]] != Suit.Soot && cells.All(c => suits[c] == suits[cells[0]]);
                bool insideLongerRun = kind <= PatternKind.Quad && scoring.Any(s => s.Kind <= PatternKind.ThroughLine && cells.All(s.Cells.Contains));
                if (matches && !insideLongerRun)
                {
                    scoring.Add((kind, cells));
                }
            }

            for (int row = 0; row < 15; row += 5)
            {
                int[] cells = Enumerable.Range(row, 5).ToArray();
                if (cells.Select(c => suits[c]).Where(s => s != Suit.Soot).Distinct().Count() == 5)
                {
                    scoring.Add((PatternKind.CleanSheet, cells));
                }
            }

            return scoring.Count == 0
                ? values.Max()
                : scoring.Sum(s => rules.ValueOf(s.Kind).Proof + s.Cells.Sum(c => values[c])) * scoring.Sum(s => (long)rules.ValueOf(s.Kind).Weight);
        }

        private static IEnumerable<string> PatternsOn(string board) => ScoreOf(board).Steps
            .Where(s => s.Kind == ScoreStepKind.Pattern)
            .Select(s => s.Pattern + " " + string.Join(" ", s.Cells));

        private static ScoreSheet ScoreOf(string board) => Scoring.Score(
            board.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ReadCell).ToArray(), Array.Empty<SealDefinition>(), new ScoreContext(TestRules.Board(), 1));

        internal static CellFlap ReadCell(string text)
        {
            // A "!" at the end means pinned.
            Flap? flap = text.TrimEnd('!') switch
            {
                "--" => null,
                "**" => Flap.Soot,
                _ => new Flap((Suit)("PGBWC".IndexOf(text[0]) + 1), text[1] - '0'),
            };
            return new CellFlap(flap, text.EndsWith('!'));
        }
    }
}
