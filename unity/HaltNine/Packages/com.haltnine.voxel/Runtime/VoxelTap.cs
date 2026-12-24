#nullable enable
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// Finds the voxel under a finger and the side of it that was hit. What the tap means is up to the
    /// rules: hand both to BagView.CutAt.
    /// </summary>
    public static class VoxelTap
    {
        /// <param name="ray">In the scene, for example from the camera through the finger.</param>
        public static bool TryHit(VoxelProp prop, Ray ray, out Vector3Int voxel, out FaceDirection side)
        {
            Vector3 from = prop.ToVoxels(ray.origin);
            Vector3 along = (prop.ToVoxels(ray.origin + ray.direction) - from).normalized;
            voxel = default;
            side = default;
            if (!TryEnter(from, along, prop.Size, out float distance, out int hitAxis))
            {
                return false;
            }

            VoxelVolume volume = prop.Volume;
            Vector3 at = from + (along * distance);
            for (int axis = 0; axis < 3; axis++)
            {
                voxel[axis] = Mathf.Clamp(Mathf.FloorToInt(at[axis]), 0, (int)prop.Size[axis] - 1);
            }

            while (volume.Contains(voxel.x, voxel.y, voxel.z))
            {
                if (volume[voxel.x, voxel.y, voxel.z] != VoxelVolume.Air)
                {
                    // The side that looks back along the ray.
                    side = (FaceDirection)((hitAxis * 2) + (along[hitAxis] > 0f ? 1 : 0));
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
