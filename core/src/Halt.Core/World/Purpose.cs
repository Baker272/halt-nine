#nullable enable
namespace Halt.Core.World
{
    /// <summary>A reason to travel.</summary>
    public sealed class Purpose
    {
        public Purpose(Term term, bool isWork)
        {
            Term = term;
            IsWork = isWork;
        }

        public Term Term { get; }

        /// <summary>Workers carry a work order, everyone else a letter of invitation.</summary>
        public bool IsWork { get; }
    }
}
