#nullable enable
namespace Halt.Core.Board
{
    /// <summary>What a score depends on besides the board and the rack.</summary>
    public sealed class ScoreContext
    {
        /// <param name="pull">1 for the first pull of the day.</param>
        public ScoreContext(BoardRules rules, int pull)
        {
            Rules = rules;
            Pull = pull;
        }

        public BoardRules Rules { get; }

        public int Pull { get; }
    }
}
