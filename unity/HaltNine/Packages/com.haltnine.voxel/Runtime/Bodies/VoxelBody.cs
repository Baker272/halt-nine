#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// Gives an object weight. The shape is a few boxes. The mass and where it sits come from the
    /// voxels, so a brass lamp is heavier than a loaf of the same size.
    /// </summary>
    public static class VoxelBody
    {
        public const int MostBagBoxes = 12;
        public const int MostItemBoxes = 4;

        // Lighter things than this are thrown around by rounding errors.
        private const float LeastKilograms = 0.002f;

        // Thinner things than this fall through each other between two steps.
        private const float LeastThickness = 0.004f;

        /// <param name="shape">What the player can see. Never the real contents of a closed bag.</param>
        /// <param name="moment">
        /// What the player knows of the weight, counted from the same corner as the shape. For a bag
        /// that was not weighed yet, that is the weight of an ordinary one.
        /// </param>
        /// <param name="pivot">The point of the volume, in voxels, that is the object's origin.</param>
        public static Rigidbody Add(
            GameObject target, VoxelVolume shape, MassMoment moment, int mostBoxes, int voxelMillimetres, Vector3 pivot, string soundSet)
        {
            SetShape(target, shape, mostBoxes, voxelMillimetres, pivot, soundSet);
            Rigidbody body = target.TryGetComponent(out Rigidbody existing) ? existing : target.AddComponent<Rigidbody>();
            SetWeight(body, moment, new Vector3(shape.SizeX, shape.SizeY, shape.SizeZ), voxelMillimetres, pivot);
            body.interpolation = RigidbodyInterpolation.None;
            return body;
        }

        /// <summary>
        /// Fits the boxes to another shape, for example when the front of the bag came off. Wake the
        /// pieces afterwards.
        /// </summary>
        public static void SetShape(GameObject target, VoxelVolume shape, int mostBoxes, int voxelMillimetres, Vector3 pivot, string soundSet)
        {
            PhysicsMaterial feel = SurfaceFeel.Of(soundSet);
            List<VoxelBox> boxes = ColliderBoxes.Build(shape, mostBoxes);
            BoxCollider[] colliders = target.GetComponents<BoxCollider>();
            for (int i = 0; i < Mathf.Max(boxes.Count, colliders.Length); i++)
            {
                BoxCollider collider = i < colliders.Length ? colliders[i] : target.AddComponent<BoxCollider>();
                collider.enabled = i < boxes.Count;
                if (collider.enabled)
                {
                    SetBox(collider, boxes[i], pivot, voxelMillimetres / 1000f, feel);
                }
            }
        }

        /// <summary>Changes the weight of a body, for example after the bag was weighed.</summary>
        /// <param name="size">The size of the volume in voxels.</param>
        public static void SetWeight(Rigidbody body, MassMoment moment, Vector3 size, int voxelMillimetres, Vector3 pivot)
        {
            float metres = voxelMillimetres / 1000f;
            body.automaticCenterOfMass = false;
            body.automaticInertiaTensor = false;
            body.mass = Mathf.Max(LeastKilograms, KilogramsOf(moment, voxelMillimetres));
            body.centerOfMass = (CentreOf(moment, size) - pivot) * metres;

            // As hard to turn as a solid block of this size and mass. The sums hold no more than that.
            Vector3 side = Vector3.Max(size * metres, Vector3.one * LeastThickness);
            Vector3 squares = Vector3.Scale(side, side);
            body.inertiaTensorRotation = Quaternion.identity;
            body.inertiaTensor = body.mass / 12f * new Vector3(squares.y + squares.z, squares.x + squares.z, squares.x + squares.y);
        }

        public static float KilogramsOf(MassMoment moment, int voxelMillimetres)
        {
            double cube = (double)voxelMillimetres * voxelMillimetres * voxelMillimetres;
            return (float)(moment.Mass * cube / MassMoment.DensityPerGram / 1000d);
        }

        /// <summary>The centre of mass in voxels from the corner of the volume.</summary>
        public static Vector3 CentreOf(MassMoment moment, Vector3 size) => moment.Mass == 0
            ? size / 2f
            : new Vector3(
                (float)(moment.MomentX / (2d * moment.Mass)),
                (float)(moment.MomentY / (2d * moment.Mass)),
                (float)(moment.MomentZ / (2d * moment.Mass)));

        internal static void SetBox(BoxCollider collider, VoxelBox box, Vector3 pivot, float metres, PhysicsMaterial feel)
        {
            var low = new Vector3(box.LowX, box.LowY, box.LowZ);
            var high = new Vector3(box.HighX, box.HighY, box.HighZ);
            collider.center = (((low + high) / 2f) - pivot) * metres;
            collider.size = Vector3.Max((high - low) * metres, Vector3.one * LeastThickness);
            collider.sharedMaterial = feel;
        }
    }
}
