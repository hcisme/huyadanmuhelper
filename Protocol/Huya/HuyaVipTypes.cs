using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class NobleInfo : IJceSerializable
{
    public long LUid { get; set; }

    public long LPid { get; set; }

    public long LValidDate { get; set; }

    public string SNobleName { get; set; } = string.Empty;

    public int INobleLevel { get; set; }

    public int INoblePet { get; set; }

    public int INobleStatus { get; set; }

    public int INobleType { get; set; }

    public int IRemainDays { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteInt64(1, LPid);
        output.WriteInt64(2, LValidDate);
        output.WriteString(3, SNobleName);
        output.WriteInt32(4, INobleLevel);
        output.WriteInt32(5, INoblePet);
        output.WriteInt32(6, INobleStatus);
        output.WriteInt32(7, INobleType);
        output.WriteInt32(8, IRemainDays);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        LPid = input.ReadInt64(1, false, LPid);
        LValidDate = input.ReadInt64(2, false, LValidDate);
        SNobleName = input.ReadString(3, false, SNobleName);
        INobleLevel = input.ReadInt32(4, false, INobleLevel);
        INoblePet = input.ReadInt32(5, false, INoblePet);
        INobleStatus = input.ReadInt32(6, false, INobleStatus);
        INobleType = input.ReadInt32(7, false, INobleType);
        IRemainDays = input.ReadInt32(8, false, IRemainDays);
    }
}

public sealed class GuardInfo : IJceSerializable
{
    public long LUid { get; set; }

    public long LPid { get; set; }

    public int IGuardLevel { get; set; }

    public long LEndTime { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteInt64(1, LPid);
        output.WriteInt32(2, IGuardLevel);
        output.WriteInt64(3, LEndTime);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        LPid = input.ReadInt64(1, false, LPid);
        IGuardLevel = input.ReadInt32(2, false, IGuardLevel);
        LEndTime = input.ReadInt64(3, false, LEndTime);
    }
}

public sealed class WeekRankInfo : IJceSerializable
{
    public long LUid { get; set; }

    public int IRank { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteInt32(1, IRank);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        IRank = input.ReadInt32(1, false, IRank);
    }
}

public sealed class ChannelPair : IJceSerializable
{
    public long LTid { get; set; }

    public long LSid { get; set; }

    public long LPid { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LTid);
        output.WriteInt64(1, LSid);
        output.WriteInt64(2, LPid);
    }

    public void ReadFrom(JceInputStream input)
    {
        LTid = input.ReadInt64(0, false, LTid);
        LSid = input.ReadInt64(1, false, LSid);
        LPid = input.ReadInt64(2, false, LPid);
    }
}

public sealed class DecorationInfoRsp : IJceSerializable
{
    public JceVector<DecorationInfo> VDecorationPrefix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public JceVector<DecorationInfo> VDecorationSuffix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public ContentFormat TFormat { get; set; } = new();

    public BulletFormat TBulletFormat { get; set; } = new();

    public JceVector<ChannelPair> VForwardChannels { get; } = new(JceTypes.Struct<ChannelPair>());

    public int IModifyMask { get; set; }

    public JceVector<DecorationInfo> VBulletPrefix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public SenderInfo TUserInfo { get; set; } = new();

    public JceVector<DecorationInfo> VBulletSuffix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public void WriteTo(JceOutputStream output)
    {
        VDecorationPrefix.WriteTo(output, 0);
        VDecorationSuffix.WriteTo(output, 1);
        output.WriteStruct(2, TFormat);
        output.WriteStruct(3, TBulletFormat);
        VForwardChannels.WriteTo(output, 4);
        output.WriteInt32(5, IModifyMask);
        VBulletPrefix.WriteTo(output, 6);
        output.WriteStruct(7, TUserInfo);
        VBulletSuffix.WriteTo(output, 8);
    }

    public void ReadFrom(JceInputStream input)
    {
        input.ReadVector(0, false, VDecorationPrefix);
        input.ReadVector(1, false, VDecorationSuffix);
        TFormat = input.ReadStruct(2, false, TFormat) ?? new ContentFormat();
        TBulletFormat = input.ReadStruct(3, false, TBulletFormat) ?? new BulletFormat();
        input.ReadVector(4, false, VForwardChannels);
        IModifyMask = input.ReadInt32(5, false, IModifyMask);
        input.ReadVector(6, false, VBulletPrefix);
        TUserInfo = input.ReadStruct(7, false, TUserInfo) ?? new SenderInfo();
        input.ReadVector(8, false, VBulletSuffix);
    }
}

public sealed class VipEnterBanner : IJceSerializable
{
    public long LUid { get; set; }

    public string SNickName { get; set; } = string.Empty;

    public long LPid { get; set; }

    public NobleInfo TNobleInfo { get; set; } = new();

    public GuardInfo TGuardInfo { get; set; } = new();

    public WeekRankInfo TWeekRankInfo { get; set; } = new();

    public string SLogoUrl { get; set; } = string.Empty;

    public bool BFromNearby { get; set; }

    public string SLocation { get; set; } = string.Empty;

    public DecorationInfoRsp TDecorationInfo { get; set; } = new();

    public WeekRankInfo TWeekHeartStirRankInfo { get; set; } = new();

    public WeekRankInfo TWeekHeartBlockRankInfo { get; set; } = new();

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteString(1, SNickName);
        output.WriteInt64(2, LPid);
        output.WriteStruct(3, TNobleInfo);
        output.WriteStruct(4, TGuardInfo);
        output.WriteStruct(5, TWeekRankInfo);
        output.WriteString(6, SLogoUrl);
        output.WriteBoolean(7, BFromNearby);
        output.WriteString(8, SLocation);
        output.WriteStruct(9, TDecorationInfo);
        output.WriteStruct(10, TWeekHeartStirRankInfo);
        output.WriteStruct(11, TWeekHeartBlockRankInfo);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        SNickName = input.ReadString(1, false, SNickName);
        LPid = input.ReadInt64(2, false, LPid);
        TNobleInfo = input.ReadStruct(3, false, TNobleInfo) ?? new NobleInfo();
        TGuardInfo = input.ReadStruct(4, false, TGuardInfo) ?? new GuardInfo();
        TWeekRankInfo = input.ReadStruct(5, false, TWeekRankInfo) ?? new WeekRankInfo();
        SLogoUrl = input.ReadString(6, false, SLogoUrl);
        BFromNearby = input.ReadBoolean(7, false, BFromNearby);
        SLocation = input.ReadString(8, false, SLocation);
        TDecorationInfo = input.ReadStruct(9, false, TDecorationInfo) ?? new DecorationInfoRsp();
        TWeekHeartStirRankInfo = input.ReadStruct(10, false, TWeekHeartStirRankInfo) ?? new WeekRankInfo();
        TWeekHeartBlockRankInfo = input.ReadStruct(11, false, TWeekHeartBlockRankInfo) ?? new WeekRankInfo();
    }
}
