#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// The ways a case can give itself away: papers from 1, goods from 20, words from 40. Stored in
    /// saves. Never reuse or renumber one.
    /// </summary>
    public enum TellKind : byte
    {
        Expired = 1,
        IssuedOnClosedDay = 2,
        WrongSealShape = 3,
        PhotoMismatch = 4,
        BadSerial = 5,
        NotOnThisLine = 6,
        NameSpelledTwoWays = 7,
        MissingDocument = 8,
        PapersDisagree = 9,

        WeightMismatch = 20,
        SomethingHidden = 21,
        ForbiddenGoods = 22,
        LeanMismatch = 23,

        WrongStay = 40,
        WrongLandmark = 41,
        WrongOrigin = 42,
        WrongPurpose = 43,
        WrongDestination = 44,
    }

    /// <summary>
    /// One thing that was wrong, with the facts that prove it. Players see these only after the
    /// stamp, found or missed.
    /// </summary>
    public sealed class Tell
    {
        internal const int SmallestStoredSize = (2 * sizeof(byte)) + (2 * Fact.SmallestStoredSize) + sizeof(int) + (2 * sizeof(byte));

        internal Tell(TellKind kind, Suit suit, Fact rule, Fact fact, IReadOnlyList<Fact> against, bool enoughAlone, bool found = false)
        {
            Kind = kind;
            Suit = suit;
            Rule = rule;
            Fact = fact;
            Against = against;
            EnoughAlone = enoughAlone;
            WasFound = found;
        }

        public TellKind Kind { get; }

        public Suit Suit { get; }

        /// <summary>The rulebook line that says which stamp this calls for.</summary>
        public Fact Rule { get; }

        /// <summary>The stamp this alone would call for. The strictest one in a case is the right one.</summary>
        public Verdict Demands => (Verdict)Rule.Value.Number;

        /// <summary>The fact that is wrong.</summary>
        public Fact Fact { get; }

        /// <summary>The facts it clashes with. Any one of them proves it.</summary>
        public IReadOnlyList<Fact> Against { get; }

        /// <summary>True when the fact needs no second one to prove the point.</summary>
        public bool EnoughAlone { get; }

        /// <summary>True when the player cited it.</summary>
        public bool WasFound { get; }

        /// <summary>True for a hiding place with something in it, and for forbidden goods that lay in one.</summary>
        public bool WasHidden => (Fact.Ref.Source == FactSource.Plate || Fact.Ref.Source == FactSource.Bag) && Fact.Subject.Length > 0;

        /// <summary>
        /// True when these facts prove this tell, in either order. They have to mean this kind of fault and
        /// hold the fact that is wrong. Which of the lines about it they hold does not matter.
        /// </summary>
        public bool IsProvenBy(FactRef first, FactRef? second)
        {
            ClaimMeaning meaning = ClaimReader.MeaningOf(first, second);
            if (!IsMeantBy(meaning))
            {
                return false;
            }

            if (meaning == ClaimMeaning.WrongLandmark)
            {
                // Nobody names more than one sight, so there is only one to mean.
                return true;
            }

            if (second != null && !ClaimReader.IsLine(first) && !ClaimReader.IsLine(second.Value) && first.Field == second.Value.Field)
            {
                return (first.Equals(Fact.Ref) && IsAgainst(second.Value)) || (second.Value.Equals(Fact.Ref) && IsAgainst(first));
            }

            // Two measures that are too far apart. Neither is the wrong one. A weight needs the scale, though,
            // because the waybill lies on the desk before anybody used it.
            bool eitherWillDo = Kind == TellKind.PhotoMismatch || Kind == TellKind.LeanMismatch;
            return Holds(first) || (second != null && Holds(second.Value));

            bool Holds(FactRef reference) => reference.Equals(Fact.Ref) || (eitherWillDo && !ClaimReader.IsLine(reference) && IsAgainst(reference));
        }

        private bool IsAgainst(FactRef reference) => FactList.Find(Against, reference) != null;

        private bool IsMeantBy(ClaimMeaning meaning) => Kind switch
        {
            TellKind.Expired => meaning == ClaimMeaning.Expired,
            TellKind.IssuedOnClosedDay => meaning == ClaimMeaning.IssuedOnClosedDay,
            TellKind.WrongSealShape => meaning == ClaimMeaning.WrongSealShape,
            TellKind.PhotoMismatch => meaning == ClaimMeaning.WrongPerson,
            TellKind.BadSerial => meaning == ClaimMeaning.BadSerial,
            TellKind.NotOnThisLine => meaning == ClaimMeaning.NotOnThisLine,
            TellKind.NameSpelledTwoWays => meaning == ClaimMeaning.PapersDisagree,
            TellKind.MissingDocument => meaning == ClaimMeaning.MissingDocument,
            TellKind.PapersDisagree => meaning == ClaimMeaning.PapersDisagree || meaning == ClaimMeaning.OwnerDisagrees,
            TellKind.WeightMismatch => meaning == ClaimMeaning.WrongWeight,
            TellKind.LeanMismatch => meaning == ClaimMeaning.WrongLean,
            TellKind.SomethingHidden => meaning == ClaimMeaning.SomethingHidden,
            TellKind.ForbiddenGoods => meaning == ClaimMeaning.ForbiddenGoods,
            TellKind.WrongLandmark => meaning == ClaimMeaning.WrongLandmark,
            _ => meaning == ClaimMeaning.OwnerDisagrees || meaning == ClaimMeaning.WrongStory,
        };

        internal Tell AsFound(bool found) => new Tell(Kind, Suit, Rule, Fact, Against, EnoughAlone, found);

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteByte((byte)Suit);
            Rule.Write(writer);
            Fact.Write(writer);
            FactList.Write(writer, Against);
            writer.WriteBool(EnoughAlone);
            writer.WriteBool(WasFound);
        }

        internal static Tell Read(StateReader reader) => new Tell(
            (TellKind)reader.ReadByte(),
            (Suit)reader.ReadByte(),
            Fact.Read(reader),
            Fact.Read(reader),
            FactList.Read(reader),
            reader.ReadBool(),
            reader.ReadBool());
    }
}
