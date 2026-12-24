#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Commands
{
    /// <summary>One player action. Commands are the only way to change a run. They never change after they are made.</summary>
    public abstract class Command
    {
        private protected Command()
        {
        }

        /// <summary>Stored in saves. The hundreds say which area owns it. Never reuse or renumber one.</summary>
        internal abstract ushort Number { get; }

        /// <summary>Writes the command's own fields. Commands without fields write nothing.</summary>
        internal virtual void WriteFields(StateWriter writer)
        {
        }
    }
}
