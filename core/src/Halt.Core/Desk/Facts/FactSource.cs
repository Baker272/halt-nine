#nullable enable
namespace Halt.Core.Desk.Facts
{
    /// <summary>Where a fact can be looked at. Stored in saves. Never reuse or renumber one.</summary>
    public enum FactSource : byte
    {
        /// <summary>The index is the place in the passenger's stack of papers.</summary>
        Document = 1,

        /// <summary>The index is the line in the rulebook.</summary>
        Rulebook = 2,

        /// <summary>Index 0 is what the scale shows. Index 1 is what it should show for the bag and the things in it that lie open.</summary>
        Scale = 3,

        /// <summary>The index says where in the bag the thing lies. It means nothing else and has gaps.</summary>
        Bag = 4,

        /// <summary>The index is the hiding place in the bag's model.</summary>
        Plate = 5,

        /// <summary>Index 0 is what the passenger says on stepping up. Replies count on from 1.</summary>
        Answer = 6,

        /// <summary>There is one face, index 0.</summary>
        Face = 7,
    }
}
