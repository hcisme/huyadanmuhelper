using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Taf;

public sealed class Wup
{
    public short IVersion { get; set; } = 3;

    public byte CPacketType { get; set; }

    public int IMessageType { get; set; }

    public int IRequestId { get; set; }

    public string SServantName { get; set; } = string.Empty;

    public string SFuncName { get; set; } = string.Empty;

    public byte[] SBuffer { get; set; } = Array.Empty<byte>();

    public int ITimeout { get; set; }

    public JceMap<string, string> Context { get; } = new(JceTypes.String, JceTypes.String);

    public JceMap<string, string> Status { get; } = new(JceTypes.String, JceTypes.String);

    public JceMap<string, byte[]> NewData { get; } = new(JceTypes.String, JceTypes.Bytes);

    public bool HasKey(string name) => NewData.Value.ContainsKey(name);

    public void SetServant(string value) => SServantName = value;

    public void SetFunc(string value) => SFuncName = value;

    public void SetRequestId(int value) => IRequestId = value != 0 ? value : IRequestId + 1;

    public void SetTimeOut(int value) => ITimeout = value;

    public void WriteStruct(string name, IJceSerializable value)
    {
        var output = new JceOutputStream();
        output.WriteStruct(0, value);
        NewData.Put(name, output.ToArray());
    }

    public T ReadStruct<T>(string name) where T : class, IJceSerializable, new()
    {
        if (!NewData.Value.TryGetValue(name, out var data))
        {
            throw new JceException($"UniAttribute not found key:{name}");
        }

        var input = new JceInputStream(data);
        return input.ReadStruct(0, true, new T()) ?? new T();
    }

    public IJceSerializable ReadStruct(string name, IJceSerializable value)
    {
        if (!NewData.Value.TryGetValue(name, out var data))
        {
            throw new JceException($"UniAttribute not found key:{name}");
        }

        var input = new JceInputStream(data);
        return input.ReadStruct(0, true, value);
    }

    public byte[] Encode()
    {
        var output = new JceOutputStream();
        output.WriteMap(0, NewData);
        SBuffer = output.ToArray();

        var packet = WritePacket();
        var result = new JceOutputStream();
        result.WriteRawInt32(4 + packet.Length);
        result.WriteRawBytes(packet);
        return result.ToArray();
    }

    public static Wup Decode(byte[] buffer)
    {
        var input = new JceInputStream(buffer);
        var length = input.ReadRawInt32();
        if (length < 4)
        {
            throw new JceException("packet length too short");
        }

        var wup = new Wup();
        wup.ReadPacket(input);

        input = new JceInputStream(wup.SBuffer);
        input.ReadMap(0, true, wup.NewData);
        return wup;
    }

    private byte[] WritePacket()
    {
        var output = new JceOutputStream();
        output.WriteInt16(1, IVersion);
        output.WriteInt8(2, (sbyte)CPacketType);
        output.WriteInt32(3, IMessageType);
        output.WriteInt32(4, IRequestId);
        output.WriteString(5, SServantName);
        output.WriteString(6, SFuncName);
        output.WriteBytes(7, SBuffer);
        output.WriteInt32(8, ITimeout);
        output.WriteMap(9, Context);
        output.WriteMap(10, Status);
        return output.ToArray();
    }

    private void ReadPacket(JceInputStream input)
    {
        IVersion = input.ReadInt16(1, true, IVersion);
        CPacketType = (byte)input.ReadInt8(2, true, (sbyte)CPacketType);
        IMessageType = input.ReadInt32(3, true, IMessageType);
        IRequestId = input.ReadInt32(4, true, IRequestId);
        SServantName = input.ReadString(5, true, SServantName);
        SFuncName = input.ReadString(6, true, SFuncName);
        SBuffer = input.ReadBytes(7, true, SBuffer);
        ITimeout = input.ReadInt32(8, true, ITimeout);
        input.ReadMap(9, true, Context);
        input.ReadMap(10, true, Status);
    }
}
