#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>What a step of the count-up is about. Stored in saves. Never reuse or renumber one.</summary>
    public enum ScoreStepKind : byte
    {
        /// <summary>A pattern adds its own Proof and Weight.</summary>
        Pattern = 1,

        /// <summary>A flap adds its value to the Proof, once for each pattern it is in.</summary>
        Flap = 2,

        /// <summary>There is no pattern, so the highest flap is the whole score.</summary>
        HighestFlap = 3,

        /// <summary>A seal adds Proof or Weight.</summary>
        Seal = 4,

        /// <summary>A seal multiplies the total.</summary>
        Multiplier = 5,
    }

    /// <summary>One line of the maths, with the numbers after it.</summary>
    public sealed class ScoreStep
    {
        internal ScoreStep(
            ScoreStepKind kind,
            PatternKind? pattern,
            string? sealId,
            IReadOnlyList<int> cells,
            long proof,
            long weight,
            long multiplier,
            long proofAfter,
            long weightAfter,
            Score totalAfter)
        {
            Kind = kind;
            Pattern = pattern;
            SealId = sealId;
            Cells = cells;
            Proof = proof;
            Weight = weight;
            Multiplier = multiplier;
            ProofAfter = proofAfter;
            WeightAfter = weightAfter;
            TotalAfter = totalAfter;
        }

        public ScoreStepKind Kind { get; }

        /// <summary>The pattern this step belongs to. Null when there is none.</summary>
        public PatternKind? Pattern { get; }

        /// <summary>The seal that acts. Null when it is not a seal.</summary>
        public string? SealId { get; }

        /// <summary>The cells to light up. Empty for seals and when no cell holds a value.</summary>
        public IReadOnlyList<int> Cells { get; }

        /// <summary>The Proof this step adds.</summary>
        public long Proof { get; }

        /// <summary>The Weight this step adds.</summary>
        public long Weight { get; }

        /// <summary>The factor in thousandths. 1000 when this step does not multiply.</summary>
        public long Multiplier { get; }

        public long ProofAfter { get; }

        public long WeightAfter { get; }

        /// <summary>Proof x Weight x multipliers so far. After the last step this is the score.</summary>
        public Score TotalAfter { get; }

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteByte((byte)(Pattern ?? 0));
            writer.WriteString(SealId ?? "");
            writer.WriteInt(Cells.Count);
            foreach (int cell in Cells)
            {
                writer.WriteByte((byte)cell);
            }

            writer.WriteLong(Proof);
            writer.WriteLong(Weight);
            writer.WriteLong(Multiplier);
            writer.WriteLong(ProofAfter);
            writer.WriteLong(WeightAfter);
            writer.WriteLong(TotalAfter.Value);
        }

        internal static ScoreStep Read(StateReader reader)
        {
            var kind = (ScoreStepKind)reader.ReadByte();
            var pattern = (PatternKind)reader.ReadByte();
            string sealId = reader.ReadString();
            var cells = new int[reader.ReadCount(sizeof(byte))];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = reader.ReadByte();
                if (!BoardGrid.IsCell(cells[i]))
                {
                    throw new DataFormatException("A scored cell is not on the Board.");
                }
            }

            if (kind < ScoreStepKind.Pattern || kind > ScoreStepKind.Multiplier || pattern > PatternKind.Crossing)
            {
                throw new DataFormatException("Unknown scoring step.");
            }

            long proof = reader.ReadLong();
            long weight = reader.ReadLong();
            long multiplier = reader.ReadLong();
            long proofAfter = reader.ReadLong();
            long weightAfter = reader.ReadLong();
            long total = reader.ReadLong();
            if (total < 0)
            {
                throw new DataFormatException("A scoring step has an impossible total.");
            }

            return new ScoreStep(
                kind,
                pattern == 0 ? (PatternKind?)null : pattern,
                sealId.Length == 0 ? null : sealId,
                cells,
                proof,
                weight,
                multiplier,
                proofAfter,
                weightAfter,
                Score.Of(total, 1));
        }
    }
}
