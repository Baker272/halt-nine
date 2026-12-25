#nullable enable
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Bots.Solver
{
    /// <summary>One thing the solver holds against a passenger, with the facts it would cite for it.</summary>
    public sealed class Finding
    {
        internal Finding(TellKind kind, Verdict callsFor, FactRef wrong, FactRef? against, int cost, bool isHidden = false)
        {
            Kind = kind;
            CallsFor = callsFor;
            Wrong = wrong;
            Against = against;
            Cost = cost;
            IsHidden = isHidden;
        }

        /// <summary>The solver's own name for it. The game may see it differently, and then the audit says so.</summary>
        public TellKind Kind { get; }

        /// <summary>Whether it is about the papers, the bag or the story.</summary>
        public Suit Suit => Kind >= TellKind.WrongStay ? Suit.Word : Kind >= TellKind.WeightMismatch ? Suit.Goods : Suit.Paper;

        /// <summary>The stamp the rulebook asks for because of this.</summary>
        public Verdict CallsFor { get; }

        public FactRef Wrong { get; }

        /// <summary>Null when the fact is wrong on its own.</summary>
        public FactRef? Against { get; }

        /// <summary>The Pressure for the tools that lead straight to it, without calling the passenger.</summary>
        public int Cost { get; }

        /// <summary>True for goods that lay in a hiding place.</summary>
        public bool IsHidden { get; }

        public override string ToString() => Kind + ": " + Wrong + (Against == null ? "" : " against " + Against);
    }
}
