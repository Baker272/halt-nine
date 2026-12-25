#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core.Desk.Facts;
using Halt.Core.Voxels;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// A photograph: the head of a body with the hat and the scar that somebody wrote down, seen straight
    /// from the front. It is made of the same models as the person at the window and of nothing but facts
    /// the player can read, so it can never say anything else than they do.
    /// </summary>
    internal sealed class Portrait : IDisposable
    {
        /// <summary>Wide and high enough for the widest hat, in voxels of the head.</summary>
        public const int Width = 28;
        public const int Height = 26;

        private const string Backdrop = "wool_steel_blue";
        private const int Below = 2;

        private readonly Shelf _shelf;
        private readonly Dictionary<(string, string, string), Texture2D> _pictures = new Dictionary<(string, string, string), Texture2D>();

        public Portrait(Shelf shelf)
        {
            _shelf = shelf;
        }

        /// <summary>What a list of facts says about a face, or null when it leaves out the hat or the scar.</summary>
        public static (string Hat, string Scar)? FaceIn(IEnumerable<Fact> facts)
        {
            Fact? hat = facts.FirstOrDefault(fact => fact.Ref.Field == FactField.Hat);
            Fact? scar = facts.FirstOrDefault(fact => fact.Ref.Field == FactField.Scar);
            return hat == null || scar == null ? ((string, string)?)null : (hat.Value.Text, scar.Value.Text);
        }

        /// <summary>The materials of the picture, row by row from the lower left. The face is in the middle.</summary>
        public byte[] Draw(string body, string hat, string scar, int width = Width, int height = Height)
        {
            var parts = new List<(VoxelVolume Volume, int X, int Y, int Z)>();
            RigPart head = _shelf.Rig(body).Parts.Single(part => part.Name == "head");
            parts.Add((head.Model.Volume, 0, 0, 0));
            foreach (RigPart part in _shelf.Rig("rig.face").Parts)
            {
                if ("hat." + part.Name == hat || "scar." + part.Name == scar)
                {
                    parts.Add((part.Model.Volume, part.Joint.X - part.Pivot.X, part.Joint.Y - part.Pivot.Y, part.Joint.Z - part.Pivot.Z));
                }
            }

            int left = (head.Model.Volume.SizeX - width) / 2;
            int low = height > head.Model.Volume.SizeY + 8 ? -Below : 0;
            byte backdrop = _shelf.Material(Backdrop);
            var picture = new byte[width * height];
            for (int i = 0; i < picture.Length; i++)
            {
                picture[i] = backdrop;
                int nearest = int.MaxValue;
                foreach ((VoxelVolume volume, int atX, int atY, int atZ) in parts)
                {
                    int x = (i % width) + left - atX;
                    int y = (i / width) + low - atY;
                    if (x < 0 || y < 0 || x >= volume.SizeX || y >= volume.SizeY)
                    {
                        continue;
                    }

                    for (int z = 0; z < volume.SizeZ && z + atZ < nearest; z++)
                    {
                        if (volume[x, y, z] != VoxelVolume.Air)
                        {
                            nearest = z + atZ;
                            picture[i] = volume[x, y, z];
                        }
                    }
                }
            }

            return picture;
        }

        /// <summary>The same as a texture for the page, one pixel for each voxel.</summary>
        public Texture2D Picture(string body, string hat, string scar)
        {
            if (_pictures.TryGetValue((body, hat, scar), out Texture2D? known))
            {
                return known;
            }

            byte[] drawn = Draw(body, hat, scar);
            var pixels = Array.ConvertAll(drawn, voxel =>
            {
                Rgb colour = _shelf.Content.Rules.Materials[voxel].Middle;
                return new Color32(colour.Red, colour.Green, colour.Blue, 255);
            });
            var picture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { name = "Portrait", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            picture.SetPixels32(pixels);
            picture.Apply(false, true);
            _pictures.Add((body, hat, scar), picture);
            return picture;
        }

        public void Dispose()
        {
            foreach (Texture2D picture in _pictures.Values)
            {
                UnityEngine.Object.Destroy(picture);
            }

            _pictures.Clear();
        }
    }
}
