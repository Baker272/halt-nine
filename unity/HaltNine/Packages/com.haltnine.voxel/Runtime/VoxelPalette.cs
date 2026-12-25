#nullable enable
using System;
using Halt.Core.Voxels;
using Unity.Collections;
using UnityEngine;

namespace HaltNine.Voxel
{
    /// <summary>
    /// The looks of the material table, laid out for the mesh jobs. Make one for the whole game
    /// and dispose it at the end.
    /// </summary>
    public sealed class VoxelPalette : IDisposable
    {
        /// <summary>How open a corner can be: 0 is a tight corner, 3 is fully open.</summary>
        internal const int OpennessSteps = 4;

        private NativeArray<VoxelLook> _looks;

        public VoxelPalette(MaterialTable materials)
        {
            Materials = materials;
            _looks = new NativeArray<VoxelLook>(256 * OpennessSteps, Allocator.Persistent);
            for (int id = 1; id < 256; id++)
            {
                if (!materials.Has((byte)id))
                {
                    continue;
                }

                VoxelMaterial material = materials[(byte)id];
                for (int openness = 0; openness < OpennessSteps; openness++)
                {
                    float open = openness / (OpennessSteps - 1f);
                    _looks[(id * OpennessSteps) + openness] = new VoxelLook
                    {
                        Colour = Color32.Lerp(ToColour(material.Dark), ToColour(material.Middle), open),
                        Surface = new Color32(
                            material.Smoothness, material.Metallic, material.Glow, (byte)Mathf.RoundToInt(open * 255f)),
                        Light = ToColour(material.Light),
                        Kind = KindOf(material),
                    };
                }
            }
        }

        public MaterialTable Materials { get; }

        internal NativeArray<VoxelLook> Looks => _looks;

        public void Dispose()
        {
            if (_looks.IsCreated)
            {
                _looks.Dispose();
            }
        }

        /// <summary>
        /// What sounds like wood looks like wood, with a few exceptions. Paint and enamel cover what is
        /// under them, skin is no cloth, and straw and bristles are not woven. Sound sets that nobody
        /// thought of stay smooth.
        /// </summary>
        internal static SurfaceKind KindOf(VoxelMaterial material)
        {
            foreach (string smooth in new[] { "skin_", "scar_", "painted_", "enamel_" })
            {
                if (material.Key.StartsWith(smooth, StringComparison.Ordinal))
                {
                    return SurfaceKind.Plain;
                }
            }

            if (material.Key == "straw" || material.Key == "bristle_horsehair" || material.Key == "moth_scale")
            {
                return SurfaceKind.Rough;
            }

            return material.SoundSet switch
            {
                "wood" => SurfaceKind.Wood,
                "cloth" => SurfaceKind.Cloth,
                "metal" => SurfaceKind.Metal,
                "paper" => SurfaceKind.Paper,
                "leather" => SurfaceKind.Leather,
                "stone" => SurfaceKind.Rough,
                "bread" => SurfaceKind.Rough,
                "snow" => SurfaceKind.Rough,
                _ => SurfaceKind.Plain,
            };
        }

        private static Color32 ToColour(Rgb colour) => new Color32(colour.Red, colour.Green, colour.Blue, 255);
    }

    /// <summary>What a corner of one material looks like at one openness.</summary>
    internal struct VoxelLook
    {
        public Color32 Colour;
        public Color32 Surface;
        public Color32 Light;
        public SurfaceKind Kind;
    }
}
