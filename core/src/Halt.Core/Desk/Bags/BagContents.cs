#nullable enable
using System.Collections.Generic;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// The real voxels of one packed bag, built from its record. The scale, the plate, the pry bar
    /// and the eye all work on these. It is never saved.
    /// </summary>
    internal sealed class BagContents
    {
        /// <summary>A thing counts as found once this many of its voxels lie open.</summary>
        private const int VoxelsToRecognise = 8;

        private readonly VoxelBox[] _itemBoxes;

        public BagContents(BagRecord record, GameRules rules)
        {
            Record = record;
            Interior = rules.EmptyBag(record.ModelId);
            VoxelVolume volume = Interior.Volume.Clone();
            _itemBoxes = new VoxelBox[record.Items.Count];
            for (int i = 0; i < _itemBoxes.Length; i++)
            {
                PackedItem item = record.Items[i];
                VoxelVolume turned = TurnedItem(item, rules);
                volume.Place(turned, item.X, item.Y, item.Z);
                _itemBoxes[i] = new VoxelBox(
                    item.X, item.Y, item.Z, item.X + turned.SizeX, item.Y + turned.SizeY, item.Z + turned.SizeZ);
            }

            Whole = volume;

            // Pieces that were cut out lie on the scale too, so prying never makes honest papers look wrong.
            MassMoment moment = Balance.Of(volume, rules.Materials);
            Grams = checked((int)moment.Grams(Interior.Model.VoxelMillimetres));
            Lean = LeanOf(Interior, moment);
            ExpectedLean = LeanOf(Interior, MomentOf(Interior, OpenItems(), rules));
        }

        public BagRecord Record { get; }

        public BagInterior Interior { get; }

        /// <summary>The closed bag before any cut.</summary>
        public VoxelVolume Whole { get; }

        /// <summary>What the scale shows.</summary>
        public int Grams { get; }

        /// <summary>Which way the bag pulls the scale.</summary>
        public Lean Lean { get; }

        /// <summary>Which way it should pull with nothing in it but the things in the open rooms.</summary>
        public Lean ExpectedLean { get; }

        /// <summary>The weight of a bag with these things in it, worked out from its parts.</summary>
        public static MassMoment MomentOf(BagInterior interior, IEnumerable<PackedItem> items, GameRules rules)
        {
            MassMoment sum = interior.Moment;
            foreach (PackedItem item in items)
            {
                sum = sum.Plus(Balance.Of(TurnedItem(item, rules), rules.Materials).Moved(item.X, item.Y, item.Z));
            }

            return sum;
        }

        public static Lean LeanOf(BagInterior interior, MassMoment moment) =>
            Balance.Lean(moment, interior.Volume.SizeX, interior.Volume.SizeZ, interior.Model.VoxelMillimetres);

        public VoxelBox BoxOf(int item) => _itemBoxes[item];

        /// <summary>True when the item, by its place in the record, lies where opening the bag shows it.</summary>
        public bool LiesOpen(int item)
        {
            foreach (VoxelBox room in Interior.Rooms)
            {
                if (room.Contains(_itemBoxes[item]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The closed bag with holes in it.</summary>
        public VoxelVolume After(IReadOnlyList<BagCut> cuts)
        {
            VoxelVolume volume = Whole.Clone();
            foreach (BagCut cut in cuts)
            {
                volume.Fill(cut.Removed, VoxelVolume.Air);
            }

            return volume;
        }

        /// <summary>The same bag without its front. What is hidden in the front goes with it unseen.</summary>
        public VoxelVolume Opened(VoxelVolume closed)
        {
            VoxelVolume volume = closed.Clone();
            foreach (VoxelBox room in Interior.Rooms)
            {
                volume.Fill(BagInterior.LidOf(room), VoxelVolume.Air);
            }

            return volume;
        }

        /// <summary>True when enough of the item, by its place in the record, lies open.</summary>
        public bool CanRecognise(int item, Exposure exposure) => exposure.CountExposed(_itemBoxes[item]) >= VoxelsToRecognise;

        /// <summary>True when a cut took a piece out of the item. The piece lies on the desk, so it is found.</summary>
        public bool IsTouchedBy(int item, VoxelBox removed, VoxelVolume before) =>
            before.CountSolid(_itemBoxes[item].ClippedTo(removed)) > 0;

        private static VoxelVolume TurnedItem(PackedItem item, GameRules rules) =>
            Turns.Turned(rules.World.GoodsById(item.GoodsId).Model.Volume, item.Turn);

        private IEnumerable<PackedItem> OpenItems()
        {
            for (int i = 0; i < _itemBoxes.Length; i++)
            {
                if (LiesOpen(i))
                {
                    yield return Record.Items[i];
                }
            }
        }
    }
}
