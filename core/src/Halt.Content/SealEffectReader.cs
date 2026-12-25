#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;

namespace Halt.Content
{
    /// <summary>
    /// The kinds of effects that seals can name, with their fields. Every multiplier is in
    /// thousandths. Keep content/schemas/seal.schema.json in step.
    /// </summary>
    internal static class SealEffectReader
    {
        private const int Most = 100000;
        private const int MostTimes = 100;

        private static readonly string[] SuitNames = { "paper", "goods", "body", "word", "coin" };

        private static readonly Dictionary<string, Func<ObjectReader, SealEffect>> Kinds = new Dictionary<string, Func<ObjectReader, SealEffect>>
        {
            ["proof_per_flap"] = reader => new ProofPerFlap(ReadSuit(reader), reader.Number("proof", 1, Most)),
            ["proof_per_pinned_flap"] = reader => new ProofPerPinnedFlap(ReadSuit(reader), reader.Number("proof", 1, Most)),
            ["pinned_value_again"] = reader => new PinnedValueAgain(reader.Number("times", 1, MostTimes)),
            ["weight_per_pattern"] = reader => new WeightPerPattern(ReadPattern(reader), reader.Number("weight", 1, Most), ReadOptionalSuit(reader)),
            ["weight_per_pattern_in_row"] = reader =>
                new WeightPerPatternInRow(ReadRow(reader), reader.Number("weight", 1, Most), ReadOptionalSuit(reader)),
            ["times_if_suits_score"] = reader =>
                new TimesIfSuitsScore(reader.Number("at_least", 1, SuitNames.Length), reader.Number("multiplier", 1, Most)),
            ["times_if_pins_score_in_rows"] = reader =>
                new TimesIfPinsScoreInRows(reader.Number("at_least", 1, BoardGrid.Rows), reader.Number("multiplier", 1, Most)),
            ["times_on_pull"] = reader => new TimesOnPull(reader.Number("pull", 1, 20), reader.Number("multiplier", 1, Most)),
        };

        /// <summary>Null when the kind is unknown, which is reported.</summary>
        public static SealEffect? Read(ObjectReader reader)
        {
            string kind = reader.Text("kind");
            if (!Kinds.TryGetValue(kind, out Func<ObjectReader, SealEffect>? read))
            {
                reader.Report("There is no effect kind \"" + kind + "\".");
                return null;
            }

            SealEffect effect = read(reader);
            reader.Finish();
            return effect;
        }

        private static Suit ReadSuit(ObjectReader reader) =>
            (Suit)(Array.IndexOf(SuitNames, reader.Choice("suit", SuitNames)) + 1);

        private static Suit? ReadOptionalSuit(ObjectReader reader)
        {
            string? name = reader.OptionalChoice("suit", SuitNames);
            return name == null ? (Suit?)null : (Suit)(Array.IndexOf(SuitNames, name) + 1);
        }

        private static PatternKind? ReadPattern(ObjectReader reader)
        {
            string? name = reader.OptionalChoice("pattern", BoardRulesReader.PatternNames);
            return name == null ? (PatternKind?)null : (PatternKind)(Array.IndexOf(BoardRulesReader.PatternNames, name) + 1);
        }

        private static int ReadRow(ObjectReader reader)
        {
            string[] rows = { "top", "middle", "bottom" };
            return Array.IndexOf(rows, reader.Choice("row", rows));
        }
    }
}
