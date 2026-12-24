#nullable enable
using System;
using System.Text;

namespace Halt.Core.Serialization
{
    /// <summary>Reads what <see cref="StateWriter"/> wrote. Damaged data throws <see cref="DataFormatException"/>.</summary>
    public sealed class StateReader
    {
        private readonly byte[] _data;
        private int _position;

        public StateReader(byte[] data)
        {
            _data = data;
        }

        public int Remaining => _data.Length - _position;

        public byte ReadByte()
        {
            Require(1);
            return _data[_position++];
        }

        public bool ReadBool()
        {
            byte value = ReadByte();
            if (value > 1)
            {
                throw new DataFormatException("Expected 0 or 1 for a yes or no value.");
            }

            return value == 1;
        }

        public int ReadInt() => unchecked((int)(uint)ReadLittleEndian(4));

        public ushort ReadUShort() => (ushort)ReadLittleEndian(2);

        public long ReadLong() => unchecked((long)ReadLittleEndian(8));

        public ulong ReadULong() => ReadLittleEndian(8);

        public string ReadString() => Encoding.UTF8.GetString(ReadBytes());

        public byte[] ReadBytes() => ReadRaw(ReadInt());

        public byte[] ReadRaw(int count)
        {
            Require(count);
            var result = new byte[count];
            Buffer.BlockCopy(_data, _position, result, 0, count);
            _position += count;
            return result;
        }

        /// <summary>Reads a list length and checks that the data could really hold that many items.</summary>
        public int ReadCount(int minimumItemSize)
        {
            int count = ReadInt();
            if (count < 0 || (long)count * minimumItemSize > Remaining)
            {
                throw new DataFormatException("A list is longer than the data that holds it.");
            }

            return count;
        }

        public void ExpectEnd()
        {
            if (Remaining != 0)
            {
                throw new DataFormatException("There is unexpected data at the end.");
            }
        }

        private ulong ReadLittleEndian(int size)
        {
            Require(size);
            ulong value = 0;
            for (int i = 0; i < size; i++)
            {
                value |= (ulong)_data[_position++] << (8 * i);
            }

            return value;
        }

        private void Require(int count)
        {
            if (count < 0 || count > Remaining)
            {
                throw new DataFormatException("The data ends too early.");
            }
        }
    }
}
