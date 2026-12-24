#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Look;
using HaltNine.Voxel.Rigs;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>Hands out models, rigs and materials by name, and puts them into the scene.</summary>
    internal sealed class Shelf : IDisposable
    {
        /// <summary>The voxel size of everything on the desk.</summary>
        public const float Voxel = 0.005f;

        private readonly Dictionary<string, ModelDefinition> _models;
        private readonly Dictionary<string, RigDefinition> _rigs;

        public Shelf(GameContent content, BoothLook look)
        {
            Content = content;
            Look = look;
            Palette = new VoxelPalette(content.Rules.Materials);
            _models = content.Rules.Models.ToDictionary(m => m.Id);
            _rigs = content.Rigs.ToDictionary(r => r.Id);
        }

        public GameContent Content { get; }

        public BoothLook Look { get; }

        public VoxelPalette Palette { get; }

        public ModelDefinition Model(string name) => _models["model." + name];

        public RigDefinition Rig(string id) => _rigs[id];

        public byte Material(string key) => Content.Rules.Materials.ByKey(key).Id;

        /// <summary>Stands a model on a place. The place is the middle of its lower side.</summary>
        public VoxelProp Stand(string name, Transform parent, Vector3 place)
        {
            ModelDefinition model = Model(name);
            var pivot = new Vector3(model.Volume.SizeX / 2f, 0f, model.Volume.SizeZ / 2f);
            return Put(name, model.Volume, model.VoxelMillimetres, pivot, parent, place);
        }

        public VoxelProp Put(string name, VoxelVolume volume, int millimetres, Vector3 pivot, Transform parent, Vector3 place)
        {
            VoxelProp prop = VoxelProp.Create(name, volume, millimetres, pivot, Palette, Look.VoxelMaterial, parent);
            prop.transform.localPosition = place;
            return prop;
        }

        /// <summary>The place is the low corner of the rig's root part.</summary>
        public RigView PutRig(string id, Transform parent, Vector3 place)
        {
            RigView rig = RigView.Create(Rig(id), Palette, Look.VoxelMaterial, parent);
            rig.transform.localPosition = place;
            return rig;
        }

        public void Dispose() => Palette.Dispose();
    }
}
