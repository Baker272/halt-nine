#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Commands
{
    /// <summary>One player action. Commands are the only way to change a run, and they are what a save replays.</summary>
    public abstract class Command
    {
        private protected Command()
        {
        }

        internal abstract CommandKind Kind { get; }

        /// <summary>Writes the command's own fields. Commands without fields write nothing.</summary>
        internal virtual void WriteFields(StateWriter writer)
        {
        }
    }

    /// <summary>Stored in saves. Never reuse or renumber a value.</summary>
    internal enum CommandKind : ushort
    {
        CallNextPassenger = 1,
    }
}
