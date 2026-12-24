#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Bags
{
    /// <summary>What a bag is and what is packed where. The voxels are built from this when needed.</summary>
    internal sealed class BagRecord
    {
        public BagRecord(string modelId, IReadOnlyList<FoldedCloth> clothes, IReadOnlyList<PackedItem> items)
        {
            ModelId = modelId;
            Clothes = clothes;
            Items = items;
        }

        public string ModelId { get; }

        public IReadOnlyList<FoldedCloth> Clothes { get; }

        public IReadOnlyList<PackedItem> Items { get; }

        public void Write(StateWriter writer)
        {
            writer.WriteString(ModelId);
            writer.WriteInt(Clothes.Count);
            foreach (FoldedCloth piece in Clothes)
            {
                piece.Write(writer);
            }

            writer.WriteInt(Items.Count);
            foreach (PackedItem item in Items)
            {
                item.Write(writer);
            }
        }

        public static BagRecord Read(StateReader reader)
        {
            string modelId = reader.ReadString();
            var clothes = new FoldedCloth[reader.ReadCount(FoldedCloth.SmallestStoredSize)];
            for (int i = 0; i < clothes.Length; i++)
            {
                clothes[i] = FoldedCloth.Read(reader);
            }

            var items = new PackedItem[reader.ReadCount(PackedItem.SmallestStoredSize)];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = PackedItem.Read(reader);
            }

            return new BagRecord(modelId, clothes, items);
        }
    }
}
