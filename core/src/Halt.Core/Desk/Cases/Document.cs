#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>One detail with its value, before anyone knows which paper it is on.</summary>
    internal readonly struct Detail
    {
        public const int SmallestStoredSize = sizeof(byte) + FactValue.SmallestStoredSize;

        public Detail(FactField field, FactValue value)
        {
            Field = field;
            Value = value;
        }

        public FactField Field { get; }

        public FactValue Value { get; }

        public static void WriteList(StateWriter writer, IReadOnlyList<Detail> details)
        {
            writer.WriteInt(details.Count);
            foreach (Detail detail in details)
            {
                writer.WriteByte((byte)detail.Field);
                detail.Value.Write(writer);
            }
        }

        public static IReadOnlyList<Detail> ReadList(StateReader reader)
        {
            var details = new Detail[reader.ReadCount(SmallestStoredSize)];
            for (int i = 0; i < details.Length; i++)
            {
                details[i] = new Detail((FactField)reader.ReadByte(), FactValue.Read(reader));
            }

            return details;
        }
    }

    /// <summary>A paper as it lies on the desk, with whatever is wrong on it.</summary>
    internal sealed class Document
    {
        public const int SmallestStoredSize = sizeof(byte) + sizeof(int);

        public Document(DocumentKind kind, IReadOnlyList<Detail> details)
        {
            Kind = kind;
            Details = details;
        }

        public DocumentKind Kind { get; }

        public IReadOnlyList<Detail> Details { get; }

        public void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            Detail.WriteList(writer, Details);
        }

        public static Document Read(StateReader reader) =>
            new Document((DocumentKind)reader.ReadByte(), Detail.ReadList(reader));
    }
}
