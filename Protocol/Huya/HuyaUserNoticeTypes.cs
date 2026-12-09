using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class NobleLevelInfo : IJceSerializable
{
    public int INobleLevel { get; set; }

    public int IAttrType { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, INobleLevel);
        output.WriteInt32(1, IAttrType);
    }

    public void ReadFrom(JceInputStream input)
    {
        INobleLevel = input.ReadInt32(0, false, INobleLevel);
        IAttrType = input.ReadInt32(1, false, IAttrType);
    }
}

public sealed class NobleBase : IJceSerializable
{
    public long LUid { get; set; }

    public string SNickName { get; set; } = string.Empty;

    public int ILevel { get; set; }

    public string SName { get; set; } = string.Empty;

    public int IPet { get; set; }

    public long LPid { get; set; }

    public int ILeftDay { get; set; }

    public string SLogoUrl { get; set; } = string.Empty;

    public NobleLevelInfo TLevel { get; set; } = new();

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteString(1, SNickName);
        output.WriteInt32(2, ILevel);
        output.WriteString(3, SName);
        output.WriteInt32(4, IPet);
        output.WriteInt64(5, LPid);
        output.WriteInt32(10, ILeftDay);
        output.WriteString(18, SLogoUrl);
        output.WriteStruct(22, TLevel);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        SNickName = input.ReadString(1, false, SNickName);
        ILevel = input.ReadInt32(2, false, ILevel);
        SName = input.ReadString(3, false, SName);
        IPet = input.ReadInt32(4, false, IPet);
        LPid = input.ReadInt64(5, false, LPid);
        ILeftDay = input.ReadInt32(10, false, ILeftDay);
        SLogoUrl = input.ReadString(18, false, SLogoUrl);
        TLevel = input.ReadStruct(22, false, TLevel) ?? new NobleLevelInfo();
    }
}

public sealed class NobleNotice : IJceSerializable
{
    public NobleBase TNobleInfo { get; set; } = new();

    public int IHideJump { get; set; }

    public int IHideName { get; set; }

    public string SBubble { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TNobleInfo);
        output.WriteInt32(1, IHideJump);
        output.WriteInt32(2, IHideName);
        output.WriteString(3, SBubble);
    }

    public void ReadFrom(JceInputStream input)
    {
        TNobleInfo = input.ReadStruct(0, false, TNobleInfo) ?? new NobleBase();
        IHideJump = input.ReadInt32(1, false, IHideJump);
        IHideName = input.ReadInt32(2, false, IHideName);
        SBubble = input.ReadString(3, false, SBubble);
    }
}

public sealed class NobleEnterNotice : IJceSerializable
{
    public NobleBase TNobleInfo { get; set; } = new();

    public void WriteTo(JceOutputStream output) => output.WriteStruct(0, TNobleInfo);

    public void ReadFrom(JceInputStream input)
    {
        TNobleInfo = input.ReadStruct(0, false, TNobleInfo) ?? new NobleBase();
    }
}

public sealed class NobleLevelNotice : IJceSerializable
{
    public NobleBase TNobleInfo { get; set; } = new();

    public int IAttrType { get; set; }

    public string SBubble { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TNobleInfo);
        output.WriteInt32(1, IAttrType);
        output.WriteString(2, SBubble);
    }

    public void ReadFrom(JceInputStream input)
    {
        TNobleInfo = input.ReadStruct(0, false, TNobleInfo) ?? new NobleBase();
        IAttrType = input.ReadInt32(1, false, IAttrType);
        SBubble = input.ReadString(2, false, SBubble);
    }
}

public sealed class GuardianPresenterInfoNotice : IJceSerializable
{
    public long LUid { get; set; }

    public string SNick { get; set; } = string.Empty;

    public int ILevel { get; set; }

    public long LGuardianUid { get; set; }

    public string SGuardianNick { get; set; } = string.Empty;

    public int ENoticeType { get; set; }

    public int IOpenDays { get; set; }

    public int ILastLevel { get; set; }

    public int INobleLevel { get; set; }

    public string SGuardianLogo { get; set; } = string.Empty;

    public int IGameId { get; set; }

    public int IGuardType { get; set; }

    public string SAnchorLogo { get; set; } = string.Empty;

    public long LCommemorateDay { get; set; }

    public long LEndTime { get; set; }

    public int IAccompanyDay { get; set; }

    public string SGuardName { get; set; } = string.Empty;

    public int IOpType { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteString(1, SNick);
        output.WriteInt32(2, ILevel);
        output.WriteInt64(3, LGuardianUid);
        output.WriteString(4, SGuardianNick);
        output.WriteInt32(5, ENoticeType);
        output.WriteInt32(6, IOpenDays);
        output.WriteInt32(7, ILastLevel);
        output.WriteInt32(8, INobleLevel);
        output.WriteString(9, SGuardianLogo);
        output.WriteInt32(10, IGameId);
        output.WriteInt32(11, IGuardType);
        output.WriteString(12, SAnchorLogo);
        output.WriteInt64(13, LCommemorateDay);
        output.WriteInt64(14, LEndTime);
        output.WriteInt32(15, IAccompanyDay);
        output.WriteString(16, SGuardName);
        output.WriteInt32(17, IOpType);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        SNick = input.ReadString(1, false, SNick);
        ILevel = input.ReadInt32(2, false, ILevel);
        LGuardianUid = input.ReadInt64(3, false, LGuardianUid);
        SGuardianNick = input.ReadString(4, false, SGuardianNick);
        ENoticeType = input.ReadInt32(5, false, ENoticeType);
        IOpenDays = input.ReadInt32(6, false, IOpenDays);
        ILastLevel = input.ReadInt32(7, false, ILastLevel);
        INobleLevel = input.ReadInt32(8, false, INobleLevel);
        SGuardianLogo = input.ReadString(9, false, SGuardianLogo);
        IGameId = input.ReadInt32(10, false, IGameId);
        IGuardType = input.ReadInt32(11, false, IGuardType);
        SAnchorLogo = input.ReadString(12, false, SAnchorLogo);
        LCommemorateDay = input.ReadInt64(13, false, LCommemorateDay);
        LEndTime = input.ReadInt64(14, false, LEndTime);
        IAccompanyDay = input.ReadInt32(15, false, IAccompanyDay);
        SGuardName = input.ReadString(16, false, SGuardName);
        IOpType = input.ReadInt32(17, false, IOpType);
    }
}
