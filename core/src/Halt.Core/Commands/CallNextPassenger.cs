#nullable enable
namespace Halt.Core.Commands
{
    /// <summary>Calls the next passenger on the train to the desk.</summary>
    public sealed class CallNextPassenger : Command
    {
        internal override CommandKind Kind => CommandKind.CallNextPassenger;
    }
}
