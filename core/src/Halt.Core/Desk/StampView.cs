#nullable enable
using Halt.Core.Desk.Cases;

namespace Halt.Core.Desk
{
    /// <summary>One of the stamps on the desk.</summary>
    public readonly struct StampView
    {
        internal StampView(Verdict verdict, bool isInUse)
        {
            Verdict = verdict;
            IsInUse = isInUse;
        }

        public Verdict Verdict { get; }

        /// <summary>
        /// False while nothing in the game needs it yet. It then stands on the desk under a cover, and using
        /// it is refused with <see cref="Rejection.StampNotInUse"/>. The texts say why.
        /// </summary>
        public bool IsInUse { get; }
    }
}
