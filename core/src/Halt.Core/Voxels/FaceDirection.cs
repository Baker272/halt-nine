#nullable enable
namespace Halt.Core.Voxels
{
    /// <summary>
    /// The six directions a face can point. Axis is value / 2, and odd values point the negative way.
    /// Cuts are saved with these numbers, so they never change.
    /// </summary>
    public enum FaceDirection : byte
    {
        Right = 0,
        Left = 1,
        Up = 2,
        Down = 3,
        Away = 4,

        /// <summary>The front, which looks at the player.</summary>
        Toward = 5,
    }
}
