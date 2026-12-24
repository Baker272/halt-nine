#nullable enable
using System;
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
    }

    /// <summary>One line of the maths, with the numbers after it.</summary>
    public sealed class ScoreStep
    {
        internal ScoreStep(ScoreStepKind kind, PatternKind? pattern, IReadOnlyList<int> cells, int proof, int weight, long proofAfter, long weightAfter)
        {
            Kind = kind;
            Pattern = pattern;
            Cells = cells;
            Proof = proof;
            Weight = weight;
            ProofAfter = proofAfter;
            WeightAfter = weightAfter;
            TotalAfter = Score.Of(proofAfter, weightAfter);
        }

        public ScoreStepKind Kind { get; }

        /// <summary>The pattern this step belongs to. Null when there is none.</summary>
        public PatternKind? Pattern { get; }

        /// <summary>The cells to light up. Empty when no cell holds a value.</summary>
        public IReadOnlyList<int> Cells { get; }

        /// <summary>The Proof this step adds.</summary>
        public int Proof { get; }

        /// <summary>The Weight this step adds.</summary>
        public int Weight { get; }

        public long ProofAfter { get; }

        public long WeightAfter { get; }

        /// <summary>Proof x Weight so far. After the last step this is the score.</summary>
        public Score TotalAfter { get; }

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteByte((byte)(Pattern ?? 0));
            writer.WriteInt(Cells.Count);
            foreach (int cell in Cells)
            {
                writer.WriteByte((byte)cell);
            }

            writer.WriteInt(Proof);
            writer.WriteInt(Weight);
            writer.WriteLong(ProofAfter);
            writer.WriteLong(WeightAfter);
        }

        internal static ScoreStep Read(StateReader reader)
        {
            var kind = (ScoreStepKind)reader.ReadByte();
            var pattern = (PatternKind)reader.ReadByte();
            var cells = new int[reader.ReadCount(sizeof(byte))];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = reader.ReadByte();
                if (!BoardGrid.IsCell(cells[i]))
                {
                    throw new DataFormatException("A scored cell is not on the Board.");
                }
            }

            if (kind < ScoreStepKind.Pattern || kind > ScoreStepKind.HighestFlap || pattern > PatternKind.Crossing)
            {
                throw new DataFormatException("Unknown scoring step.");
            }

            int proof = reader.ReadInt();
            int weight = reader.ReadInt();
            try
            {
                return new ScoreStep(kind, pattern == 0 ? (PatternKind?)null : pattern, cells, proof, weight, reader.ReadLong(), reader.ReadLong());
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new DataFormatException("A scoring step has impossible numbers.");
            }
        }
    }
}
