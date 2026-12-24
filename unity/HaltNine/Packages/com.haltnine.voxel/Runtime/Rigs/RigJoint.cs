#nullable enable
using Halt.Content;
using UnityEngine;

namespace HaltNine.Voxel.Rigs
{
    /// <summary>One part of a rig. Its object turns around the part's pivot.</summary>
    public sealed class RigJoint : MonoBehaviour
    {
        /// <summary>The lowest and highest angle around each axis, in degrees. Both are 0 where it cannot turn.</summary>
        public Vector3 Lowest { get; private set; }

        public Vector3 Highest { get; private set; }

        /// <summary>
        /// The angles now, inside the limits. Positive X tips the top away from the viewer, positive Y
        /// takes the back to the right, positive Z lifts the right side.
        /// </summary>
        public Vector3 Turn { get; private set; }

        /// <summary>The point the part turns around, in its own voxels. The object's origin is there.</summary>
        public Vector3 Pivot { get; private set; }

        public int VoxelMillimetres { get; private set; }

        /// <summary>Turns the part as far as its limits let it.</summary>
        public void TurnTo(Vector3 degrees)
        {
            Turn = Vector3.Max(Lowest, Vector3.Min(Highest, degrees));
            transform.localRotation = Quaternion.Euler(Turn);
        }

        /// <summary>From a place in the part's voxels to a place in the scene, for example where a hand holds a bag.</summary>
        public Vector3 ToScene(Vector3 voxels) => transform.TransformPoint((voxels - Pivot) * (VoxelMillimetres / 1000f));

        internal void Set(RigPart part, Vector3 pivot)
        {
            Pivot = pivot;
            VoxelMillimetres = part.Model.VoxelMillimetres;
            Lowest = new Vector3(part.TurnX.Lowest, part.TurnY.Lowest, part.TurnZ.Lowest);
            Highest = new Vector3(part.TurnX.Highest, part.TurnY.Highest, part.TurnZ.Highest);
        }
    }
}
