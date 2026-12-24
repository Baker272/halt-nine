#nullable enable
using System;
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
        private readonly VoxelBox[] _itemBoxes;

        public BagContents(BagRecord record, GameRules rules)
        {
            Record = record;
            Interior = rules.EmptyBag(record.ModelId);
            VoxelVolume volume = Interior.Volume.Clone();
            foreach (FoldedCloth piece in record.Clothes)
            {
                piece.PlaceInto(volume, rules);
            }

            _itemBoxes = new VoxelBox[record.Items.Count];
            for (int i = 0; i < _itemBoxes.Length; i++)
            {
                PackedItem item = record.Items[i];
                volume.Place(rules.Turned(item).Volume, item.X, item.Y, item.Z);
                _itemBoxes[i] = BoxAround(item, rules);
                RefuseOverlap(i);
            }

            Whole = volume;

            // Pieces that were cut out lie on the scale too, so prying never makes honest papers look wrong.
            MassMoment moment = Balance.Of(volume, rules.Materials);
            Grams = checked((int)moment.Grams(Interior.Model.VoxelMillimetres));
            Lean = LeanOf(Interior, moment);
            ExpectedLean = ExpectedLeanOf(Interior, record.Items, rules);
        }

        public BagRecord Record { get; }

        public BagInterior Interior { get; }

        /// <summary>The closed bag before any cut.</summary>
        public VoxelVolume Whole { get; }

        /// <summary>What the scale shows.</summary>
        public int Grams { get; }

        /// <summary>Which way the bag pulls the scale.</summary>
        public Lean Lean { get; }

        /// <summary>
        /// Which way it should pull, as a clerk works it out: the empty bag, and each thing in the open
        /// rooms as if all its weight sat in the middle of its box. It leaves the clothes out. Honest bags are off by a little too.
        /// </summary>
        public Lean ExpectedLean { get; }

        /// <summary>The weight of a bag with these clothes and things in it, worked out from its parts.</summary>
        public static MassMoment MomentOf(BagInterior interior, MassMoment clothes, IEnumerable<PackedItem> items, GameRules rules)
        {
            MassMoment sum = interior.Moment.Plus(clothes);
            foreach (PackedItem item in items)
            {
                sum = sum.Plus(rules.Turned(item).Moment.Moved(item.X, item.Y, item.Z));
            }

            return sum;
        }

        /// <summary>See <see cref="ExpectedLean"/>. Things that lie in no open room are left out.</summary>
        public static Lean ExpectedLeanOf(BagInterior interior, IReadOnlyList<PackedItem> items, GameRules rules)
        {
            MassMoment sum = interior.Moment;
            foreach (PackedItem item in items)
            {
                VoxelBox box = BoxAround(item, rules);
                if (LiesOpen(interior, box))
                {
                    sum = sum.Plus(MassMoment.InTheMiddleOf(box, rules.Turned(item).Moment.Mass));
                }
            }

            return LeanOf(interior, sum);
        }

        /// <summary>How far the scale and the clerk are apart.</summary>
        public static Lean LeanGapOf(BagInterior interior, MassMoment clothes, IReadOnlyList<PackedItem> items, GameRules rules)
        {
            Lean real = LeanOf(interior, MomentOf(interior, clothes, items, rules));
            Lean expected = ExpectedLeanOf(interior, items, rules);
            return new Lean(real.X - expected.X, real.Z - expected.Z);
        }

        public static Lean LeanOf(BagInterior interior, MassMoment moment) =>
            Balance.Lean(moment, interior.Volume.SizeX, interior.Volume.SizeZ, interior.Model.VoxelMillimetres);

        public VoxelBox BoxOf(int item) => _itemBoxes[item];

        /// <summary>True when the item, by its place in the record, lies where opening the bag shows it.</summary>
        public bool LiesOpen(int item) => LiesOpen(Interior, _itemBoxes[item]);

        /// <summary>The name of the hiding place that the item, by its place in the record, lies in. Empty when it is in none.</summary>
        public string HidingPlaceOf(int item)
        {
            for (int i = 0; i < Interior.HidingRooms.Count; i++)
            {
                if (Interior.HidingRooms[i].Contains(_itemBoxes[item]))
                {
                    return Interior.HidingSpaces[i].Name;
                }
            }

            return "";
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
        public bool CanRecognise(int item, Exposure exposure) => exposure.CountExposed(_itemBoxes[item]) >= GoodsDefinition.VoxelsToRecognise;

        /// <summary>True when a cut took a piece out of the item. The piece lies on the desk, so it is found.</summary>
        public bool IsTouchedBy(int item, VoxelBox removed, VoxelVolume before) =>
            before.CountSolid(_itemBoxes[item].ClippedTo(removed)) > 0;

        private static VoxelBox BoxAround(PackedItem item, GameRules rules)
        {
            VoxelVolume turned = rules.Turned(item).Volume;
            return new VoxelBox(item.X, item.Y, item.Z, item.X + turned.SizeX, item.Y + turned.SizeY, item.Z + turned.SizeZ);
        }

        private static bool LiesOpen(BagInterior interior, VoxelBox box)
        {
            foreach (VoxelBox room in interior.Rooms)
            {
                if (room.Contains(box))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Being found goes by the box around a thing. If one thing lay inside the box of another,
        /// finding one would find both. Goods hidden in goods need voxels that know their owner first.
        /// </summary>
        private void RefuseOverlap(int item)
        {
            for (int other = 0; other < item; other++)
            {
                if (!_itemBoxes[other].ClippedTo(_itemBoxes[item]).IsEmpty)
                {
                    throw new InvalidOperationException(Record.Items[item].GoodsId + " lies inside the box of " + Record.Items[other].GoodsId + ".");
                }
            }
        }
    }
}
