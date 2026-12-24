#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Facts
{
    internal static class FactList
    {
        public static void Write(StateWriter writer, IReadOnlyList<Fact> facts)
        {
            writer.WriteInt(facts.Count);
            foreach (Fact fact in facts)
            {
                fact.Write(writer);
            }
        }

        public static IReadOnlyList<Fact> Read(StateReader reader)
        {
            var facts = new Fact[reader.ReadCount(Fact.SmallestStoredSize)];
            for (int i = 0; i < facts.Length; i++)
            {
                facts[i] = Fact.Read(reader);
            }

            return facts;
        }

        public static Fact? Find(IReadOnlyList<Fact> facts, FactRef reference)
        {
            foreach (Fact fact in facts)
            {
                if (fact.Ref.Equals(reference))
                {
                    return fact;
                }
            }

            return null;
        }
    }
}
