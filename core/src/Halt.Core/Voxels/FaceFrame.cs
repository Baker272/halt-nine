#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// Flat coordinates for looking straight at one side of a volume. Every tool that works from a
    /// side uses these, so a place on the bag means the same thing to the rules and to the screen.
    /// On the front and back, U is X and V is Y. On the left and right, U is Z and V is Y. On the
    /// top and bottom, U is X and V is Z. All of them count from the low end of the volume, and
    /// depth counts inward from the side.
    /// </summary>
    public sealed class FaceFrame
    {
        private readonly VoxelVolume _volume;
        private readonly int _axis;
        private readonly bool _fromHighEnd;

        public FaceFrame(VoxelVolume volume, FaceDirection face)
        {
            if (face > FaceDirection.Toward)
            {
                throw new ArgumentOutOfRangeException(nameof(face));
            }

            _volume = volume;
            _axis = (int)face / 2;
            _fromHighEnd = (int)face % 2 == 0;
            Face = face;
            SizeU = _axis == 0 ? volume.SizeZ : volume.SizeX;
            SizeV = _axis == 1 ? volume.SizeZ : volume.SizeY;
            Depth = _axis == 0 ? volume.SizeX : _axis == 1 ? volume.SizeY : volume.SizeZ;
        }

        public FaceDirection Face { get; }

        public int SizeU { get; }

        public int SizeV { get; }

        /// <summary>How many voxels lie between this side and the opposite one.</summary>
        public int Depth { get; }

        public bool Contains(int u, int v) => (uint)u < (uint)SizeU && (uint)v < (uint)SizeV;

        public byte VoxelAt(int u, int v, int depth)
        {
            int along = _fromHighEnd ? Depth - 1 - depth : depth;
            switch (_axis)
            {
                case 0:
                    return _volume[along, v, u];
                case 1:
                    return _volume[u, along, v];
                default:
                    return _volume[u, v, along];
            }
        }

        /// <summary>Turns a box in these coordinates into a box of the volume. High ends are not included.</summary>
        public VoxelBox Box(int lowU, int lowV, int lowDepth, int highU, int highV, int highDepth)
        {
            int low = _fromHighEnd ? Depth - highDepth : lowDepth;
            int high = _fromHighEnd ? Depth - lowDepth : highDepth;
            switch (_axis)
            {
                case 0:
                    return new VoxelBox(low, lowV, lowU, high, highV, highU);
                case 1:
                    return new VoxelBox(lowU, low, lowV, highU, high, highV);
                default:
                    return new VoxelBox(lowU, lowV, low, highU, highV, high);
            }
        }
    }
}
