using System.Buffers.Binary;
using System.Text;

namespace DanmuHelper.Protocol.Jce;

public sealed class JceOutputStream
{
    private readonly MemoryStream _buffer = new();

    public byte[] ToArray() => _buffer.ToArray();

    public void Clear()
    {
        _buffer.SetLength(0);
    }

    public void WriteHead(int tag, int type)
    {
        if (tag < 15)
        {
            _buffer.WriteByte((byte)(((tag << 4) & 0xF0) | type));
            return;
        }

        _buffer.WriteByte((byte)(0xF0 | type));
        _buffer.WriteByte((byte)tag);
    }

    public void WriteBoolean(int tag, bool value) => WriteInt8(tag, value ? (sbyte)1 : (sbyte)0);

    public void WriteInt8(int tag, sbyte value)
    {
        if (value == 0)
        {
            WriteHead(tag, JceConstants.Zero);
            return;
        }

        WriteHead(tag, JceConstants.Int8);
        _buffer.WriteByte((byte)value);
    }

    public void WriteInt16(int tag, short value)
    {
        if (value is >= -128 and <= 127)
        {
            WriteInt8(tag, (sbyte)value);
            return;
        }

        WriteHead(tag, JceConstants.Int16);
        Span<byte> bytes = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteInt32(int tag, int value)
    {
        if (value is >= short.MinValue and <= short.MaxValue)
        {
            WriteInt16(tag, (short)value);
            return;
        }

        WriteHead(tag, JceConstants.Int32);
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteInt64(int tag, long value)
    {
        if (value is >= int.MinValue and <= int.MaxValue)
        {
            WriteInt32(tag, (int)value);
            return;
        }

        WriteHead(tag, JceConstants.Int64);
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteUInt8(int tag, byte value) => WriteInt16(tag, value);

    public void WriteUInt16(int tag, ushort value) => WriteInt32(tag, value);

    public void WriteUInt32(int tag, uint value) => WriteInt64(tag, value);

    public void WriteFloat(int tag, float value)
    {
        if (value == 0)
        {
            WriteHead(tag, JceConstants.Zero);
            return;
        }

        WriteHead(tag, JceConstants.Float);
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteSingleBigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteDouble(int tag, double value)
    {
        if (value == 0)
        {
            WriteHead(tag, JceConstants.Zero);
            return;
        }

        WriteHead(tag, JceConstants.Double);
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteStruct(int tag, IJceSerializable value)
    {
        WriteHead(tag, JceConstants.StructBegin);
        value.WriteTo(this);
        WriteHead(0, JceConstants.StructEnd);
    }

    public void WriteString(int tag, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        if (bytes.Length > 255)
        {
            WriteHead(tag, JceConstants.String4);
            WriteRawUInt32((uint)bytes.Length);
        }
        else
        {
            WriteHead(tag, JceConstants.String1);
            _buffer.WriteByte((byte)bytes.Length);
        }

        _buffer.Write(bytes);
    }

    public void WriteBytes(int tag, byte[] value)
    {
        WriteHead(tag, JceConstants.SimpleList);
        WriteHead(0, JceConstants.Int8);
        WriteInt32(0, value.Length);
        _buffer.Write(value);
    }

    public void WriteVector<T>(int tag, JceVector<T> value)
    {
        WriteHead(tag, JceConstants.List);
        WriteInt32(0, value.Count);
        foreach (var item in value.Value)
        {
            value.Proto.Write(this, 0, item);
        }
    }

    public void WriteMap<K, V>(int tag, JceMap<K, V> value) where K : notnull
    {
        WriteHead(tag, JceConstants.Map);
        WriteInt32(0, value.Count);
        foreach (var pair in value.Value)
        {
            value.KeyType.Write(this, 0, pair.Key);
            value.ValueType.Write(this, 1, pair.Value);
        }
    }

    public void WriteRawInt32(int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteRawUInt32(uint value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, value);
        _buffer.Write(bytes);
    }

    public void WriteRawBytes(ReadOnlySpan<byte> value) => _buffer.Write(value);
}
