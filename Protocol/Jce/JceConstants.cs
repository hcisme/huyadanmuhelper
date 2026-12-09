namespace DanmuHelper.Protocol.Jce;

public static class JceConstants
{
    public const int Int8 = 0;
    public const int Int16 = 1;
    public const int Int32 = 2;
    public const int Int64 = 3;
    public const int Float = 4;
    public const int Double = 5;
    public const int String1 = 6;
    public const int String4 = 7;
    public const int Map = 8;
    public const int List = 9;
    public const int StructBegin = 10;
    public const int StructEnd = 11;
    public const int Zero = 12;
    public const int SimpleList = 13;
}

public readonly record struct JceHead(int Tag, int Type, int Size);

public sealed class JceException : Exception
{
    public JceException(string message) : base(message)
    {
    }
}

public interface IJceSerializable
{
    void WriteTo(JceOutputStream output);

    void ReadFrom(JceInputStream input);
}

public interface IJceType<T>
{
    T Read(JceInputStream input, int tag, bool require);

    void Write(JceOutputStream output, int tag, T value);
}
