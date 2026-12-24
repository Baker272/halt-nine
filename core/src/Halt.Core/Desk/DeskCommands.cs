#nullable enable
using Halt.Core.Commands;

namespace Halt.Core.Desk
{
    /// <summary>Calls the next passenger on the train to the desk.</summary>
    public sealed class CallNextPassenger : Command
    {
        internal const ushort StoredNumber = 201;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Lets the train leave now. Anyone not yet checked goes through unprocessed.</summary>
    public sealed class SendTrain : Command
    {
        internal const ushort StoredNumber = 202;

        internal override ushort Number => StoredNumber;
    }
}
