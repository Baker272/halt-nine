#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Serialization;

namespace Halt.Core.Debugging
{
    /// <summary>Marks a run as a debug run, for good. No other debug command works before it.</summary>
    public sealed class StartDebugging : Command
    {
        internal const ushort StoredNumber = 9001;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Goes straight to a phase of any day, with a new train where there is one. Flaps and seals stay.</summary>
    public sealed class JumpTo : Command
    {
        internal const ushort StoredNumber = 9002;

        public JumpTo(int day, Phase phase)
        {
            Day = day;
            Phase = phase;
        }

        public int Day { get; }

        public Phase Phase { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteInt(Day);
            writer.WriteUShort((ushort)Phase);
        }
    }

    /// <summary>Sets the Pressure that the train has left.</summary>
    public sealed class SetPressure : Command
    {
        internal const ushort StoredNumber = 9003;

        public const int Most = 999;

        public SetPressure(int pressure)
        {
            Pressure = pressure;
        }

        public int Pressure { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteInt(Pressure);
    }

    /// <summary>Adds one flap to the Evidence.</summary>
    public sealed class GiveEvidence : Command
    {
        internal const ushort StoredNumber = 9004;

        public const int HighestValue = 99;

        public GiveEvidence(Suit suit, int value)
        {
            Suit = suit;
            Value = value;
        }

        public Suit Suit { get; }

        public int Value { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteByte((byte)Suit);
            writer.WriteInt(Value);
        }
    }

    /// <summary>Puts a seal at the right end of the rack.</summary>
    public sealed class GiveSeal : Command
    {
        internal const ushort StoredNumber = 9005;

        public GiveSeal(string sealId)
        {
            SealId = sealId;
        }

        public string SealId { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteString(SealId);
    }

    /// <summary>Takes a seal off the rack.</summary>
    public sealed class RemoveSeal : Command
    {
        internal const ushort StoredNumber = 9006;

        public RemoveSeal(string sealId)
        {
            SealId = sealId;
        }

        public string SealId { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteString(SealId);
    }

    /// <summary>
    /// Puts one more person on the train, next in line. The case is built and checked for fairness like
    /// any other, only again and again until it has the fault.
    /// </summary>
    public sealed class BringPassenger : Command
    {
        internal const ushort StoredNumber = 9007;

        /// <param name="fault">Something that has to be wrong with them, or null for anyone of that type.</param>
        public BringPassenger(PassengerType type, TellKind? fault = null)
        {
            Type = type;
            Fault = fault;
        }

        /// <summary>Somebody of the type that this fault belongs to.</summary>
        public static BringPassenger With(TellKind fault) => new BringPassenger(DebugArea.TypeWith(fault), fault);

        public PassengerType Type { get; }

        public TellKind? Fault { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer)
        {
            writer.WriteByte((byte)Type);
            writer.WriteByte((byte)(Fault ?? 0));
        }
    }

    /// <summary>Takes the person at the desk off the train, as if they had never been on it.</summary>
    public sealed class SkipPassenger : Command
    {
        internal const ushort StoredNumber = 9008;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Closes the case at the desk with the right stamp and right claims, and pays for it like the desk.</summary>
    public sealed class StampRight : Command
    {
        internal const ushort StoredNumber = 9009;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Does the same for everyone who is left, and sends the train off.</summary>
    public sealed class FinishTrainRight : Command
    {
        internal const ushort StoredNumber = 9010;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Ends the pulls. The Duty changes as far as it must for the day to be won or missed.</summary>
    public sealed class CloseBoard : Command
    {
        internal const ushort StoredNumber = 9011;

        public CloseBoard(bool dutyMet)
        {
            DutyMet = dutyMet;
        }

        public bool DutyMet { get; }

        internal override ushort Number => StoredNumber;

        internal override void WriteFields(StateWriter writer) => writer.WriteBool(DutyMet);
    }
}
#endif
