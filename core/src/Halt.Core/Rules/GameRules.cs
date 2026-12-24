#nullable enable
namespace Halt.Core.Rules
{
    /// <summary>Everything the simulation reads but never changes.</summary>
    public sealed class GameRules
    {
        public GameRules(DeskRules desk, ulong contentHash)
        {
            Desk = desk;
            ContentHash = contentHash;
        }

        public DeskRules Desk { get; }

        /// <summary>Identifies the content these rules came from, so a save can tell that the balance has changed.</summary>
        public ulong ContentHash { get; }
    }
}
