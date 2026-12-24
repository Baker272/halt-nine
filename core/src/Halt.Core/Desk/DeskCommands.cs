#nullable enable
using Halt.Core.Commands;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;
using Halt.Core.Voxels;

namespace Halt.Core.Desk
{
    /// <summary>Calls the next passenger on the train to the desk.</summary>
    public sealed class CallNextPassenger : Command
    {
        internal const ushort StoredNumber = 201;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Lets the train leave now. Anyone not yet stamped goes through unprocessed.</summary>
    public sealed class SendTrain : Command
    {
        internal const ushort StoredNumber = 202;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Puts the bag on the scale.</summary>
    public sealed class Weigh : Command
    {
        internal const ushort StoredNumber = 203;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Takes the front off the bag, so that everything in the main part can be seen.</summary>
    public sealed class OpenBag : Command
    {
        internal const ushort StoredNumber = 204;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Takes an X-ray plate of the bag as it is now. Looking through its slices is free.</summary>
    public sealed class TakeXRay : Command
    {
        internal const ushort StoredNumber = 205;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Pries a hole into one side of the closed bag. The place is the U and V of <see cref="FaceFrame"/>.</summary>
    public sealed class Cut : Command
    {
        internal const ushort StoredNumber = 206;

        public Cut(FaceDirection face, int u, int v)
        {
            Face = face;
            U = u;
            V = v;
        }

        public FaceDirection Face { get; }

        public int U { get; }

        public int V { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteByte((byte)Face);
            writer.WriteInt(U);
            writer.WriteInt(V);
        }

        internal static Cut Read(StateReader reader) => new Cut((FaceDirection)reader.ReadByte(), reader.ReadInt(), reader.ReadInt());
    }

    /// <summary>Asks the passenger about two facts that do not seem to go together.</summary>
    public sealed class Ask : Command
    {
        internal const ushort StoredNumber = 207;

        public Ask(FactRef first, FactRef second)
        {
            First = first;
            Second = second;
        }

        public FactRef First { get; }

        public FactRef Second { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            First.Write(writer);
            Second.Write(writer);
        }

        internal static Ask Read(StateReader reader) => new Ask(FactRef.Read(reader), FactRef.Read(reader));
    }

    /// <summary>Claims that one fact, or two facts together, show that something is wrong. See <see cref="MostForOneCase"/>.</summary>
    public sealed class Cite : Command
    {
        /// <summary>How many claims a case has room for.</summary>
        public const int MostForOneCase = 2;

        internal const ushort StoredNumber = 208;

        public Cite(FactRef first, FactRef? second = null)
        {
            First = first;
            Second = second;
        }

        public FactRef First { get; }

        public FactRef? Second { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            First.Write(writer);
            Citation.WriteOptional(writer, Second);
        }

        internal static Cite Read(StateReader reader) => new Cite(FactRef.Read(reader), Citation.ReadOptional(reader));
    }

    /// <summary>Takes back a claim. The index is its place in the passenger's citations, from 0.</summary>
    public sealed class Withdraw : Command
    {
        internal const ushort StoredNumber = 209;

        public Withdraw(int index)
        {
            Index = index;
        }

        public int Index { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteInt(Index);

        internal static Withdraw Read(StateReader reader) => new Withdraw(reader.ReadInt());
    }

    /// <summary>Judges the passenger and closes the case.</summary>
    public sealed class Stamp : Command
    {
        internal const ushort StoredNumber = 210;

        public Stamp(Verdict verdict)
        {
            Verdict = verdict;
        }

        public Verdict Verdict { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteByte((byte)Verdict);

        internal static Stamp Read(StateReader reader) => new Stamp((Verdict)reader.ReadByte());
    }
}
