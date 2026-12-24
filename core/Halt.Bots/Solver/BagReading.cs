#nullable enable
namespace Halt.Bots.Solver
{
    /// <summary>What the scale says about a bag that was opened, next to what the solver expects. All in grams.</summary>
    public sealed class BagReading
    {
        internal BagReading(int side, int depth, int weight, int unseen, int overWaybill, bool gameAgrees)
        {
            Side = side;
            Depth = depth;
            Weight = weight;
            Unseen = unseen;
            OverWaybill = overWaybill;
            GameAgrees = gameAgrees;
        }

        /// <summary>More than expected at the right end when positive.</summary>
        public int Side { get; }

        /// <summary>More than expected at the back when positive.</summary>
        public int Depth { get; }

        public int Weight { get; }

        /// <summary>What is left of the weight without the empty bag and the things in view: the clothes, and whatever is hidden.</summary>
        public int Unseen { get; }

        /// <summary>How much more it weighs than the waybill says.</summary>
        public int OverWaybill { get; }

        /// <summary>True when the game expects the same lean.</summary>
        public bool GameAgrees { get; }
    }
}
