#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// Which of the things put into a volume each voxel belongs to. Things are numbered from 0 by
    /// whoever puts them in. Voxels that were there before, such as walls and cloth, belong to nobody.
    /// <para>
    /// It remembers how the volume was packed and never has to hear about cuts. A cut only takes voxels
    /// away, so every question also takes the volume as it is now, and air belongs to nobody. That is
    /// why it is never saved: packing the same things again gives the same answers. Walls and cloth have
    /// to be in the volume first, because a voxel that is written over later would keep its owner here.
    /// </para>
    /// It tells what is hidden where, so it stays inside the core.
    /// </summary>
    internal sealed class VoxelOwners
    {
        /// <summary>The answer for air and for voxels that came with the volume.</summary>
        public const int Nobody = -1;

        /// <summary>Things are numbered below this.</summary>
        public const int MostThings = byte.MaxValue;

        // The number of the thing plus one, so that a new map says nobody everywhere.
        private readonly byte[] _owners;
        private readonly VoxelBox _bounds;

        /// <summary>For a volume of this size with nothing put in yet.</summary>
        public VoxelOwners(VoxelVolume volume)
        {
            _bounds = volume.Bounds;
            _owners = new byte[volume.SizeX * volume.SizeY * volume.SizeZ];
        }

        /// <summary>
        /// Puts a thing into the volume with its low corner at the given place, and remembers whose voxels
        /// those are. Only its solid voxels count, so another thing may lie in a hollow of this one.
        /// </summary>
        /// <exception cref="ArgumentException">It does not fit, or a solid voxel of another thing is in the way. Nothing has changed then.</exception>
        public void Place(VoxelVolume volume, VoxelVolume thing, int atX, int atY, int atZ, int owner)
        {
            RequireSameSize(volume);
            if ((uint)owner >= MostThings)
            {
                throw new ArgumentOutOfRangeException(nameof(owner), "Things are numbered from 0 to " + (MostThings - 1) + ".");
            }

            var target = new VoxelBox(atX, atY, atZ, atX + thing.SizeX, atY + thing.SizeY, atZ + thing.SizeZ);
            if (!_bounds.Contains(target))
            {
                throw new ArgumentException("The thing does not fit there.", nameof(thing));
            }

            for (int z = 0; z < thing.SizeZ; z++)
            {
                for (int y = 0; y < thing.SizeY; y++)
                {
                    ReadOnlySpan<byte> row = thing.Row(y, z);
                    int start = IndexOf(atX, atY + y, atZ + z);
                    for (int x = 0; x < row.Length; x++)
                    {
                        if (row[x] != VoxelVolume.Air && _owners[start + x] != 0)
                        {
                            throw new ArgumentException("Thing " + (_owners[start + x] - 1) + " is in the way of thing " + owner + ".", nameof(thing));
                        }
                    }
                }
            }

            volume.Place(thing, atX, atY, atZ);
            for (int z = 0; z < thing.SizeZ; z++)
            {
                for (int y = 0; y < thing.SizeY; y++)
                {
                    ReadOnlySpan<byte> row = thing.Row(y, z);
                    int start = IndexOf(atX, atY + y, atZ + z);
                    for (int x = 0; x < row.Length; x++)
                    {
                        if (row[x] != VoxelVolume.Air)
                        {
                            _owners[start + x] = (byte)(owner + 1);
                        }
                    }
                }
            }
        }

        /// <summary>The thing that this voxel belongs to, or <see cref="Nobody"/>. Everything outside the volume is air.</summary>
        /// <param name="now">The volume with all its cuts so far.</param>
        public int OwnerOf(VoxelVolume now, int x, int y, int z)
        {
            RequireSameSize(now);
            return now[x, y, z] == VoxelVolume.Air ? Nobody : _owners[IndexOf(x, y, z)] - 1;
        }

        /// <summary>
        /// How many voxels in the box belong to the thing. With the box that <see cref="Cutter"/> gives and
        /// the volume from before the cut, that is how much of the thing the cut takes out.
        /// </summary>
        /// <param name="now">The volume with all its cuts so far.</param>
        public int Count(VoxelVolume now, VoxelBox box, int owner)
        {
            RequireSameSize(now);
            if ((uint)owner >= MostThings)
            {
                return 0;
            }

            int count = 0;
            VoxelBox inside = box.ClippedTo(_bounds);
            for (int z = inside.LowZ; z < inside.HighZ; z++)
            {
                for (int y = inside.LowY; y < inside.HighY; y++)
                {
                    ReadOnlySpan<byte> row = now.Row(y, z);
                    int start = IndexOf(0, y, z);
                    for (int x = inside.LowX; x < inside.HighX; x++)
                    {
                        count += row[x] != VoxelVolume.Air && _owners[start + x] == owner + 1 ? 1 : 0;
                    }
                }
            }

            return count;
        }

        private void RequireSameSize(VoxelVolume volume)
        {
            if (!volume.Bounds.Equals(_bounds))
            {
                throw new ArgumentException("These owners belong to a volume of another size.", nameof(volume));
            }
        }

        private int IndexOf(int x, int y, int z) => x + (_bounds.HighX * (y + (_bounds.HighY * z)));
    }
}
