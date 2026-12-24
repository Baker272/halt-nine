#nullable enable
using Halt.Core.Serialization;
using Halt.Core.Voxels;

namespace Halt.Core.Desk.Bags
{
    /// <summary>One hole the player made, with the exact box it took out.</summary>
    public sealed class BagCut
    {
        internal const int StoredSize = sizeof(byte) + (8 * sizeof(ushort));

        internal BagCut(FaceDirection face, int u, int v, VoxelBox removed)
        {
            Face = face;
            U = u;
            V = v;
            Removed = removed;
        }

        public FaceDirection Face { get; }

        /// <summary>The place on that side, as in <see cref="FaceFrame"/>.</summary>
        public int U { get; }

        public int V { get; }

        public VoxelBox Removed { get; }

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Face);
            foreach (int number in new[] { U, V, Removed.LowX, Removed.LowY, Removed.LowZ, Removed.HighX, Removed.HighY, Removed.HighZ })
            {
                writer.WriteUShort((ushort)number);
            }
        }

        internal static BagCut Read(StateReader reader)
        {
            byte face = reader.ReadByte();
            var n = new int[8];
            for (int i = 0; i < n.Length; i++)
            {
                n[i] = reader.ReadUShort();
            }

            if (face > (byte)FaceDirection.Toward || n[5] < n[2] || n[6] < n[3] || n[7] < n[4])
            {
                throw new DataFormatException("A cut in the bag is impossible.");
            }

            return new BagCut((FaceDirection)face, n[0], n[1], new VoxelBox(n[2], n[3], n[4], n[5], n[6], n[7]));
        }
    }
}
