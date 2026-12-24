#nullable enable
namespace Halt.Bots.Solver
{
    /// <summary>How far a bag leans from where the solver expects it, in grams, and whether the game expects the same.</summary>
    public sealed class LeanReading
    {
        internal LeanReading(int side, int depth, bool gameAgrees)
        {
            Side = side;
            Depth = depth;
            GameAgrees = gameAgrees;
        }

        /// <summary>More than expected at the right end when positive.</summary>
        public int Side { get; }

        /// <summary>More than expected at the back when positive.</summary>
        public int Depth { get; }

        public bool GameAgrees { get; }
    }
}
