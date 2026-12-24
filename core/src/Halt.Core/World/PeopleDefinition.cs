#nullable enable
using System.Collections.Generic;

namespace Halt.Core.World
{
    /// <summary>What passengers can be called and look like.</summary>
    public sealed class PeopleDefinition
    {
        private readonly IReadOnlyDictionary<string, string> _modelIds;

        public PeopleDefinition(
            IReadOnlyList<string> givenNames,
            IReadOnlyList<FamilyName> familyNames,
            IReadOnlyList<Term> hats,
            IReadOnlyList<Term> scars,
            int lowestHeight,
            int highestHeight,
            IReadOnlyList<string> bodies,
            IReadOnlyDictionary<string, string> modelIds)
        {
            GivenNames = givenNames;
            FamilyNames = familyNames;
            Hats = hats;
            Scars = scars;
            LowestHeight = lowestHeight;
            HighestHeight = highestHeight;
            Bodies = bodies;
            _modelIds = modelIds;
        }

        public IReadOnlyList<string> GivenNames { get; }

        public IReadOnlyList<FamilyName> FamilyNames { get; }

        /// <summary>Having no hat is one of them.</summary>
        public IReadOnlyList<Term> Hats { get; }

        /// <summary>Having no scar is one of them.</summary>
        public IReadOnlyList<Term> Scars { get; }

        /// <summary>In centimetres.</summary>
        public int LowestHeight { get; }

        public int HighestHeight { get; }

        /// <summary>The rigs people are drawn with. Who gets which one is pure chance.</summary>
        public IReadOnlyList<string> Bodies { get; }

        public bool HasBody(string id)
        {
            foreach (string body in Bodies)
            {
                if (body == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The model of a hat or a scar. Null when there is nothing to draw for it.</summary>
        public string? ModelOf(string id) => _modelIds.TryGetValue(id, out string? model) ? model : null;
    }
}
