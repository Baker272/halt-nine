#nullable enable
using System;
using System.Collections.Generic;
using Halt.Content;
using UnityEngine;

namespace HaltNine.Voxel.Rigs
{
    /// <summary>
    /// A rig as a tree of objects, one for each part. Every object sits at the point its part turns
    /// around, so turning the object is all it takes. Whoever moves a part finds its limits here.
    /// </summary>
    public sealed class RigView : MonoBehaviour
    {
        private readonly Dictionary<string, RigJoint> _joints = new Dictionary<string, RigJoint>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private VoxelPalette _palette = null!;
        private Material _material = null!;

        public IReadOnlyCollection<RigJoint> Joints => _joints.Values;

        /// <summary>The origin of the result is the low corner of the root part, at the front, bottom and left.</summary>
        public static RigView Create(RigDefinition rig, VoxelPalette palette, Material material, Transform? parent)
        {
            var holder = new GameObject(rig.Id);
            holder.transform.SetParent(parent, false);
            var view = holder.AddComponent<RigView>();
            view._palette = palette;
            view._material = material;
            foreach (RigPart part in rig.Parts)
            {
                view.Add(part, part.Parent < 0 ? null : view.Joint(rig.Parts[part.Parent].Name));
            }

            return view;
        }

        /// <exception cref="KeyNotFoundException">The rig has no such part.</exception>
        public RigJoint Joint(string part) => _joints.TryGetValue(part, out RigJoint? joint)
            ? joint
            : throw new KeyNotFoundException(name + " has no part called " + part + ".");

        public bool Has(string part) => _joints.ContainsKey(part);

        /// <summary>
        /// Hangs a part of another rig on a part of this one, for example a hat from rig.face on the
        /// head of any person. The two have to use the same voxel size.
        /// </summary>
        public RigJoint Hang(RigPart part, string on) => Add(part, Joint(on));

        private RigJoint Add(RigPart part, RigJoint? parent)
        {
            if (parent != null && parent.VoxelMillimetres != part.Model.VoxelMillimetres)
            {
                throw new ArgumentException(part.Name + " has another voxel size than " + parent.name + ".", nameof(part));
            }

            var holder = new GameObject(part.Name, typeof(MeshFilter), typeof(MeshRenderer));
            holder.layer = gameObject.layer;
            float metres = part.Model.VoxelMillimetres / 1000f;
            Vector3 pivot = ToVector(part.Pivot);
            holder.transform.SetParent(parent != null ? parent.transform : transform, false);
            holder.transform.localPosition = (parent != null ? ToVector(part.Joint) - parent.Pivot : pivot) * metres;

            Mesh mesh = VoxelMeshBuilder.Build(part.Model.Volume, _palette, metres, pivot);
            _meshes.Add(mesh);
            holder.GetComponent<MeshFilter>().sharedMesh = mesh;
            holder.GetComponent<MeshRenderer>().sharedMaterial = _material;

            var joint = holder.AddComponent<RigJoint>();
            joint.Set(part, pivot);
            _joints.Add(part.Name, joint);
            return joint;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in _meshes)
            {
                if (Application.isPlaying)
                {
                    Destroy(mesh);
                }
                else
                {
                    DestroyImmediate(mesh);
                }
            }
        }

        private static Vector3 ToVector(RigPoint point) => new Vector3(point.X, point.Y, point.Z);
    }
}
