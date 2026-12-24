#nullable enable
using System.Collections.Generic;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Keeps the voxels of the bag on the desk, so that they are built once and not at every look.
    /// Everything here follows from the record and the cuts. Nothing here is saved.
    /// </summary>
    internal sealed class BagOnDesk
    {
        private readonly byte _filler;
        private readonly MaterialTable _materials;
        private readonly Dictionary<int, VoxelVolume> _closed = new Dictionary<int, VoxelVolume>();
        private readonly Dictionary<int, XRayPlate> _plates = new Dictionary<int, XRayPlate>();
        private readonly Dictionary<(bool Open, int Cuts), Exposure> _exposures = new Dictionary<(bool, int), Exposure>();
        private readonly Dictionary<(bool Open, int Cuts), VoxelVolume> _seen = new Dictionary<(bool, int), VoxelVolume>();

        public BagOnDesk(int personId, BagRecord record, GameRules rules)
        {
            PersonId = personId;
            Contents = new BagContents(record, rules);
            _materials = rules.Materials;
            _filler = _materials.ByKey(rules.Desk.PanelMaterial).Id;
        }

        public int PersonId { get; }

        public BagContents Contents { get; }

        /// <summary>The closed bag after the first cuts of the list.</summary>
        public VoxelVolume Closed(IReadOnlyList<BagCut> cuts, int count)
        {
            if (!_closed.TryGetValue(count, out VoxelVolume? volume))
            {
                var made = new List<BagCut>();
                for (int i = 0; i < count; i++)
                {
                    made.Add(cuts[i]);
                }

                volume = Contents.After(made);
                _closed.Add(count, volume);
            }

            return volume;
        }

        public XRayPlate Plate(IReadOnlyList<BagCut> cuts, int count)
        {
            if (!_plates.TryGetValue(count, out XRayPlate? plate))
            {
                plate = new XRayPlate(Closed(cuts, count), _materials);
                _plates.Add(count, plate);
            }

            return plate;
        }

        public Exposure ExposureOf(bool open, IReadOnlyList<BagCut> cuts)
        {
            if (!_exposures.TryGetValue((open, cuts.Count), out Exposure? exposure))
            {
                VoxelVolume closed = Closed(cuts, cuts.Count);
                exposure = new Exposure(open ? Contents.Opened(closed) : closed);
                _exposures.Add((open, cuts.Count), exposure);
            }

            return exposure;
        }

        /// <summary>What the bag looks like from outside, with everything unseen filled in.</summary>
        public VoxelVolume Seen(bool open, IReadOnlyList<BagCut> cuts)
        {
            if (!_seen.TryGetValue((open, cuts.Count), out VoxelVolume? seen))
            {
                seen = ExposureOf(open, cuts).SeenVolume(_filler);
                seen.Freeze();
                _seen.Add((open, cuts.Count), seen);
            }

            return seen;
        }
    }
}
