using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class WsRegisterGroupReq : IJceSerializable
{
    public JceVector<string> VGroupId { get; } = new(JceTypes.String);

    public string SToken { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        VGroupId.WriteTo(output, 0);
        output.WriteString(1, SToken);
    }

    public void ReadFrom(JceInputStream input)
    {
        input.ReadVector(0, false, VGroupId);
        SToken = input.ReadString(1, false, SToken);
    }
}

public sealed class WebSocketCommand : IJceSerializable
{
    public int ICmdType { get; set; }

    public byte[] VData { get; set; } = Array.Empty<byte>();

    public long LRequestId { get; set; }

    public string TraceId { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, ICmdType);
        output.WriteBytes(1, VData);
        output.WriteInt64(2, LRequestId);
        output.WriteString(3, TraceId);
    }

    public void ReadFrom(JceInputStream input)
    {
        ICmdType = input.ReadInt32(0, false, ICmdType);
        VData = input.ReadBytes(1, false, VData);
        LRequestId = input.ReadInt64(2, false, LRequestId);
        TraceId = input.ReadString(3, false, TraceId);
    }
}

public sealed class WSPushMessage : IJceSerializable
{
    public int EPushType { get; set; }

    public long IUri { get; set; }

    public byte[] SMsg { get; set; } = Array.Empty<byte>();

    public int IProtocolType { get; set; }

    public string SGroupId { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, EPushType);
        output.WriteInt64(1, IUri);
        output.WriteBytes(2, SMsg);
        output.WriteInt32(3, IProtocolType);
        output.WriteString(4, SGroupId);
    }

    public void ReadFrom(JceInputStream input)
    {
        EPushType = input.ReadInt32(0, false, EPushType);
        IUri = input.ReadInt64(1, false, IUri);
        SMsg = input.ReadBytes(2, false, SMsg);
        IProtocolType = input.ReadInt32(3, false, IProtocolType);
        SGroupId = input.ReadString(4, false, SGroupId);
    }
}

public sealed class WSPushMessageV2 : IJceSerializable
{
    public string SGroupId { get; set; } = string.Empty;

    public JceVector<WSPushMessageV2Item> VItems { get; } = new(JceTypes.Struct<WSPushMessageV2Item>());

    public void WriteTo(JceOutputStream output)
    {
        output.WriteString(0, SGroupId);
        output.WriteVector(1, VItems);
    }

    public void ReadFrom(JceInputStream input)
    {
        SGroupId = input.ReadString(0, false, SGroupId);
        input.ReadVector(1, false, VItems);
    }
}

public sealed class WSPushMessageV2Item : IJceSerializable
{
    public long IUri { get; set; }

    public byte[] SMsg { get; set; } = Array.Empty<byte>();

    public long LMsgId { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, IUri);
        output.WriteBytes(1, SMsg);
        output.WriteInt64(2, LMsgId);
    }

    public void ReadFrom(JceInputStream input)
    {
        IUri = input.ReadInt64(0, false, IUri);
        SMsg = input.ReadBytes(1, false, SMsg);
        LMsgId = input.ReadInt64(2, false, LMsgId);
    }
}

public sealed class UserId : IJceSerializable
{
    public long LUid { get; set; }

    public string SGuid { get; set; } = string.Empty;

    public string SToken { get; set; } = string.Empty;

    public string SHuYaUA { get; set; } = string.Empty;

    public string SCookie { get; set; } = string.Empty;

    public int ITokenType { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteString(1, SGuid);
        output.WriteString(2, SToken);
        output.WriteString(3, SHuYaUA);
        output.WriteString(4, SCookie);
        output.WriteInt32(5, ITokenType);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        SGuid = input.ReadString(1, false, SGuid);
        SToken = input.ReadString(2, false, SToken);
        SHuYaUA = input.ReadString(3, false, SHuYaUA);
        SCookie = input.ReadString(4, false, SCookie);
        ITokenType = input.ReadInt32(5, false, ITokenType);
    }
}

public sealed class GetPropsListReq : IJceSerializable
{
    public UserId TUserId { get; set; } = new();

    public string SMd5 { get; set; } = string.Empty;

    public int ITemplateType { get; set; } = (int)EClientTemplateType.TPL_PC;

    public string SVersion { get; set; } = string.Empty;

    public int IAppId { get; set; }

    public long LPresenterUid { get; set; }

    public long LSid { get; set; }

    public long LSubSid { get; set; }

    public int IGameId { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(1, TUserId);
        output.WriteString(2, SMd5);
        output.WriteInt32(3, ITemplateType);
        output.WriteString(4, SVersion);
        output.WriteInt32(5, IAppId);
        output.WriteInt64(6, LPresenterUid);
        output.WriteInt64(7, LSid);
        output.WriteInt64(8, LSubSid);
        output.WriteInt32(9, IGameId);
    }

