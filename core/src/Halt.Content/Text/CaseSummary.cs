#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Cases;

namespace Halt.Content
{
    /// <summary>What to show after a stamp.</summary>
    public sealed class CaseSummary
    {
        internal CaseSummary(TextLine headline, IReadOnlyList<TextLine> earned, TextLine? exhibit, IReadOnlyList<CaseFinding> findings)
        {
            Headline = headline;
            Earned = earned;
            Exhibit = exhibit;
            Findings = findings;
        }

        /// <summary>Who it was and how it ended.</summary>
        public TextLine Headline { get; }

        /// <summary>One line for each flap.</summary>
        public IReadOnlyList<TextLine> Earned { get; }

        /// <summary>Says that the case gives one more pin today. Null when it does not.</summary>
        public TextLine? Exhibit { get; }

        /// <summary>Everything that was wrong, the found ones first. Empty for clean people. A hiding place is left
        /// out when the goods from it were claimed.</summary>
        public IReadOnlyList<CaseFinding> Findings { get; }
    }

    /// <summary>One thing that was wrong in a case.</summary>
    public sealed class CaseFinding
    {
        internal CaseFinding(TellKind kind, bool wasFound, string label, string name, TextLine what, TextLine rule, bool isDecisive)
        {
            Kind = kind;
            WasFound = wasFound;
            Label = label;
            Name = name;
            What = what;
            Rule = rule;
            IsDecisive = isDecisive;
        }

        public TellKind Kind { get; }

        public bool WasFound { get; }

        /// <summary>Whether the player claimed it. It never says that they did not notice.</summary>
        public string Label { get; }

        /// <summary>What kind of trouble it is, in a few words.</summary>
        public string Name { get; }

        /// <summary>What gave it away and where.</summary>
        public TextLine What { get; }

        /// <summary>The rulebook line that says which stamp this calls for.</summary>
        public TextLine Rule { get; }

        /// <summary>True when this alone calls for the right stamp. Show these clearly after a wrong one.</summary>
        public bool IsDecisive { get; }
    }
}
