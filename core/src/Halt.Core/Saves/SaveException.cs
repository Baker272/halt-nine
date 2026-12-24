#nullable enable
using System;

namespace Halt.Core.Saves
{
    public enum SaveProblem
    {
        /// <summary>The bytes are not a save, or they are damaged.</summary>
        Damaged,

        /// <summary>A newer version of the game wrote it.</summary>
        TooNew,
    }

    public sealed class SaveException : Exception
    {
        public SaveException(SaveProblem problem, string message, Exception? inner = null)
            : base(message, inner)
        {
            Problem = problem;
        }

        public SaveProblem Problem { get; }
    }
}
