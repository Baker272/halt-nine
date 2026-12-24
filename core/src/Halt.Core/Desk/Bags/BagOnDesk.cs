#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Keeps the voxels of the bag on the desk, so that they are built once, and only when someone looks.
    /// Everything here follows from the record and the cuts. Nothing here is saved. It remembers the bag
    /// after the newest cut and after the one before. Asking about older ones works, but builds them again.
    /// </summary>
    internal sealed class BagOnDesk
    {
        private readonly BagRecord _record;
        private readonly GameRules _rules;
        private readonly byte _filler;
        private readonly List<(BagCut Cut, VoxelVolume Pieces)> _pieces = new List<(BagCut, VoxelVolume)>();

        private BagContents? _contents;
        private CutBag? _newest;
        private CutBag? _before;
        private (BagCut[] Cuts, XRayPlate Image)? _plate;

        public BagOnDesk(int personId, BagRecord record, GameRules rules)
        {
            PersonId = personId;
            Interior = rules.EmptyBag(record.ModelId);
            _record = record;
            _rules = rules;
            _filler = rules.Materials.ByKey(rules.Desk.PanelMaterial).Id;
        }

        public int PersonId { get; }

        /// <summary>The same for every bag of this model.</summary>
        public BagInterior Interior { get; }

        public BagContents Contents => _contents ??= new BagContents(_record, _rules);

        /// <summary>The closed bag after the first cuts of the list.</summary>
        public VoxelVolume Closed(IReadOnlyList<BagCut> cuts, int count) => After(cuts, count).Closed;

        /// <summary>What one cut of the list took out, in a volume as big as its box.</summary>
        public VoxelVolume PiecesOf(IReadOnlyList<BagCut> cuts, int cut)
        {
            foreach ((BagCut known, VoxelVolume kept) in _pieces)
            {
                if (known == cuts[cut])
                {
                    return kept;
                }
            }

            VoxelBox box = cuts[cut].Removed;
            VoxelVolume pieces = CopyOf(Contents.Whole, box);
            for (int i = 0; i < cut; i++)
            {
                VoxelBox gone = cuts[i].Removed.ClippedTo(box);
                if (!gone.IsEmpty)
                {
                    pieces.Fill(
                        new VoxelBox(
                            gone.LowX - box.LowX, gone.LowY - box.LowY, gone.LowZ - box.LowZ, gone.HighX - box.LowX, gone.HighY - box.LowY, gone.HighZ - box.LowZ),
                        VoxelVolume.Air);
                }
            }

            pieces.Freeze();
            _pieces.Add((cuts[cut], pieces));
            return pieces;
        }

        public XRayPlate Plate(IReadOnlyList<BagCut> cuts, int count)
        {
            if (_plate == null || !AreFirst(_plate.Value.Cuts, cuts, count))
            {
                CutBag bag = After(cuts, count);
                _plate = (bag.Cuts, new XRayPlate(bag.Closed, _rules.Materials));
            }

            return _plate.Value.Image;
        }

        public Exposure ExposureOf(bool open, IReadOnlyList<BagCut> cuts) => After(cuts, cuts.Count).ExposureOf(open);

        /// <summary>What the bag looks like from outside, with everything unseen filled in.</summary>
        public VoxelVolume Seen(bool open, IReadOnlyList<BagCut> cuts) => After(cuts, cuts.Count).Seen(open);

        /// <summary>
        /// The smallest box around everything that looks different since the newest cut of the list. A
        /// hole into a room shows the whole room, so it can be far bigger than the cut.
        /// </summary>
        public VoxelBox ChangedByNewest(bool open, IReadOnlyList<BagCut> cuts)
        {
            if (cuts.Count == 0)
            {
                return default;
            }

            CutBag before = After(cuts, cuts.Count - 1);
            return BoundsOfDifference(before.Seen(open), Seen(open, cuts));
        }

        private static VoxelVolume CopyOf(VoxelVolume volume, VoxelBox box)
        {
            var copy = new VoxelVolume(box.HighX - box.LowX, box.HighY - box.LowY, box.HighZ - box.LowZ);
            for (int z = 0; z < copy.SizeZ; z++)
            {
                for (int y = 0; y < copy.SizeY; y++)
                {
                    for (int x = 0; x < copy.SizeX; x++)
                    {
                        copy[x, y, z] = volume[box.LowX + x, box.LowY + y, box.LowZ + z];
                    }
                }
            }

            return copy;
        }

        private static VoxelBox BoundsOfDifference(VoxelVolume a, VoxelVolume b)
        {
            int lowX = a.SizeX, lowY = a.SizeY, lowZ = a.SizeZ;
            int highX = 0, highY = 0, highZ = 0;
            for (int z = 0; z < a.SizeZ; z++)
            {
                for (int y = 0; y < a.SizeY; y++)
                {
                    ReadOnlySpan<byte> rowA = a.Row(y, z);
                    ReadOnlySpan<byte> rowB = b.Row(y, z);
                    if (rowA.SequenceEqual(rowB))
                    {
                        continue;
                    }

                    int first = 0;
                    while (rowA[first] == rowB[first])
                    {
                        first++;
                    }

                    int end = rowA.Length;
                    while (rowA[end - 1] == rowB[end - 1])
                    {
                        end--;
                    }

                    lowX = Math.Min(lowX, first);
                    highX = Math.Max(highX, end);
                    lowY = Math.Min(lowY, y);
                    highY = Math.Max(highY, y + 1);
                    lowZ = Math.Min(lowZ, z);
                    highZ = z + 1;
                }
            }

            return highX == 0 ? default : new VoxelBox(lowX, lowY, lowZ, highX, highY, highZ);
        }

        /// <summary>True when the cuts already made are the first ones of the list, that many of them.</summary>
        private static bool AreFirst(BagCut[] made, IReadOnlyList<BagCut> cuts, int count)
        {
            bool areSame = made.Length == count;
            for (int i = 0; areSame && i < count; i++)
            {
                areSame = made[i] == cuts[i];
            }

            return areSame;
        }

        private CutBag After(IReadOnlyList<BagCut> cuts, int count)
        {
            if (_newest != null && AreFirst(_newest.Cuts, cuts, count))
            {
                return _newest;
            }

            if (_before != null && AreFirst(_before.Cuts, cuts, count))
            {
                return _before;
            }

            CutBag start = _newest != null && _newest.Cuts.Length < count && AreFirst(_newest.Cuts, cuts, _newest.Cuts.Length)
                ? _newest
                : new CutBag(this, Array.Empty<BagCut>(), Contents.Whole);
            CutBag made = start.With(cuts, count);
            if (_newest == null || _newest.Cuts.Length <= count)
            {
                _before = _newest;
                _newest = made;
            }

            return made;
        }

        /// <summary>The bag after some cuts, with whatever anyone has asked about it so far.</summary>
        private sealed class CutBag
        {
            private readonly BagOnDesk _desk;
            private readonly Exposure?[] _exposures = new Exposure?[2];
            private readonly VoxelVolume?[] _seen = new VoxelVolume?[2];

            public CutBag(BagOnDesk desk, BagCut[] cuts, VoxelVolume closed)
            {
                _desk = desk;
                Cuts = cuts;
                Closed = closed;
            }

            public BagCut[] Cuts { get; }

            public VoxelVolume Closed { get; }

            /// <summary>The same bag with the next cuts of the list as well, up to that many in all.</summary>
            public CutBag With(IReadOnlyList<BagCut> cuts, int count)
            {
                VoxelVolume closed = Closed.Clone();
                var made = new BagCut[count];
                for (int i = 0; i < count; i++)
                {
                    made[i] = cuts[i];
                    if (i >= Cuts.Length)
                    {
                        closed.Fill(cuts[i].Removed, VoxelVolume.Air);
                    }
                }

                return new CutBag(_desk, made, closed);
            }

            public Exposure ExposureOf(bool open) =>
                _exposures[open ? 1 : 0] ??= new Exposure(open ? _desk.Contents.Opened(Closed) : Closed);

            public VoxelVolume Seen(bool open)
            {
                VoxelVolume? seen = _seen[open ? 1 : 0];
                if (seen == null)
                {
                    seen = ExposureOf(open).SeenVolume(_desk._filler);
                    seen.Freeze();
                    _seen[open ? 1 : 0] = seen;
                }

                return seen;
            }
        }
    }
}
