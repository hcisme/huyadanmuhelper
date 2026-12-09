namespace DanmuHelper.Protocol.Jce;

public sealed class JceInt8Type : IJceType<sbyte>
{
    public sbyte Read(JceInputStream input, int tag, bool require) => input.ReadInt8(tag, require, 0);

    public void Write(JceOutputStream output, int tag, sbyte value) => output.WriteInt8(tag, value);
}

public sealed class JceInt16Type : IJceType<short>
{
    public short Read(JceInputStream input, int tag, bool require) => input.ReadInt16(tag, require, 0);

    public void Write(JceOutputStream output, int tag, short value) => output.WriteInt16(tag, value);
}

public sealed class JceInt32Type : IJceType<int>
{
    public int Read(JceInputStream input, int tag, bool require) => input.ReadInt32(tag, require, 0);

    public void Write(JceOutputStream output, int tag, int value) => output.WriteInt32(tag, value);
}

public sealed class JceInt64Type : IJceType<long>
{
    public long Read(JceInputStream input, int tag, bool require) => input.ReadInt64(tag, require, 0);

    public void Write(JceOutputStream output, int tag, long value) => output.WriteInt64(tag, value);
}

public sealed class JceBooleanType : IJceType<bool>
{
    public bool Read(JceInputStream input, int tag, bool require) => input.ReadBoolean(tag, require, false);

    public void Write(JceOutputStream output, int tag, bool value) => output.WriteBoolean(tag, value);
}

public sealed class JceStringType : IJceType<string>
{
    public string Read(JceInputStream input, int tag, bool require) => input.ReadString(tag, require, string.Empty);

    public void Write(JceOutputStream output, int tag, string value) => output.WriteString(tag, value);
}

public sealed class JceBytesType : IJceType<byte[]>
{
    public byte[] Read(JceInputStream input, int tag, bool require) => input.ReadBytes(tag, require, Array.Empty<byte>());

    public void Write(JceOutputStream output, int tag, byte[] value) => output.WriteBytes(tag, value);
}

public sealed class JceStructType<T> : IJceType<T> where T : class, IJceSerializable, new()
{
    public T Read(JceInputStream input, int tag, bool require) =>
        input.ReadStruct(tag, require, new T()) ?? new T();

    public void Write(JceOutputStream output, int tag, T value) => output.WriteStruct(tag, value);
}

public static class JceTypes
{
    public static readonly JceInt16Type Int16 = new();
    public static readonly JceInt32Type Int32 = new();
    public static readonly JceInt64Type Int64 = new();
    public static readonly JceBooleanType Boolean = new();
    public static readonly JceStringType String = new();
    public static readonly JceBytesType Bytes = new();

    public static JceStructType<T> Struct<T>() where T : class, IJceSerializable, new() => new();
}

public sealed class JceVector<T>
{
    public JceVector(IJceType<T> proto)
    {
        Proto = proto;
    }

    public IJceType<T> Proto { get; }

    public List<T> Value { get; } = new();

    public int Count => Value.Count;

    public void ReadFrom(JceInputStream input, int tag, bool require = false) =>
        input.ReadVector(tag, require, this);

    public void WriteTo(JceOutputStream output, int tag) => output.WriteVector(tag, this);
}

public sealed class JceMap<K, V> where K : notnull
{
    public JceMap(IJceType<K> keyType, IJceType<V> valueType)
    {
        KeyType = keyType;
        ValueType = valueType;
    }

    public IJceType<K> KeyType { get; }

    public IJceType<V> ValueType { get; }

    public Dictionary<K, V> Value { get; } = new();

    public int Count => Value.Count;

    public V? Get(K key) => Value.TryGetValue(key, out var value) ? value : default;

    public void Put(K key, V value) => Value[key] = value;

    public bool HasKey(K key) => Value.ContainsKey(key);

    public void Clear() => Value.Clear();

    public void ReadFrom(JceInputStream input, int tag, bool require = false) =>
        input.ReadMap(tag, require, this);

    public void WriteTo(JceOutputStream output, int tag) => output.WriteMap(tag, this);
}
