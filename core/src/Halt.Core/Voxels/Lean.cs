#nullable enable
namespace Halt.Core.Voxels
{
    /// <summary>Which way something pulls the plate it stands on, in whole grams. 0 is level.</summary>
    public readonly struct Lean
    {
        public Lean(long x, long z)
        {
            X = x;
            Z = z;
        }

        /// <summary>How much more the right edge of the plate carries than the left edge.</summary>
        public long X { get; }

        /// <summary>How much more the back edge of the plate carries than the front edge.</summary>
        public long Z { get; }
    }
}
