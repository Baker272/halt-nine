#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>A score with every step that led to it. The count-up, the maths panel and the bots all read this.</summary>
    public sealed class ScoreSheet
    {
        // Kind, pattern, the lengths of the seal id and the cells, and six numbers.
        private const int SmallestStep = (2 * sizeof(byte)) + (2 * sizeof(int)) + (6 * sizeof(long));

        /// <param name="steps">At least one.</param>
        internal ScoreSheet(IReadOnlyList<ScoreStep> steps)
        {
            Steps = steps;
        }

        /// <summary>In the order they count up. Never empty.</summary>
        public IReadOnlyList<ScoreStep> Steps { get; }

        public Score Total => Steps[Steps.Count - 1].TotalAfter;

        internal void Write(StateWriter writer)
        {
            writer.WriteInt(Steps.Count);
            foreach (ScoreStep step in Steps)
            {
                step.Write(writer);
            }
        }

        internal static ScoreSheet Read(StateReader reader)
        {
            var steps = new ScoreStep[reader.ReadCount(SmallestStep)];
            if (steps.Length == 0)
            {
                throw new DataFormatException("A score has no steps.");
            }

            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = ScoreStep.Read(reader);
            }

            return new ScoreSheet(steps);
        }
    }
}
