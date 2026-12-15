using System;

namespace Tricycle.Disc
{
    /// <summary>
    /// Bounds-checked big-endian reader over an in-memory disc structure file.
    /// Every read throws <see cref="FormatException"/> at end of data instead
    /// of returning a partial value.
    /// </summary>
    internal sealed class ByteReader
    {
        private readonly byte[] _data;
        private int _position;

        public ByteReader(byte[] data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
        }

        public int Position
        {
            get { return _position; }
        }

        public void Seek(long position)
        {
            if (position < 0 || position > _data.Length)
            {
                throw new FormatException("The disc structure data is truncated.");
            }

            _position = (int)position;
        }

        public byte[] ReadBytes(int count)
        {
            if (count < 0 || count > _data.Length - _position)
            {
                throw new FormatException("The disc structure data is truncated.");
            }

            var bytes = new byte[count];
            Buffer.BlockCopy(_data, _position, bytes, 0, count);
            _position += count;
            return bytes;
        }

        public void Skip(int count)
        {
            ReadBytes(count);
        }

        public byte ReadByte()
        {
            if (_position >= _data.Length)
            {
                throw new FormatException("The disc structure data is truncated.");
            }

            return _data[_position++];
        }

        public ushort ReadUInt16()
        {
            var bytes = ReadBytes(2);
            return (ushort)((bytes[0] << 8) | bytes[1]);
        }

        public uint ReadUInt32()
        {
            var bytes = ReadBytes(4);
            return ((uint)bytes[0] << 24) |
                   ((uint)bytes[1] << 16) |
                   ((uint)bytes[2] << 8) |
                   bytes[3];
        }
    }
}
