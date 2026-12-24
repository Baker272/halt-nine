#nullable enable
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Turns a tap on a prop into a side and a place on it, in the U and V of <see cref="FaceFrame"/>.
    /// The Cutter and the rules use the same numbers.
    /// </summary>
    public static class VoxelTap
    {
        /// <param name="ray">In the scene, for example from the camera through the finger.</param>
        public static bool TryFind(VoxelProp prop, Ray ray, out FaceDirection side, out int u, out int v)
        {
            Vector3 from = prop.ToVoxels(ray.origin);
            Vector3 along = (prop.ToVoxels(ray.origin + ray.direction) - from).normalized;
            side = default;
            u = 0;
            v = 0;
            if (!TryEnter(from, along, prop.Size, out float distance, out int enteredAxis))
            {
                return false;
            }

            VoxelVolume volume = prop.Volume;
            Vector3 at = from + (along * distance);
            var voxel = new Vector3Int();
            for (int axis = 0; axis < 3; axis++)
            {
                voxel[axis] = Mathf.Clamp(Mathf.FloorToInt(at[axis]), 0, (int)prop.Size[axis] - 1);
            }

            int hitAxis = enteredAxis;
            while (volume.Contains(voxel.x, voxel.y, voxel.z))
            {
                if (volume[voxel.x, voxel.y, voxel.z] != VoxelVolume.Air)
                {
                    // A tap on the wall inside a hole means the hole, not the far side of the bag.
                    int axis = CanBeSeenStraight(volume, voxel, hitAxis, along) ? hitAxis : enteredAxis;
                    side = SideFacing(axis, along);
                    u = axis == 0 ? voxel.z : voxel.x;
                    v = axis == 1 ? voxel.z : voxel.y;
                    return true;
                }

                // On to the next voxel the ray passes through.
                hitAxis = 0;
                float nearest = float.MaxValue;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (Mathf.Abs(along[axis]) < 1e-6f)
                    {
                        continue;
                    }

                    float edge = along[axis] > 0f ? voxel[axis] + 1 : voxel[axis];
                    float steps = (edge - from[axis]) / along[axis];
                    if (steps < nearest)
                    {
                        nearest = steps;
                        hitAxis = axis;
                    }
                }

                voxel[hitAxis] += along[hitAxis] > 0f ? 1 : -1;
            }

            return false;
        }

        private static bool CanBeSeenStraight(VoxelVolume volume, Vector3Int voxel, int axis, Vector3 along)
        {
            int outward = along[axis] > 0f ? -1 : 1;
            voxel[axis] += outward;
            while (volume.Contains(voxel.x, voxel.y, voxel.z))
            {
                if (volume[voxel.x, voxel.y, voxel.z] != VoxelVolume.Air)
                {
                    return false;
                }

                voxel[axis] += outward;
            }

            return true;
        }

        /// <summary>The side whose front looks back along the ray.</summary>
        private static FaceDirection SideFacing(int axis, Vector3 along) => (FaceDirection)((axis * 2) + (along[axis] > 0f ? 1 : 0));

        private static bool TryEnter(Vector3 from, Vector3 along, Vector3 size, out float distance, out int axis)
        {
            distance = 0f;
            axis = 0;
            float leave = float.MaxValue;
            float strongest = -1f;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(along[i]) < 1e-6f)
                {
                    if (from[i] < 0f || from[i] > size[i])
                    {
                        return false;
                    }

                    continue;
                }

                float first = ((along[i] > 0f ? 0f : size[i]) - from[i]) / along[i];
                float last = ((along[i] > 0f ? size[i] : 0f) - from[i]) / along[i];
                if (first > distance || (distance <= 0f && Mathf.Abs(along[i]) > strongest))
                {
                    distance = Mathf.Max(distance, first);
                    strongest = Mathf.Abs(along[i]);
                    axis = i;
                }

                leave = Mathf.Min(leave, last);
            }

            return distance <= leave;
        }
    }
}
