using System.Buffers.Binary;
using System.Text;

namespace DanmuHelper.Protocol.Jce;

public sealed class JceInputStream
{
    private byte[] _buffer;
    private int _position;
    private int _length;

    public JceInputStream(byte[] buffer)
    {
        _buffer = buffer;
        _length = buffer.Length;
    }

    public int Position => _position;

    public int Length => _length;

    public void SetBuffer(byte[] buffer)
    {
        _buffer = buffer;
        _position = 0;
        _length = buffer.Length;
    }

    public int ReadRawInt32()
    {
        var value = BinaryPrimitives.ReadInt32BigEndian(_buffer.AsSpan(_position, 4));
        _position += 4;
        return value;
    }

    public JceHead ReadHead()
    {
        var temp = ReadRawUInt8();
        var tag = (temp & 0xF0) >> 4;
        var type = temp & 0x0F;
        if (tag >= 15)
        {
            tag = ReadRawUInt8();
        }

        return new JceHead(tag, type, tag >= 15 ? 2 : 1);
    }

    public JceHead PeekHead()
    {
        var position = _position;
        var head = ReadHead();
        _position = position;
        return head;
    }

    public bool SkipToTag(int tag, bool require)
    {
        while (_position < _length)
        {
            var head = PeekHead();
            if (tag <= head.Tag || head.Type == JceConstants.StructEnd)
            {
                return head.Type != JceConstants.StructEnd && tag == head.Tag;
            }

            _position += head.Size;
            SkipField(head.Type);
        }

        if (require)
        {
            throw new JceException($"require field not exist, tag:{tag}");
        }

        return false;
    }

    public void SkipField(int type)
    {
        switch (type)
        {
            case JceConstants.Int8:
                _position += 1;
                break;
            case JceConstants.Int16:
                _position += 2;
                break;
            case JceConstants.Int32:
                _position += 4;
                break;
            case JceConstants.Int64:
                _position += 8;
                break;
            case JceConstants.Float:
                _position += 4;
                break;
            case JceConstants.Double:
                _position += 8;
                break;
            case JceConstants.String1:
            {
                var size = ReadRawUInt8();
                _position += size;
                break;
            }
            case JceConstants.String4:
            {
                var size = ReadRawInt32();
                _position += size;
                break;
            }
            case JceConstants.StructBegin:
                SkipToStructEnd();
                break;
            case JceConstants.StructEnd:
            case JceConstants.Zero:
                break;
            case JceConstants.Map:
            {
                var size = ReadInt32(0, true, 0);
                for (var i = 0; i < size * 2; i++)
                {
                    var head = ReadHead();
                    SkipField(head.Type);
                }

                break;
            }
            case JceConstants.SimpleList:
            {
                var head = ReadHead();
                if (head.Type != JceConstants.Int8)
                {
                    throw new JceException($"skipField with invalid type, type value: {type},{head.Type}");
                }

                var size = ReadInt32(0, true, 0);
                _position += size;
                break;
            }
            case JceConstants.List:
            {
                var size = ReadInt32(0, true, 0);
                for (var i = 0; i < size; i++)
                {
                    var head = ReadHead();
                    SkipField(head.Type);
                }

                break;
            }
            default:
                throw new JceException($"skipField with invalid type, type value: {type}");
        }
    }

    public void SkipToStructEnd()
    {
        while (true)
        {
            var head = ReadHead();
            SkipField(head.Type);
            if (head.Type == JceConstants.StructEnd)
            {
                return;
            }
        }
    }

