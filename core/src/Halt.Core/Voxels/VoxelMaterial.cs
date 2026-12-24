#nullable enable
using System;

namespace Halt.Core.Voxels
{
    /// <summary>What one voxel id looks like and how it behaves. One table drives drawing and rules.</summary>
    public sealed class VoxelMaterial
    {
        public VoxelMaterial(
            byte id,
            string key,
            Rgb dark,
            Rgb middle,
            Rgb light,
            byte smoothness,
            byte metallic,
            byte glow,
            byte density,
            byte ultraviolet,
            byte hardness,
            string soundSet,
            ContrabandClass contraband)
        {
            if (id == VoxelVolume.Air)
            {
                throw new ArgumentOutOfRangeException(nameof(id), "Id 0 is air.");
            }

            Id = id;
            Key = key;
            Dark = dark;
            Middle = middle;
            Light = light;
            Smoothness = smoothness;
            Metallic = metallic;
            Glow = glow;
            Density = density;
            Ultraviolet = ultraviolet;
            Hardness = hardness;
            SoundSet = soundSet;
            Contraband = contraband;
        }

        public byte Id { get; }

        public string Key { get; }

        /// <summary>The colour in tight corners.</summary>
        public Rgb Dark { get; }

        public Rgb Middle { get; }

        /// <summary>The colour on worn edges and highlights.</summary>
        public Rgb Light { get; }

        /// <summary>0 is rough, 255 is a mirror.</summary>
        public byte Smoothness { get; }

        public byte Metallic { get; }

        /// <summary>0 gives off no light.</summary>
        public byte Glow { get; }

        /// <summary>How much one voxel weighs and how much X-ray it stops.</summary>
        public byte Density { get; }

        /// <summary>How strongly it answers the UV lamp.</summary>
        public byte Ultraviolet { get; }

        /// <summary>How hard it is to pry or cut.</summary>
        public byte Hardness { get; }

        public string SoundSet { get; }

        public ContrabandClass Contraband { get; }
    }

    public readonly struct Rgb : IEquatable<Rgb>
    {
        public Rgb(byte red, byte green, byte blue)
        {
            Red = red;
            Green = green;
            Blue = blue;
        }

        public byte Red { get; }

        public byte Green { get; }

        public byte Blue { get; }

        public bool Equals(Rgb other) => Red == other.Red && Green == other.Green && Blue == other.Blue;

        public override bool Equals(object? obj) => obj is Rgb other && Equals(other);

        public override int GetHashCode() => (Red << 16) | (Green << 8) | Blue;
    }

    public enum ContrabandClass
    {
        None,
        A,
        B,
        C,
    }
}
