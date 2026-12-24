#nullable enable
namespace Halt.Core.World
{
    /// <summary>One word of the world: an id for the rules and an English name for the screen.</summary>
    public sealed class Term
    {
        public Term(string id, string name)
        {
            Id = id;
            Name = name;
        }

        public string Id { get; }

        public string Name { get; }
    }
}
