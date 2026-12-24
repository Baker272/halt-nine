#nullable enable
using Halt.Core.Commands;

namespace Halt.Core.Flow
{
    /// <summary>Ends Dawn and lets the train in.</summary>
    public sealed class OpenPlatform : Command
    {
        internal const ushort StoredNumber = 101;

        internal override ushort Number => StoredNumber;
    }

    /// <summary>Goes on to the next day, or ends the run after the last one.</summary>
    public sealed class EndDay : Command
    {
        internal const ushort StoredNumber = 102;

        internal override ushort Number => StoredNumber;
    }
}