    public bool ReadBoolean(int tag, bool require, bool def = false)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => false,
            JceConstants.Int8 => ReadRawInt8() == 1,
            _ => throw new JceException($"read bool type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public sbyte ReadInt8(int tag, bool require, sbyte def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Int8 => ReadRawInt8(),
            _ => throw new JceException($"read int8 type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public short ReadInt16(int tag, bool require, short def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Int8 => ReadRawInt8(),
            JceConstants.Int16 => ReadRawInt16(),
            _ => throw new JceException($"read int16 type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public int ReadInt32(int tag, bool require, int def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Int8 => ReadRawInt8(),
            JceConstants.Int16 => ReadRawInt16(),
            JceConstants.Int32 => ReadRawInt32(),
            _ => throw new JceException($"read int32 type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public long ReadInt64(int tag, bool require, long def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Int8 => ReadRawInt8(),
            JceConstants.Int16 => ReadRawInt16(),
            JceConstants.Int32 => ReadRawInt32(),
            JceConstants.Int64 => ReadRawInt64(),
            _ => throw new JceException($"read int64 type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public float ReadFloat(int tag, bool require, float def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Float => ReadRawSingle(),
            _ => throw new JceException($"read float type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public double ReadDouble(int tag, bool require, double def = 0)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.Zero => 0,
            JceConstants.Double => ReadRawDouble(),
            _ => throw new JceException($"read double type mismatch, tag:{tag}, get type:{head.Type}")
        };
    }

    public string ReadString(int tag, bool require, string def = "")
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        return head.Type switch
        {
            JceConstants.String1 => ReadUtf8(ReadRawUInt8()),
            JceConstants.String4 => ReadUtf8(checked((int)ReadRawUInt32())),
            _ => throw new JceException($"read 'string' type mismatch, tag: {tag}, get type: {head.Type}.")
        };
    }

    public byte[] ReadBytes(int tag, bool require, byte[]? def = null)
    {
        if (!SkipToTag(tag, require))
        {
            return def ?? Array.Empty<byte>();
        }

        var head = ReadHead();
        if (head.Type == JceConstants.SimpleList)
        {
            var temp = ReadHead();
            if (temp.Type != JceConstants.Int8)
            {
                throw new JceException($"type mismatch, tag:{tag},type:{head.Type},{temp.Type}");
            }

            var size = ReadInt32(0, true, 0);
            return ReadRawBytes(size);
        }

        if (head.Type == JceConstants.List)
        {
            var size = ReadInt32(0, true, 0);
            return ReadRawBytes(size);
        }

        throw new JceException($"type mismatch, tag:{tag},type:{head.Type}");
    }

    public T? ReadStruct<T>(int tag, bool require, T? def) where T : class, IJceSerializable, new()
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        if (head.Type != JceConstants.StructBegin)
        {
            throw new JceException($"read struct type mismatch, tag: {tag}, get type: {head.Type}");
        }

        def ??= new T();
        def.ReadFrom(this);
        SkipToStructEnd();
        return def;
    }

    public IJceSerializable ReadStruct(int tag, bool require, IJceSerializable def)
    {
        if (!SkipToTag(tag, require))
        {
            return def;
        }

        var head = ReadHead();
        if (head.Type != JceConstants.StructBegin)
        {
            throw new JceException($"read struct type mismatch, tag: {tag}, get type: {head.Type}");
        }

        def.ReadFrom(this);
        SkipToStructEnd();
        return def;
    }

    public void ReadVector<T>(int tag, bool require, JceVector<T> value)
    {
        if (!SkipToTag(tag, require))
        {
            return;
        }

        var head = ReadHead();
        if (head.Type != JceConstants.List)
        {
            throw new JceException($"read 'vector' type mismatch, tag: {tag}, get type: {head.Type}");
        }

        var size = ReadInt32(0, true, 0);
        if (size < 0)
        {
            throw new JceException($"invalid size, tag: {tag}, type: {head.Type}, size: {size}");
        }

        value.Value.Clear();
        for (var i = 0; i < size; i++)
        {
            value.Value.Add(value.Proto.Read(this, 0, true));
        }
    }

    public void ReadMap<K, V>(int tag, bool require, JceMap<K, V> value) where K : notnull
    {
        if (!SkipToTag(tag, require))
        {
            return;
        }

        var head = ReadHead();
        if (head.Type != JceConstants.Map)
        {
            throw new JceException($"read 'map' type mismatch, tag: {tag}, get type: {head.Type}");
        }

        var size = ReadInt32(0, true, 0);
        if (size < 0)
        {
            throw new JceException($"invalid map, tag: {tag}, size: {size}");
        }

        value.Clear();
        for (var i = 0; i < size; i++)
        {
            var key = value.KeyType.Read(this, 0, true);
            var item = value.ValueType.Read(this, 1, true);
            value.Put(key, item);
        }
    }

    private int ReadRawUInt8()
    {
        EnsureAvailable(1);
        return _buffer[_position++];
    }

    private sbyte ReadRawInt8()
    {
        EnsureAvailable(1);
        return (sbyte)_buffer[_position++];
    }

    private short ReadRawInt16()
    {
        EnsureAvailable(2);
        var value = BinaryPrimitives.ReadInt16BigEndian(_buffer.AsSpan(_position, 2));
        _position += 2;
        return value;
    }

    private uint ReadRawUInt32()
    {
        EnsureAvailable(4);
        var value = BinaryPrimitives.ReadUInt32BigEndian(_buffer.AsSpan(_position, 4));
        _position += 4;
        return value;
    }

    private long ReadRawInt64()
    {
        EnsureAvailable(8);
        var value = BinaryPrimitives.ReadInt64BigEndian(_buffer.AsSpan(_position, 8));
        _position += 8;
        return value;
    }

    private float ReadRawSingle()
    {
        EnsureAvailable(4);
        var value = BinaryPrimitives.ReadSingleBigEndian(_buffer.AsSpan(_position, 4));
        _position += 4;
        return value;
    }

    private double ReadRawDouble()
    {
        EnsureAvailable(8);
        var value = BinaryPrimitives.ReadDoubleBigEndian(_buffer.AsSpan(_position, 8));
        _position += 8;
        return value;
    }

    private byte[] ReadRawBytes(int size)
    {
        if (size < 0)
        {
            throw new JceException($"invalid size: {size}");
        }

        EnsureAvailable(size);
        var value = _buffer.AsSpan(_position, size).ToArray();
        _position += size;
        return value;
    }

    private string ReadUtf8(int size)
    {
        return Encoding.UTF8.GetString(ReadRawBytes(size));
    }

    private void EnsureAvailable(int size)
    {
        if (size < 0 || _position + size > _length)
        {
            throw new JceException($"read out of range, position:{_position}, size:{size}, length:{_length}");
        }
    }
}
