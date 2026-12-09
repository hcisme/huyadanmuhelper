using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class VipListReq : IJceSerializable
{
    public UserId TUserId { get; set; } = new();

    public long LTid { get; set; }

    public long LSid { get; set; }

    public int IStart { get; set; }

    public int ICount { get; set; }

    public long LPid { get; set; }

    public int IUidNum { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TUserId);
        output.WriteInt64(1, LTid);
        output.WriteInt64(2, LSid);
        output.WriteInt32(3, IStart);
        output.WriteInt32(4, ICount);
        output.WriteInt64(5, LPid);
        output.WriteInt32(6, IUidNum);
    }

    public void ReadFrom(JceInputStream input)
    {
        TUserId = input.ReadStruct(0, false, TUserId) ?? new UserId();
        LTid = input.ReadInt64(1, false, LTid);
        LSid = input.ReadInt64(2, false, LSid);
        IStart = input.ReadInt32(3, false, IStart);
        ICount = input.ReadInt32(4, false, ICount);
        LPid = input.ReadInt64(5, false, LPid);
        IUidNum = input.ReadInt32(6, false, IUidNum);
    }
}

public sealed class VipBarListRsp : IJceSerializable
{
    public int IStart { get; set; }

    public int ICount { get; set; }

    public int ITotal { get; set; }

    public JceVector<VipBarItem> VVipBarItem { get; } = new(JceTypes.Struct<VipBarItem>());

    public string SBadgeName { get; set; } = string.Empty;

    public int IChangedHighestRank { get; set; }

    public long LPid { get; set; }

    public string SVLogo { get; set; } = string.Empty;

    public JceVector<long> VVipBarUids { get; } = new(JceTypes.Int64);

    public int ITotalNum { get; set; }

    public string SAvatarUrl { get; set; } = string.Empty;

    public string SCardIamge { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(1, IStart);
        output.WriteInt32(2, ICount);
        output.WriteInt32(3, ITotal);
        VVipBarItem.WriteTo(output, 4);
        output.WriteString(5, SBadgeName);
        output.WriteInt32(6, IChangedHighestRank);
        output.WriteInt64(7, LPid);
        output.WriteString(8, SVLogo);
        VVipBarUids.WriteTo(output, 9);
        output.WriteInt32(10, ITotalNum);
        output.WriteString(11, SAvatarUrl);
        output.WriteString(12, SCardIamge);
    }

    public void ReadFrom(JceInputStream input)
    {
        IStart = input.ReadInt32(1, false, IStart);
        ICount = input.ReadInt32(2, false, ICount);
        ITotal = input.ReadInt32(3, false, ITotal);
        input.ReadVector(4, false, VVipBarItem);
        SBadgeName = input.ReadString(5, false, SBadgeName);
        IChangedHighestRank = input.ReadInt32(6, false, IChangedHighestRank);
        LPid = input.ReadInt64(7, false, LPid);
        SVLogo = input.ReadString(8, false, SVLogo);
        input.ReadVector(9, false, VVipBarUids);
        ITotalNum = input.ReadInt32(10, false, ITotalNum);
        SAvatarUrl = input.ReadString(11, false, SAvatarUrl);
        SCardIamge = input.ReadString(12, false, SCardIamge);
    }
}

public sealed class VipBarItem : IJceSerializable
{
    public long LUid { get; set; }

    public int ITypes { get; set; }

    public NobleInfo TNobleInfo { get; set; } = new();

    public GuardInfo TGuardInfo { get; set; } = new();

    public string SNickName { get; set; } = string.Empty;

    public int ISuperPupleLevel { get; set; }

    public int IPotentialTypes { get; set; }

    public string SLogo { get; set; } = string.Empty;

    public long LExpiredTS { get; set; }

    public int IUserLevel { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteInt32(1, ITypes);
        output.WriteStruct(2, TNobleInfo);
        output.WriteStruct(3, TGuardInfo);
        output.WriteString(5, SNickName);
        output.WriteInt32(6, ISuperPupleLevel);
        output.WriteInt32(7, IPotentialTypes);
        output.WriteString(8, SLogo);
        output.WriteInt64(9, LExpiredTS);
        output.WriteInt32(10, IUserLevel);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        ITypes = input.ReadInt32(1, false, ITypes);
        TNobleInfo = input.ReadStruct(2, false, TNobleInfo) ?? new NobleInfo();
        TGuardInfo = input.ReadStruct(3, false, TGuardInfo) ?? new GuardInfo();
        SNickName = input.ReadString(5, false, SNickName);
        ISuperPupleLevel = input.ReadInt32(6, false, ISuperPupleLevel);
        IPotentialTypes = input.ReadInt32(7, false, IPotentialTypes);
        SLogo = input.ReadString(8, false, SLogo);
        LExpiredTS = input.ReadInt64(9, false, LExpiredTS);
        IUserLevel = input.ReadInt32(10, false, IUserLevel);
    }
}

public sealed class VipBarListStatInfo : IJceSerializable
{
    public long LPid { get; set; }

    public int ITotal { get; set; }

    public int ITotalNum { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LPid);
        output.WriteInt32(1, ITotal);
        output.WriteInt32(2, ITotalNum);
    }

    public void ReadFrom(JceInputStream input)
    {
        LPid = input.ReadInt64(0, false, LPid);
        ITotal = input.ReadInt32(1, false, ITotal);
        ITotalNum = input.ReadInt32(2, false, ITotalNum);
    }
}
