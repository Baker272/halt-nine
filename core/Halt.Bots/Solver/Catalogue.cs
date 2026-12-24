#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Bots.Solver
{
    /// <summary>What anyone can look up about goods and bags: how heavy a thing is and how big a bag is.</summary>
    public sealed class Catalogue
    {
        /// <summary>A gram of the scale in density times cubic millimetres. See docs/PHYSICS.md 5.1.</summary>
        private const long DensityPerGram = 25_000;

        private readonly Dictionary<string, long> _massOfGoods;
        private readonly Dictionary<string, ModelDefinition> _bags;

        public Catalogue(GameRules rules)
        {
            _massOfGoods = rules.World.Goods.ToDictionary(g => g.Term.Id, g => Balance.Of(g.Model.Volume, rules.Materials).Mass);
            _bags = rules.Bags.ToDictionary(b => b.Id);
        }

        /// <summary>
        /// How the bag should lean, worked out without asking the game: the empty bag, plus everything
        /// that opening it showed, each with its weight in the middle of its box. The grams are what
        /// all of these weigh together.
        /// </summary>
        public (int Side, int Depth, int Grams) LeanToExpect(PassengerView passenger)
        {
            MassMoment empty = passenger.Bag.EmptyBag;
            long mass = empty.Mass;
            long momentX = empty.MomentX;
            long momentZ = empty.MomentZ;
            foreach (BagItemView item in passenger.Bag.Items.Where(i => !IsHidden(passenger, i)))
            {
                long weight = _massOfGoods[item.Fact.Value.Text];
                mass += weight;
                momentX += weight * (item.Box.LowX + item.Box.HighX);
                momentZ += weight * (item.Box.LowZ + item.Box.HighZ);
            }

            ModelDefinition bag = _bags[passenger.Bag.ModelId];
            long cube = (long)bag.VoxelMillimetres * bag.VoxelMillimetres * bag.VoxelMillimetres;
            return (Lean(momentX, bag.Volume.SizeX), Lean(momentZ, bag.Volume.SizeZ), (int)(mass * cube / DensityPerGram));

            int Lean(long moment, int size) => (int)((moment - (mass * size)) * cube / (size * DensityPerGram));
        }

        /// <summary>True for things in a hiding place. Without a plate nobody knows where those are, and nothing in one was found.</summary>
        internal static bool IsHidden(PassengerView passenger, BagItemView item) =>
            passenger.Plate != null && passenger.Plate.Places.Any(p => p.Contains(item.Box));
    }
}
