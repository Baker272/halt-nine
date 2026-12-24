#nullable enable
using System;
using System.Text;

namespace Halt.Core.Serialization
{
    /// <summary>
    /// Writes values in one fixed little-endian layout. Saves and state hashes both use it,
    /// so two states are equal exactly when their bytes are equal.
    /// </summary>
    public sealed class StateWriter
    {
        private byte[] _buffer = new byte[256];
        private int _length;

        public void WriteByte(byte value)
        {
            Reserve(1);
            _buffer[_length++] = value;
        }

        public void WriteBool(bool value) => WriteByte(value ? (byte)1 : (byte)0);

        public void WriteInt(int value) => WriteLittleEndian(unchecked((uint)value), 4);

        public void WriteUShort(ushort value) => WriteLittleEndian(value, 2);

        public void WriteLong(long value) => WriteLittleEndian(unchecked((ulong)value), 8);

        public void WriteULong(ulong value) => WriteLittleEndian(value, 8);

        public void WriteString(string value) => WriteBytes(Encoding.UTF8.GetBytes(value));

        /// <summary>Writes the length, then the bytes.</summary>
        public void WriteBytes(byte[] value)
        {
            WriteInt(value.Length);
            WriteRaw(value);
        }

        public void WriteRaw(byte[] value)
        {
            Reserve(value.Length);
            Buffer.BlockCopy(value, 0, _buffer, _length, value.Length);
            _length += value.Length;
        }

        public byte[] ToArray()
        {
            var result = new byte[_length];
            Buffer.BlockCopy(_buffer, 0, result, 0, _length);
            return result;
        }

        private void WriteLittleEndian(ulong value, int size)
        {
            Reserve(size);
            for (int i = 0; i < size; i++)
            {
                _buffer[_length++] = unchecked((byte)(value >> (8 * i)));
            }
        }

        private void Reserve(int extra)
        {
            int needed = checked(_length + extra);
            if (needed <= _buffer.Length)
            {
                return;
            }

            Array.Resize(ref _buffer, Math.Max(needed, checked(_buffer.Length * 2)));
        }
    }
}
