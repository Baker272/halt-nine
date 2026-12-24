#nullable enable
using Halt.Core.Serialization;
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// A cut piece lying still, as it is kept in the view data of a save. It names its own voxels, so
    /// it comes back as the same piece even when cuts break differently in a later version. Its place
    /// is counted from the desk, because every screen layout puts the desk somewhere else.
    /// </summary>
    public readonly struct SavedPiece
    {
        private const float StepsPerMetre = 1000f;
        private const float StepsPerDegree = 1024f / 360f;

        private readonly Vector3Int _millimetres;
        private readonly Vector3Int _turns;

        public SavedPiece(int cut, VoxelBox box, Pose onDesk)
            : this(cut, box, Vector3Int.RoundToInt(onDesk.position * StepsPerMetre), Vector3Int.RoundToInt(onDesk.rotation.eulerAngles * StepsPerDegree))
        {
        }

        private SavedPiece(int cut, VoxelBox box, Vector3Int millimetres, Vector3Int turns)
        {
            Cut = cut;
            Box = box;
            _millimetres = millimetres;
            _turns = turns;
        }

        /// <summary>The place of the cut in BagView.Cuts and BagView.Pieces.</summary>
        public int Cut { get; }

        /// <summary>Its voxels in the volume of that cut.</summary>
        public VoxelBox Box { get; }

        public Pose OnDesk => new Pose((Vector3)_millimetres / StepsPerMetre, Quaternion.Euler((Vector3)_turns / StepsPerDegree));

        public void Write(StateWriter writer)
        {
            writer.WriteUShort((ushort)Cut);
            foreach (int side in new[] { Box.LowX, Box.LowY, Box.LowZ, Box.HighX, Box.HighY, Box.HighZ })
            {
                writer.WriteUShort((ushort)side);
            }

            for (int axis = 0; axis < 3; axis++)
            {
                writer.WriteInt(_millimetres[axis]);
                writer.WriteUShort((ushort)(_turns[axis] & 1023));
            }
        }

        /// <exception cref="DataFormatException">The data is damaged.</exception>
        public static SavedPiece Read(StateReader reader)
        {
            int cut = reader.ReadUShort();
            var sides = new int[6];
            for (int i = 0; i < sides.Length; i++)
            {
                sides[i] = reader.ReadUShort();
            }

            if (sides[3] <= sides[0] || sides[4] <= sides[1] || sides[5] <= sides[2])
            {
                throw new DataFormatException("A saved piece has no voxels.");
            }

            Vector3Int millimetres = default;
            Vector3Int turns = default;
            for (int axis = 0; axis < 3; axis++)
            {
                millimetres[axis] = reader.ReadInt();
                turns[axis] = reader.ReadUShort();
            }

            return new SavedPiece(cut, new VoxelBox(sides[0], sides[1], sides[2], sides[3], sides[4], sides[5]), millimetres, turns);
        }
    }
}
