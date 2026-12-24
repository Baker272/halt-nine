#nullable enable
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>
    /// Which voxels of a volume lie open to the air around it, also through holes. That is all
    /// anyone can see of it from any side, so it decides what a player has found.
    /// </summary>
    internal sealed class Exposure
    {
        private readonly VoxelVolume _volume;
        private readonly bool[] _reached;
        private readonly int _stepY;
        private readonly int _stepZ;

        public Exposure(VoxelVolume volume)
        {
            _volume = volume;

            // One layer of air all round, so that every side can be reached.
            _stepY = volume.SizeX + 2;
            _stepZ = _stepY * (volume.SizeY + 2);
            _reached = new bool[_stepZ * (volume.SizeZ + 2)];
            Flood();
        }

        public bool IsExposed(int x, int y, int z)
        {
            int at = IndexOf(x, y, z);
            return _volume[x, y, z] != VoxelVolume.Air &&
                (_reached[at - 1] || _reached[at + 1] || _reached[at - _stepY] || _reached[at + _stepY] ||
                _reached[at - _stepZ] || _reached[at + _stepZ]);
        }

        public int CountExposed(VoxelBox box)
        {
            int count = 0;
            for (int z = box.LowZ; z < box.HighZ; z++)
            {
                for (int y = box.LowY; y < box.HighY; y++)
                {
                    for (int x = box.LowX; x < box.HighX; x++)
                    {
                        count += IsExposed(x, y, z) ? 1 : 0;
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// The volume as it looks from outside. Everything that cannot be seen, rooms included, is
        /// filled with one material, so the copy gives nothing away.
        /// </summary>
        public VoxelVolume SeenVolume(byte filler)
        {
            VoxelVolume seen = _volume.Clone();
            for (int z = 0; z < seen.SizeZ; z++)
            {
                for (int y = 0; y < seen.SizeY; y++)
                {
                    for (int x = 0; x < seen.SizeX; x++)
                    {
                        if (!_reached[IndexOf(x, y, z)] && !IsExposed(x, y, z))
                        {
                            seen[x, y, z] = filler;
                        }
                    }
                }
            }

            return seen;
        }

        private void Flood()
        {
            var waiting = new int[_reached.Length];
            int count = 0;
            Reach(-1, -1, -1);
            while (count > 0)
            {
                int at = waiting[--count];
                int z = (at / _stepZ) - 1;
                int y = (at % _stepZ / _stepY) - 1;
                int x = (at % _stepY) - 1;
                Reach(x - 1, y, z);
                Reach(x + 1, y, z);
                Reach(x, y - 1, z);
                Reach(x, y + 1, z);
                Reach(x, y, z - 1);
                Reach(x, y, z + 1);
            }

            void Reach(int x, int y, int z)
            {
                if (x < -1 || y < -1 || z < -1 || x > _volume.SizeX || y > _volume.SizeY || z > _volume.SizeZ)
                {
                    return;
                }

                int at = IndexOf(x, y, z);
                if (!_reached[at] && _volume[x, y, z] == VoxelVolume.Air)
                {
                    _reached[at] = true;
                    waiting[count++] = at;
                }
            }
        }

        private int IndexOf(int x, int y, int z) => x + 1 + (_stepY * (y + 1)) + (_stepZ * (z + 1));
    }
}
