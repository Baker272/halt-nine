#nullable enable
using System;
using System.IO;
using System.IO.Compression;
using Halt.Core.Serialization;

namespace Halt.Core.Saves
{
    /// <summary>
    /// Turns a save into one block of bytes and back.
    /// Layout: "HNSV", format version, checksum of everything else, unpacked size, packed body.
    /// The part up to the checksum must stay the same in every future version.
    /// </summary>
    public static class SaveCodec
    {
        /// <summary>
        /// Raise this when the body or any state layout changes. Each raise needs a migration
        /// here and a test that loads a real save from the older version. Until the save freeze at
        /// Gate 2 the layout may still change without that, and old development saves are thrown away.
        /// </summary>
        public const ushort FormatVersion = 1;

        private const int MaxBodySize = 64 * 1024 * 1024;

        private static readonly byte[] Magic = { (byte)'H', (byte)'N', (byte)'S', (byte)'V' };

        public static byte[] Encode(SaveData save)
        {
            var body = new StateWriter();
            body.WriteInt(save.RulesVersion);
            body.WriteULong(save.ContentHash);
            body.WriteBytes(save.Snapshot);
            body.WriteBytes(save.Checkpoint);
            body.WriteInt(save.CommandCount);
            body.WriteBytes(save.Commands);
            byte[] unpacked = body.ToArray();

            var tail = new StateWriter();
            tail.WriteInt(unpacked.Length);
            tail.WriteBytes(Pack(unpacked));
            byte[] tailBytes = tail.ToArray();

            var file = new StateWriter();
            file.WriteRaw(Magic);
            file.WriteUShort(FormatVersion);
            file.WriteULong(Checksum(FormatVersion, tailBytes));
            file.WriteRaw(tailBytes);
            return file.ToArray();
        }

        /// <exception cref="SaveException">The bytes cannot be used.</exception>
        public static SaveData Decode(byte[] file)
        {
            try
            {
                return DecodeUnchecked(file);
            }
            catch (Exception e) when (e is DataFormatException || e is InvalidDataException)
            {
                throw new SaveException(SaveProblem.Damaged, "The save is damaged: " + e.Message, e);
            }
        }

        private static SaveData DecodeUnchecked(byte[] file)
        {
            var reader = new StateReader(file);
            byte[] magic = reader.ReadRaw(Magic.Length);
            for (int i = 0; i < Magic.Length; i++)
            {
                if (magic[i] != Magic[i])
                {
                    throw new DataFormatException("This is not a Halt Nine save.");
                }
            }

            ushort version = reader.ReadUShort();
            ulong checksum = reader.ReadULong();
            byte[] tailBytes = reader.ReadRaw(reader.Remaining);
            if (Checksum(version, tailBytes) != checksum)
            {
                throw new DataFormatException("The checksum does not match.");
            }

            if (version > FormatVersion)
            {
                throw new SaveException(SaveProblem.TooNew, "The save needs a newer version of the game.");
            }

            if (version != FormatVersion)
            {
                throw new DataFormatException("Unknown save version " + version + ".");
            }

            var tail = new StateReader(tailBytes);
            int unpackedSize = tail.ReadInt();
            byte[] packed = tail.ReadBytes();
            tail.ExpectEnd();

            var body = new StateReader(Unpack(packed, unpackedSize));
            int rulesVersion = body.ReadInt();
            ulong contentHash = body.ReadULong();
            byte[] snapshot = body.ReadBytes();
            byte[] checkpoint = body.ReadBytes();
            int commandCount = body.ReadInt();
            byte[] commands = body.ReadBytes();
            body.ExpectEnd();
            return new SaveData(rulesVersion, contentHash, snapshot, checkpoint, commandCount, commands);
        }

        private static ulong Checksum(ushort version, byte[] tail)
        {
            var writer = new StateWriter();
            writer.WriteUShort(version);
            writer.WriteRaw(tail);
            return Hash64.Of(writer.ToArray());
        }

        private static byte[] Pack(byte[] data)
        {
            using var output = new MemoryStream();
            using (var deflate = new DeflateStream(output, CompressionLevel.Fastest, leaveOpen: true))
            {
                deflate.Write(data, 0, data.Length);
            }

            return output.ToArray();
        }

        private static byte[] Unpack(byte[] packed, int size)
        {
            if (size < 0 || size > MaxBodySize)
            {
                throw new DataFormatException("The save claims an impossible size.");
            }

            var result = new byte[size];
            using var input = new MemoryStream(packed);
            using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            int filled = 0;
            while (filled < size)
            {
                int read = deflate.Read(result, filled, size - filled);
                if (read == 0)
                {
                    throw new DataFormatException("The packed data ends too early.");
                }

                filled += read;
            }

            return result;
        }
    }
}
