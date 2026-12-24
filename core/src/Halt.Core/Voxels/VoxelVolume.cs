#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Voxels
{
    /// <summary>
    /// A box of voxels, one material id per voxel. Id 0 is air. X is right, Y is up, Z is away.
    /// Drawing, weighing, cutting and X-ray all read these same bytes.
    /// </summary>
    public sealed class VoxelVolume : IEquatable<VoxelVolume>
    {
        public const byte Air = 0;
        public const int MaxSide = 256;

        private readonly byte[] _voxels;
        private bool _frozen;

        public VoxelVolume(int sizeX, int sizeY, int sizeZ)
        {
            CheckSide(sizeX, nameof(sizeX));
            CheckSide(sizeY, nameof(sizeY));
            CheckSide(sizeZ, nameof(sizeZ));
            SizeX = sizeX;
            SizeY = sizeY;
            SizeZ = sizeZ;
            _voxels = new byte[sizeX * sizeY * sizeZ];
        }

        public int SizeX { get; }

        public int SizeY { get; }

        public int SizeZ { get; }

        /// <summary>Everything outside the box is air. Writing outside it is an error.</summary>
        public byte this[int x, int y, int z]
        {
            get => Contains(x, y, z) ? _voxels[IndexOf(x, y, z)] : Air;
            set
            {
                if (!Contains(x, y, z))
                {
                    throw new ArgumentOutOfRangeException(nameof(x), "The voxel is outside the volume.");
                }

                RequireWritable();
                _voxels[IndexOf(x, y, z)] = value;
            }
        }

        public bool Contains(int x, int y, int z) =>
            (uint)x < (uint)SizeX && (uint)y < (uint)SizeY && (uint)z < (uint)SizeZ;

        /// <summary>All voxels from X = 0 to the end at one height and depth, for code that reads many of them.</summary>
        public ReadOnlySpan<byte> Row(int y, int z)
        {
            if (!Contains(0, y, z))
            {
                throw new ArgumentOutOfRangeException(nameof(y), "The row is outside the volume.");
            }

            return _voxels.AsSpan(IndexOf(0, y, z), SizeX);
        }

        /// <summary>The box that covers the whole volume.</summary>
        public VoxelBox Bounds => new VoxelBox(0, 0, 0, SizeX, SizeY, SizeZ);

        public int CountSolid() => CountSolid(Bounds);

        public int CountSolid(VoxelBox box)
        {
            int count = 0;
            VoxelBox inside = box.ClippedTo(Bounds);
            for (int z = inside.LowZ; z < inside.HighZ; z++)
            {
                for (int y = inside.LowY; y < inside.HighY; y++)
                {
                    int row = IndexOf(0, y, z);
                    for (int x = inside.LowX; x < inside.HighX; x++)
                    {
                        count += _voxels[row + x] != Air ? 1 : 0;
                    }
                }
            }

            return count;
        }

        /// <summary>From now on every change fails. Content uses this, so that no rule can edit a shared model.</summary>
        public void Freeze() => _frozen = true;

        /// <summary>A copy that can be changed.</summary>
        public VoxelVolume Clone()
        {
            var copy = new VoxelVolume(SizeX, SizeY, SizeZ);
            _voxels.CopyTo(copy._voxels, 0);
            return copy;
        }

        /// <summary>Sets every voxel in the box. Filling with <see cref="Air"/> cuts the box out.</summary>
        public void Fill(VoxelBox box, byte material)
        {
            RequireWritable();
            VoxelBox inside = box.ClippedTo(Bounds);
            for (int z = inside.LowZ; z < inside.HighZ; z++)
            {
                for (int y = inside.LowY; y < inside.HighY; y++)
                {
                    _voxels.AsSpan(IndexOf(inside.LowX, y, z), inside.HighX - inside.LowX).Fill(material);
                }
            }
        }

        /// <summary>Copies the solid voxels of another volume in, with its low corner at the given place.</summary>
        /// <exception cref="ArgumentException">It does not fit inside this volume.</exception>
        public void Place(VoxelVolume other, int atX, int atY, int atZ)
        {
            RequireWritable();
            var target = new VoxelBox(atX, atY, atZ, atX + other.SizeX, atY + other.SizeY, atZ + other.SizeZ);
            if (!Bounds.Contains(target))
            {
                throw new ArgumentException("The other volume does not fit there.", nameof(other));
            }

            for (int z = 0; z < other.SizeZ; z++)
            {
                for (int y = 0; y < other.SizeY; y++)
                {
                    for (int x = 0; x < other.SizeX; x++)
                    {
                        byte voxel = other._voxels[other.IndexOf(x, y, z)];
                        if (voxel != Air)
                        {
                            _voxels[IndexOf(atX + x, atY + y, atZ + z)] = voxel;
                        }
                    }
                }
            }
        }

        public bool Equals(VoxelVolume? other) =>
            other != null && SizeX == other.SizeX && SizeY == other.SizeY && SizeZ == other.SizeZ &&
            _voxels.AsSpan().SequenceEqual(other._voxels);

        public override bool Equals(object? obj) => Equals(obj as VoxelVolume);

        // Volumes change, so they cannot be dictionary keys.
        public override int GetHashCode() => throw new NotSupportedException("Use the saved bytes to compare volumes.");

        /// <summary>Saves the volume as runs of equal voxels.</summary>
        public void Write(StateWriter writer)
        {
            writer.WriteUShort((ushort)SizeX);
            writer.WriteUShort((ushort)SizeY);
            writer.WriteUShort((ushort)SizeZ);
            int at = 0;
            while (at < _voxels.Length)
            {
                byte voxel = _voxels[at];
                int end = at + 1;
                while (end < _voxels.Length && end - at < ushort.MaxValue && _voxels[end] == voxel)
                {
                    end++;
                }

                writer.WriteUShort((ushort)(end - at));
                writer.WriteByte(voxel);
                at = end;
            }
        }

        /// <exception cref="DataFormatException">The data is damaged.</exception>
        public static VoxelVolume Read(StateReader reader)
        {
            int x = reader.ReadUShort();
            int y = reader.ReadUShort();
            int z = reader.ReadUShort();
            if (!IsSide(x) || !IsSide(y) || !IsSide(z))
            {
                throw new DataFormatException("The volume has an impossible size.");
            }

            var volume = new VoxelVolume(x, y, z);
            byte[] voxels = volume._voxels;
            int at = 0;
            while (at < voxels.Length)
            {
                int run = reader.ReadUShort();
                byte voxel = reader.ReadByte();
                if (run == 0 || run > voxels.Length - at)
                {
                    throw new DataFormatException("The volume has an impossible run of voxels.");
                }

                voxels.AsSpan(at, run).Fill(voxel);
                at += run;
            }

            return volume;
        }

        private static bool IsSide(int size) => size >= 1 && size <= MaxSide;

        private static void CheckSide(int size, string name)
        {
            if (!IsSide(size))
            {
                throw new ArgumentOutOfRangeException(name, "Sides go from 1 to " + MaxSide + ".");
            }
        }

        private void RequireWritable()
        {
            if (_frozen)
            {
                throw new InvalidOperationException("This volume is shared. Change a clone of it.");
            }
        }

        private int IndexOf(int x, int y, int z) => x + (SizeX * (y + (SizeY * z)));
    }
}
