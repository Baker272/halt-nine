#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Bags
{
    /// <summary>What a bag is and what is packed where. The voxels are built from this when needed.</summary>
    internal sealed class BagRecord
    {
        public BagRecord(string modelId, IReadOnlyList<PackedItem> items)
        {
            ModelId = modelId;
            Items = items;
        }

        public string ModelId { get; }

        public IReadOnlyList<PackedItem> Items { get; }

        public void Write(StateWriter writer)
        {
            writer.WriteString(ModelId);
            writer.WriteInt(Items.Count);
            foreach (PackedItem item in Items)
            {
                item.Write(writer);
            }
        }

        public static BagRecord Read(StateReader reader)
        {
            string modelId = reader.ReadString();
            var items = new PackedItem[reader.ReadCount(PackedItem.SmallestStoredSize)];
            for (int i = 0; i < items.Length; i++)
            {
                items[i] = PackedItem.Read(reader);
            }

            return new BagRecord(modelId, items);
        }
    }
}
