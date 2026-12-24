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
    }

    /// <summary>
    /// One thing that was wrong, with the facts that prove it. Players see these only after the
    /// stamp, found or missed.
    /// </summary>
    public sealed class Tell
    {
        internal const int SmallestStoredSize = (3 * sizeof(byte)) + Fact.SmallestStoredSize + sizeof(int) + sizeof(byte);

        internal Tell(TellKind kind, Suit suit, Verdict demands, Fact fact, IReadOnlyList<Fact> against, bool enoughAlone, bool found = false)
        {
            Kind = kind;
            Suit = suit;
            Demands = demands;
            Fact = fact;
            Against = against;
            EnoughAlone = enoughAlone;
            WasFound = found;
        }

        public TellKind Kind { get; }

        public Suit Suit { get; }

        /// <summary>The stamp this alone would call for. The strictest one in a case is the right one.</summary>
        public Verdict Demands { get; }

        /// <summary>The fact that is wrong.</summary>
        public Fact Fact { get; }

        /// <summary>The facts it clashes with. Any one of them proves it.</summary>
        public IReadOnlyList<Fact> Against { get; }

        /// <summary>True when the fact needs no second one to prove the point.</summary>
        public bool EnoughAlone { get; }

        /// <summary>True when the player cited it.</summary>
        public bool WasFound { get; }

        /// <summary>True when these facts prove this tell, in either order.</summary>
        internal bool IsProvenBy(FactRef first, FactRef? second)
        {
            if (second == null)
            {
                return EnoughAlone && first.Equals(Fact.Ref);
            }

            return (first.Equals(Fact.Ref) && FactList.Find(Against, second.Value) != null) ||
                (second.Value.Equals(Fact.Ref) && FactList.Find(Against, first) != null);
        }

        internal Tell AsFound(bool found) => new Tell(Kind, Suit, Demands, Fact, Against, EnoughAlone, found);

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteByte((byte)Suit);
            writer.WriteByte((byte)Demands);
            Fact.Write(writer);
            FactList.Write(writer, Against);
            writer.WriteBool(EnoughAlone);
            writer.WriteBool(WasFound);
        }

        internal static Tell Read(StateReader reader) => new Tell(
            (TellKind)reader.ReadByte(),
            (Suit)reader.ReadByte(),
            (Verdict)reader.ReadByte(),
            Fact.Read(reader),
            FactList.Read(reader),
            reader.ReadBool(),
            reader.ReadBool());
    }
}
