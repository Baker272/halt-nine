#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Saves
{
    /// <summary>
    /// Packs what the view wants to find again, together with the state it belongs to. The rules
    /// never read it. Anything wrong with it means the view starts tidy, never that a load fails.
    /// </summary>
    internal static class ViewDataCodec
    {
        public static byte[] Encode(ulong stateHash, byte[] viewData)
        {
            var writer = new StateWriter();
            writer.WriteULong(stateHash);
            writer.WriteULong(Hash64.Of(viewData));
            writer.WriteBytes(viewData);
            return writer.ToArray();
        }

        /// <summary>Returns null when the block is damaged or belongs to another state.</summary>
        public static byte[]? Decode(byte[] file, ulong stateHash)
        {
            try
            {
                var reader = new StateReader(file);
                ulong savedFor = reader.ReadULong();
                ulong checksum = reader.ReadULong();
                byte[] viewData = reader.ReadBytes();
                reader.ExpectEnd();
                return savedFor == stateHash && Hash64.Of(viewData) == checksum ? viewData : null;
            }
            catch (DataFormatException)
            {
                return null;
            }
        }
    }
}
