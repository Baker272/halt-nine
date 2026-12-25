#nullable enable
namespace Halt.Bots.Solver
{
    /// <summary>
    /// How a player decides whether a bag is worth the Pressure. The numbers are shares of the
    /// counted passengers that are left, in the row for bags of the conductor's tally: 0.5 means "every second
    /// one still has something". Above 1 is never, and 0 takes any chance there is.
    /// </summary>
    public sealed class BagPlan
    {
        public const double Never = 2;

        /// <param name="search">Weighs and opens the bag of somebody whose papers and story are clean.</param>
        /// <param name="hunt">Weighs the bag of somebody who is caught already.</param>
        /// <param name="plate">Takes a plate for somebody who is caught already and whose bag weighs as it should.</param>
        /// <param name="usesTally">Without it every share counts as 1.</param>
        public BagPlan(double search, double hunt = Never, double plate = Never, bool usesTally = true)
        {
            Search = search;
            Hunt = hunt;
            Plate = plate;
            UsesTally = usesTally;
        }

        public double Search { get; }

        public double Hunt { get; }

        public double Plate { get; }

        public bool UsesTally { get; }
    }
}
