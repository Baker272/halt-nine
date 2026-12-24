#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// Reads .vox models made by our recipes. The colour number of each voxel is its material id,
    /// so the colours stored in the file are only for viewing it in other programs.
    /// </summary>
    public static class VoxFile
    {
        private const int VoxTag = 'V' | ('O' << 8) | ('X' << 16) | (' ' << 24);
        private const int MainTag = 'M' | ('A' << 8) | ('I' << 16) | ('N' << 24);
        private const int SizeTag = 'S' | ('I' << 8) | ('Z' << 16) | ('E' << 24);
        private const int VoxelsTag = 'X' | ('Y' << 8) | ('Z' << 16) | ('I' << 24);

        /// <exception cref="DataFormatException">The file is damaged or holds no single model.</exception>
        public static VoxelVolume Read(byte[] file)
        {
            var reader = new StateReader(file);
            if (reader.ReadInt() != VoxTag)
            {
                throw new DataFormatException("This is not a .vox file.");
            }

            reader.ReadInt(); // Format version. The parts we read are the same in all of them.
            if (reader.ReadInt() != MainTag)
            {
                throw new DataFormatException("The main part is missing.");
            }

            reader.ReadRaw(CheckedLength(reader.ReadInt()));
            reader.ReadInt(); // Size of the parts that follow.

            VoxelVolume? volume = null;
            bool filled = false;
            while (reader.Remaining > 0)
            {
                int tag = reader.ReadInt();
                int length = CheckedLength(reader.ReadInt());
                reader.ReadInt(); // Nested parts. The ones we read have none.
                var part = new StateReader(reader.ReadRaw(length));
                if (tag == SizeTag)
                {
                    if (volume != null)
                    {
                        throw new DataFormatException("The file holds more than one model.");
                    }

                    volume = ReadSize(part);
                }
                else if (tag == VoxelsTag)
                {
                    ReadVoxels(part, volume ?? throw new DataFormatException("The voxels come before the size."));
                    filled = true;
                }
            }

            if (volume == null || !filled)
            {
                throw new DataFormatException("The file holds no model.");
            }

            return volume;
        }

        // In .vox files Z is up. Swapping Y and Z also turns their right-handed axes into ours.
        private static VoxelVolume ReadSize(StateReader part)
        {
            int x = part.ReadInt();
            int z = part.ReadInt();
            int y = part.ReadInt();
            if (x < 1 || y < 1 || z < 1 || x > VoxelVolume.MaxSide || y > VoxelVolume.MaxSide || z > VoxelVolume.MaxSide)
            {
                throw new DataFormatException("The model has an impossible size.");
            }

            return new VoxelVolume(x, y, z);
        }

        private static void ReadVoxels(StateReader part, VoxelVolume volume)
        {
            int count = part.ReadCount(4);
            for (int i = 0; i < count; i++)
            {
                byte x = part.ReadByte();
                byte z = part.ReadByte();
                byte y = part.ReadByte();
                byte material = part.ReadByte();
                if (!volume.Contains(x, y, z) || material == VoxelVolume.Air)
                {
                    throw new DataFormatException("The model has an impossible voxel.");
                }

                volume[x, y, z] = material;
            }
        }

        private static int CheckedLength(int length) =>
            length >= 0 ? length : throw new DataFormatException("A part has an impossible length.");
    }
}
