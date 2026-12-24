#nullable enable
namespace Halt.Core.World
{
    public sealed class FamilyName
    {
        public FamilyName(string name, string slip)
        {
            Name = name;
            Slip = slip;
        }

        public string Name { get; }

        /// <summary>The same name as a careless forger spells it.</summary>
        public string Slip { get; }
    }
}
