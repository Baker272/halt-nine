#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>How one case ended, with everything that was wrong in it. This is public because the case is closed.</summary>
    public sealed class CaseResult
    {
        internal const int SmallestStoredSize = (5 * sizeof(int)) + (5 * sizeof(byte));

        internal CaseResult(
            int personId,
            string name,
            PassengerType type,
            Verdict? verdict,
            Verdict rightVerdict,
            bool wasRight,
            bool wasProofCancelled,
            IReadOnlyList<Flap> flaps,
            IReadOnlyList<Tell> tells,
            IReadOnlyList<DocumentKind> documents)
        {
            PersonId = personId;
            Name = name;
            Type = type;
            Verdict = verdict;
            RightVerdict = rightVerdict;
            WasRight = wasRight;
            WasProofCancelled = wasProofCancelled;
            Flaps = flaps;
            Tells = tells;
            Documents = documents;
        }

        public int PersonId { get; }

        /// <summary>As on their first paper.</summary>
        public string Name { get; }

        public PassengerType Type { get; }

        /// <summary>Null when the train left before anyone stamped them.</summary>
        public Verdict? Verdict { get; }

        /// <summary>For clean people this is Pass, and Settle is just as right.</summary>
        public Verdict RightVerdict { get; }

        public bool WasRight { get; }

        /// <summary>True when a wrong claim cancelled the right one, so the stamp paid as if nothing was shown.</summary>
        public bool WasProofCancelled { get; }

        /// <summary>What it earned. Soot is the price of a mistake.</summary>
        public IReadOnlyList<Flap> Flaps { get; }

        /// <summary>Everything that was wrong, found or missed. Empty for clean people.</summary>
        public IReadOnlyList<Tell> Tells { get; }

        /// <summary>
        /// The papers they had, in the order of the stack. The index of a <see cref="FactRef"/> to a
        /// paper is its place here, so a text can name it after they have left.
        /// </summary>
        public IReadOnlyList<DocumentKind> Documents { get; }

        /// <summary>
        /// The tell that made <see cref="RightVerdict"/> right. Show its goods and its rule after a
        /// wrong stamp, so that everyone can see why. Null for clean people.
        /// </summary>
        public Tell? Decisive
        {
            get
            {
                foreach (Tell tell in Tells)
                {
                    if (tell.Demands == RightVerdict)
                    {
                        return tell;
                    }
                }

                return null;
            }
        }

        internal void Write(StateWriter writer)
        {
            writer.WriteInt(PersonId);
            writer.WriteString(Name);
            writer.WriteByte((byte)Type);
            writer.WriteByte(Verdict == null ? (byte)0 : (byte)Verdict.Value);
            writer.WriteByte((byte)RightVerdict);
            writer.WriteBool(WasRight);
            writer.WriteBool(WasProofCancelled);
            writer.WriteInt(Flaps.Count);
            foreach (Flap flap in Flaps)
            {
                flap.Write(writer);
            }

            writer.WriteInt(Tells.Count);
            foreach (Tell tell in Tells)
            {
                tell.Write(writer);
            }

            writer.WriteInt(Documents.Count);
            foreach (DocumentKind document in Documents)
            {
                writer.WriteByte((byte)document);
            }
        }

        internal static CaseResult Read(StateReader reader)
        {
            int personId = reader.ReadInt();
            string name = reader.ReadString();
            var type = (PassengerType)reader.ReadByte();
            byte verdict = reader.ReadByte();
            var rightVerdict = (Verdict)reader.ReadByte();
            bool wasRight = reader.ReadBool();
            bool wasProofCancelled = reader.ReadBool();
            if (verdict > (byte)Cases.Verdict.Seal)
            {
                throw new DataFormatException("Unknown stamp " + verdict + ".");
            }

            var flaps = new Flap[reader.ReadCount(sizeof(byte) + sizeof(int))];
            for (int i = 0; i < flaps.Length; i++)
            {
                flaps[i] = Flap.Read(reader);
            }

            var tells = new Tell[reader.ReadCount(Tell.SmallestStoredSize)];
            for (int i = 0; i < tells.Length; i++)
            {
                tells[i] = Tell.Read(reader);
            }

            var documents = new DocumentKind[reader.ReadCount(sizeof(byte))];
            for (int i = 0; i < documents.Length; i++)
            {
                documents[i] = (DocumentKind)reader.ReadByte();
            }

            return new CaseResult(
                personId, name, type, verdict == 0 ? (Verdict?)null : (Verdict)verdict, rightVerdict, wasRight, wasProofCancelled, flaps, tells, documents);
        }
    }
}
