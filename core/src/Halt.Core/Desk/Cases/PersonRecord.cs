#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// One person and their whole case, built once when the train arrives. New generator code never
    /// changes a record that exists. The bag's voxels are built from it when needed.
    /// </summary>
    internal sealed class PersonRecord
    {
        public const int SmallestStoredSize = sizeof(int) + sizeof(byte) + (6 * sizeof(int));

        public PersonRecord(
            int id, PassengerType type, string bodyId, IReadOnlyList<Detail> face, IReadOnlyList<Document> documents, IReadOnlyList<Detail> statement, BagRecord bag)
        {
            Id = id;
            Type = type;
            BodyId = bodyId;
            Face = face;
            Documents = documents;
            Statement = statement;
            Bag = bag;
        }

        /// <summary>Unique in the run, counted from 1.</summary>
        public int Id { get; }

        public PassengerType Type { get; }

        /// <summary>The rig they are drawn with. It means nothing.</summary>
        public string BodyId { get; }

        public IReadOnlyList<Detail> Face { get; }

        public IReadOnlyList<Document> Documents { get; }

        /// <summary>What they say on stepping up, before anyone asks.</summary>
        public IReadOnlyList<Detail> Statement { get; }

        public BagRecord Bag { get; }

        /// <summary>The name on their first paper.</summary>
        public string Name
        {
            get
            {
                foreach (Detail detail in Documents[0].Details)
                {
                    if (detail.Field == FactField.Name)
                    {
                        return detail.Value.Text;
                    }
                }

                return "";
            }
        }

        /// <summary>The id behind one detail of their face, or an empty text.</summary>
        public string FaceValue(FactField field)
        {
            foreach (Detail detail in Face)
            {
                if (detail.Field == field)
                {
                    return detail.Value.Text;
                }
            }

            return "";
        }

        public void Write(StateWriter writer)
        {
            writer.WriteInt(Id);
            writer.WriteByte((byte)Type);
            writer.WriteString(BodyId);
            Detail.WriteList(writer, Face);
            writer.WriteInt(Documents.Count);
            foreach (Document document in Documents)
            {
                document.Write(writer);
            }

            Detail.WriteList(writer, Statement);
            Bag.Write(writer);
        }

        public static PersonRecord Read(StateReader reader)
        {
            int id = reader.ReadInt();
            var type = (PassengerType)reader.ReadByte();
            if (type < PassengerType.Clean || type > PassengerType.Liar)
            {
                throw new DataFormatException("Unknown passenger type " + (byte)type + ".");
            }

            string bodyId = reader.ReadString();
            IReadOnlyList<Detail> face = Detail.ReadList(reader);
            var documents = new Document[reader.ReadCount(Document.SmallestStoredSize)];
            if (documents.Length == 0)
            {
                throw new DataFormatException("Someone on the train has no papers at all.");
            }

            for (int i = 0; i < documents.Length; i++)
            {
                documents[i] = Document.Read(reader);
            }

            return new PersonRecord(id, type, bodyId, face, documents, Detail.ReadList(reader), BagRecord.Read(reader));
        }
    }
}
