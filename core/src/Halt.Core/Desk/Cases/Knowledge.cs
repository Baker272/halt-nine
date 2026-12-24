#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>What the player has found out about the passenger at the desk, and what they claim.</summary>
    internal sealed class Knowledge
    {
        public const int MostCitations = 2;

        /// <summary>Facts that a tool or a question brought up, in that order. Papers and faces are free and not listed.</summary>
        public List<Fact> Facts { get; } = new List<Fact>();

        public bool IsBagOpen { get; set; }

        public List<BagCut> Cuts { get; } = new List<BagCut>();

        /// <summary>How many cuts there were when the plate was taken. Null without a plate.</summary>
        public int? PlateAfterCuts { get; set; }

        /// <summary>The pairs asked about. Question n is answered by Answer[n + 1].</summary>
        public List<Citation> Questions { get; } = new List<Citation>();

        public List<Citation> Citations { get; } = new List<Citation>();

        public void Reveal(Fact fact)
        {
            for (int i = 0; i < Facts.Count; i++)
            {
                if (Facts[i].Ref.Equals(fact.Ref))
                {
                    Facts[i] = fact;
                    return;
                }
            }

            Facts.Add(fact);
        }

        public void Write(StateWriter writer)
        {
            FactList.Write(writer, Facts);
            writer.WriteBool(IsBagOpen);
            writer.WriteInt(Cuts.Count);
            foreach (BagCut cut in Cuts)
            {
                cut.Write(writer);
            }

            writer.WriteInt(PlateAfterCuts ?? -1);
            WriteList(writer, Questions);
            WriteList(writer, Citations);
        }

        public static Knowledge Read(StateReader reader)
        {
            var knowledge = new Knowledge();
            knowledge.Facts.AddRange(FactList.Read(reader));
            knowledge.IsBagOpen = reader.ReadBool();
            int cuts = reader.ReadCount(BagCut.StoredSize);
            for (int i = 0; i < cuts; i++)
            {
                knowledge.Cuts.Add(BagCut.Read(reader));
            }

            int plate = reader.ReadInt();
            knowledge.PlateAfterCuts = plate < 0 ? (int?)null : plate;
            ReadList(reader, knowledge.Questions);
            ReadList(reader, knowledge.Citations);
            if (plate > cuts || knowledge.Citations.Count > MostCitations)
            {
                throw new DataFormatException("What the player knows is impossible.");
            }

            return knowledge;
        }

        private static void WriteList(StateWriter writer, List<Citation> pairs)
        {
            writer.WriteInt(pairs.Count);
            foreach (Citation pair in pairs)
            {
                pair.Write(writer);
            }
        }

        private static void ReadList(StateReader reader, List<Citation> pairs)
        {
            int count = reader.ReadCount(Citation.SmallestStoredSize);
            for (int i = 0; i < count; i++)
            {
                pairs.Add(Citation.Read(reader));
            }
        }
    }
}