    public void ReadFrom(JceInputStream input)
    {
        TUserId = input.ReadStruct(1, false, TUserId) ?? new UserId();
        SMd5 = input.ReadString(2, false, SMd5);
        ITemplateType = input.ReadInt32(3, false, ITemplateType);
        SVersion = input.ReadString(4, false, SVersion);
        IAppId = input.ReadInt32(5, false, IAppId);
        LPresenterUid = input.ReadInt64(6, false, LPresenterUid);
        LSid = input.ReadInt64(7, false, LSid);
        LSubSid = input.ReadInt64(8, false, LSubSid);
        IGameId = input.ReadInt32(9, false, IGameId);
    }
}

public sealed class UserHeartBeatReq : IJceSerializable
{
    public UserId TId { get; set; } = new();

    public long LTid { get; set; }

    public long LSid { get; set; }

    public long LPid { get; set; }

    public bool BWatchVideo { get; set; }

    public int ELineType { get; set; } = (int)EStreamLineType.STREAM_LINE_OLD_YY;

    public int IFps { get; set; }

    public int IAttendee { get; set; }

    public int IBandwidth { get; set; }

    public int ILastHeartElapseTime { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TId);
        output.WriteInt64(1, LTid);
        output.WriteInt64(2, LSid);
        output.WriteInt64(4, LPid);
        output.WriteBoolean(5, BWatchVideo);
        output.WriteInt32(6, ELineType);
        output.WriteInt32(7, IFps);
        output.WriteInt32(8, IAttendee);
        output.WriteInt32(9, IBandwidth);
        output.WriteInt32(10, ILastHeartElapseTime);
    }

    public void ReadFrom(JceInputStream input)
    {
        TId = input.ReadStruct(0, false, TId) ?? new UserId();
        LTid = input.ReadInt64(1, false, LTid);
        LSid = input.ReadInt64(2, false, LSid);
        LPid = input.ReadInt64(4, false, LPid);
        BWatchVideo = input.ReadBoolean(5, false, BWatchVideo);
        ELineType = input.ReadInt32(6, false, ELineType);
        IFps = input.ReadInt32(7, false, IFps);
        IAttendee = input.ReadInt32(8, false, IAttendee);
        IBandwidth = input.ReadInt32(9, false, IBandwidth);
        ILastHeartElapseTime = input.ReadInt32(10, false, ILastHeartElapseTime);
    }
}

public sealed class UserHeartBeatRsp : IJceSerializable
{
    public int IRet { get; set; }

    public void WriteTo(JceOutputStream output) => output.WriteInt32(0, IRet);

    public void ReadFrom(JceInputStream input) => IRet = input.ReadInt32(0, false, IRet);
}

public sealed class UserEventReq : IJceSerializable
{
    public UserId TId { get; set; } = new();

    public long LTid { get; set; }

    public long LSid { get; set; }

    public int EOp { get; set; }

    public string SChan { get; set; } = string.Empty;

    public int ESource { get; set; }

    public long LPid { get; set; }

    public bool BWatchVideo { get; set; }

    public bool BAnonymous { get; set; }

    public int ETemplateType { get; set; }

    public string STraceSource { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TId);
        output.WriteInt64(1, LTid);
        output.WriteInt64(2, LSid);
        output.WriteInt32(4, EOp);
        output.WriteString(5, SChan);
        output.WriteInt32(6, ESource);
        output.WriteInt64(7, LPid);
        output.WriteBoolean(8, BWatchVideo);
        output.WriteBoolean(9, BAnonymous);
        output.WriteInt32(10, ETemplateType);
        output.WriteString(11, STraceSource);
    }

    public void ReadFrom(JceInputStream input)
    {
        TId = input.ReadStruct(0, false, TId) ?? new UserId();
        LTid = input.ReadInt64(1, false, LTid);
        LSid = input.ReadInt64(2, false, LSid);
        EOp = input.ReadInt32(4, false, EOp);
        SChan = input.ReadString(5, false, SChan);
        ESource = input.ReadInt32(6, false, ESource);
        LPid = input.ReadInt64(7, false, LPid);
        BWatchVideo = input.ReadBoolean(8, false, BWatchVideo);
        BAnonymous = input.ReadBoolean(9, false, BAnonymous);
        ETemplateType = input.ReadInt32(10, false, ETemplateType);
        STraceSource = input.ReadString(11, false, STraceSource);
    }
}

public sealed class UserEventRsp : IJceSerializable
{
    public long LTid { get; set; }

    public long LSid { get; set; }

    public int IUserHeartBeatInterval { get; set; } = 60;

    public int IPresentHeartBeatInterval { get; set; } = 60;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LTid);
        output.WriteInt64(1, LSid);
        output.WriteInt32(2, IUserHeartBeatInterval);
        output.WriteInt32(3, IPresentHeartBeatInterval);
    }

    public void ReadFrom(JceInputStream input)
    {
        LTid = input.ReadInt64(0, false, LTid);
        LSid = input.ReadInt64(1, false, LSid);
        IUserHeartBeatInterval = input.ReadInt32(2, false, IUserHeartBeatInterval);
        IPresentHeartBeatInterval = input.ReadInt32(3, false, IPresentHeartBeatInterval);
    }
}
