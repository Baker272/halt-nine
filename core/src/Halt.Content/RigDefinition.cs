#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;

namespace Halt.Content
{
    /// <summary>Models joined into one thing that can move, such as a passenger or the lever. Only the view uses it.</summary>
    public sealed class RigDefinition
    {
        internal RigDefinition(string id, IReadOnlyList<RigPart> parts)
        {
            Id = id;
            Parts = parts;
        }

        public string Id { get; }

        /// <summary>The root comes first, and every parent comes before its children.</summary>
        public IReadOnlyList<RigPart> Parts { get; }
    }

    /// <summary>One rigid part. Its corner sits at the parent's corner + <see cref="Joint"/> - <see cref="Pivot"/>.</summary>
    public sealed class RigPart
    {
        internal RigPart(string name, ModelDefinition model, int parent, RigPoint joint, RigPoint pivot, RigTurn turnX, RigTurn turnY, RigTurn turnZ)
        {
            Name = name;
            Model = model;
            Parent = parent;
            Joint = joint;
            Pivot = pivot;
            TurnX = turnX;
            TurnY = turnY;
            TurnZ = turnZ;
        }

        public string Name { get; }

        public ModelDefinition Model { get; }

        /// <summary>The place of the parent in <see cref="RigDefinition.Parts"/>, or -1 for the root.</summary>
        public int Parent { get; }

        /// <summary>Where the part hangs, in the parent's voxels.</summary>
        public RigPoint Joint { get; }

        /// <summary>The same point in the part's own voxels. The part turns around it.</summary>
        public RigPoint Pivot { get; }

        public RigTurn TurnX { get; }

        public RigTurn TurnY { get; }

        public RigTurn TurnZ { get; }
    }

    /// <summary>A corner between voxels.</summary>
    public readonly struct RigPoint
    {
        internal RigPoint(int x, int y, int z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public int X { get; }

        public int Y { get; }

        public int Z { get; }
    }

    /// <summary>How far a part can turn around one axis, in whole degrees. Both are 0 when it cannot.</summary>
    public readonly struct RigTurn
    {
        internal RigTurn(int lowest, int highest)
        {
            Lowest = lowest;
            Highest = highest;
        }

        public int Lowest { get; }

        public int Highest { get; }
    }
}
