#nullable enable
namespace Halt.Core.Board
{
    /// <summary>When a seal acts while a pull is scored. All of one pass come before the next.</summary>
    internal enum ScorePass
    {
        AddProof,
        AddWeight,

        /// <summary>In thousandths. The total rounds down after each one.</summary>
        Multiply,
    }

    /// <summary>
    /// One thing a seal does to a score. Content names a kind and its numbers, and each kind is one
    /// class here plus one reader in Halt.Content.
    /// </summary>
    public abstract class SealEffect
    {
        /// <summary>The factor in thousandths that changes nothing.</summary>
        internal const int TimesOne = 1000;

        private protected SealEffect(SealAsk ask)
        {
            Ask = ask;
        }

        /// <summary>What the player has to do to get the most out of it.</summary>
        public SealAsk Ask { get; }

        internal abstract ScorePass Pass { get; }

        /// <summary>What it adds, or the factor in thousandths. 0 or <see cref="TimesOne"/> means that it does nothing.</summary>
        internal abstract long Amount(ScoredPull pull);
    }
}
