using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class SenderInfo : IJceSerializable
{
    public long LUid { get; set; }

    public long LImid { get; set; }

    public string SNickName { get; set; } = string.Empty;

    public int IGender { get; set; }

    public string SAvatarUrl { get; set; } = string.Empty;

    public int INobleLevel { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteInt64(1, LImid);
        output.WriteString(2, SNickName);
        output.WriteInt32(3, IGender);
        output.WriteString(4, SAvatarUrl);
        output.WriteInt32(5, INobleLevel);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        LImid = input.ReadInt64(1, false, LImid);
        SNickName = input.ReadString(2, false, SNickName);
        IGender = input.ReadInt32(3, false, IGender);
        SAvatarUrl = input.ReadString(4, false, SAvatarUrl);
        INobleLevel = input.ReadInt32(5, false, INobleLevel);
    }
}

public sealed class ContentFormat : IJceSerializable
{
    public int IFontColor { get; set; } = -1;

    public int IFontSize { get; set; } = 4;

    public int IPopupStyle { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IFontColor);
        output.WriteInt32(1, IFontSize);
        output.WriteInt32(2, IPopupStyle);
    }

    public void ReadFrom(JceInputStream input)
    {
        IFontColor = input.ReadInt32(0, false, IFontColor);
        IFontSize = input.ReadInt32(1, false, IFontSize);
        IPopupStyle = input.ReadInt32(2, false, IPopupStyle);
    }
}

public sealed class BulletBorderGroundFormat : IJceSerializable
{
    public int IEnableUse { get; set; }

    public int IBorderThickness { get; set; }

    public int IBorderColour { get; set; } = -1;

    public int IBorderDiaphaneity { get; set; } = 100;

    public int IGroundColour { get; set; } = -1;

    public int IGroundColourDiaphaneity { get; set; } = 100;

    public string SAvatarDecorationUrl { get; set; } = string.Empty;

    public int IFontColor { get; set; } = -1;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IEnableUse);
        output.WriteInt32(1, IBorderThickness);
        output.WriteInt32(2, IBorderColour);
        output.WriteInt32(3, IBorderDiaphaneity);
        output.WriteInt32(4, IGroundColour);
        output.WriteInt32(5, IGroundColourDiaphaneity);
        output.WriteString(6, SAvatarDecorationUrl);
        output.WriteInt32(7, IFontColor);
    }

    public void ReadFrom(JceInputStream input)
    {
        IEnableUse = input.ReadInt32(0, false, IEnableUse);
        IBorderThickness = input.ReadInt32(1, false, IBorderThickness);
        IBorderColour = input.ReadInt32(2, false, IBorderColour);
        IBorderDiaphaneity = input.ReadInt32(3, false, IBorderDiaphaneity);
        IGroundColour = input.ReadInt32(4, false, IGroundColour);
        IGroundColourDiaphaneity = input.ReadInt32(5, false, IGroundColourDiaphaneity);
        SAvatarDecorationUrl = input.ReadString(6, false, SAvatarDecorationUrl);
        IFontColor = input.ReadInt32(7, false, IFontColor);
    }
}

public sealed class BulletFormat : IJceSerializable
{
    public int IFontColor { get; set; } = -1;

    public int IFontSize { get; set; } = 4;

    public int ITextSpeed { get; set; }

    public int ITransitionType { get; set; } = 1;

    public int IPopupStyle { get; set; }

    public BulletBorderGroundFormat TBorderGroundFormat { get; set; } = new();

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IFontColor);
        output.WriteInt32(1, IFontSize);
        output.WriteInt32(2, ITextSpeed);
        output.WriteInt32(3, ITransitionType);
        output.WriteInt32(4, IPopupStyle);
        output.WriteStruct(5, TBorderGroundFormat);
    }

    public void ReadFrom(JceInputStream input)
    {
        IFontColor = input.ReadInt32(0, false, IFontColor);
        IFontSize = input.ReadInt32(1, false, IFontSize);
        ITextSpeed = input.ReadInt32(2, false, ITextSpeed);
        ITransitionType = input.ReadInt32(3, false, ITransitionType);
        IPopupStyle = input.ReadInt32(4, false, IPopupStyle);
        TBorderGroundFormat = input.ReadStruct(5, false, TBorderGroundFormat) ?? new BulletBorderGroundFormat();
    }
}

public sealed class DecorationInfo : IJceSerializable
{
    public int IAppId { get; set; }

    public int IViewType { get; set; }

    public byte[] VData { get; set; } = Array.Empty<byte>();

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IAppId);
        output.WriteInt32(1, IViewType);
        output.WriteBytes(2, VData);
    }

    public void ReadFrom(JceInputStream input)
    {
        IAppId = input.ReadInt32(0, false, IAppId);
        IViewType = input.ReadInt32(1, false, IViewType);
        VData = input.ReadBytes(2, false, VData);
    }
}

public sealed class UidNickName : IJceSerializable
{
    public long LUid { get; set; }

    public string SNickName { get; set; } = string.Empty;

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt64(0, LUid);
        output.WriteString(1, SNickName);
    }

    public void ReadFrom(JceInputStream input)
    {
        LUid = input.ReadInt64(0, false, LUid);
        SNickName = input.ReadString(1, false, SNickName);
    }
}

public sealed class MessageNotice : IJceSerializable
{
    public SenderInfo TUserInfo { get; set; } = new();

    public long LTid { get; set; }

    public long LSid { get; set; }

    public string SContent { get; set; } = string.Empty;

    public int IShowMode { get; set; }

    public ContentFormat TFormat { get; set; } = new();

    public BulletFormat TBulletFormat { get; set; } = new();

    public int ITermType { get; set; }

    public JceVector<DecorationInfo> VDecorationPrefix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public JceVector<DecorationInfo> VDecorationSuffix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public JceVector<UidNickName> VAtSomeone { get; } = new(JceTypes.Struct<UidNickName>());

    public long LPid { get; set; }

    public JceVector<DecorationInfo> VBulletPrefix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public string SIconUrl { get; set; } = string.Empty;

    public int IType { get; set; }

    public JceVector<DecorationInfo> VBulletSuffix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public void WriteTo(JceOutputStream output)
    {
        output.WriteStruct(0, TUserInfo);
        output.WriteInt64(1, LTid);
        output.WriteInt64(2, LSid);
        output.WriteString(3, SContent);
        output.WriteInt32(4, IShowMode);
        output.WriteStruct(5, TFormat);
        output.WriteStruct(6, TBulletFormat);
        output.WriteInt32(7, ITermType);
        VDecorationPrefix.WriteTo(output, 8);
        VDecorationSuffix.WriteTo(output, 9);
        VAtSomeone.WriteTo(output, 10);
        output.WriteInt64(11, LPid);
        VBulletPrefix.WriteTo(output, 12);
        output.WriteString(13, SIconUrl);
        output.WriteInt32(14, IType);
        VBulletSuffix.WriteTo(output, 15);
    }

    public void ReadFrom(JceInputStream input)
    {
        TUserInfo = input.ReadStruct(0, false, TUserInfo) ?? new SenderInfo();
        LTid = input.ReadInt64(1, false, LTid);
        LSid = input.ReadInt64(2, false, LSid);
        SContent = input.ReadString(3, false, SContent);
        IShowMode = input.ReadInt32(4, false, IShowMode);
        TFormat = input.ReadStruct(5, false, TFormat) ?? new ContentFormat();
        TBulletFormat = input.ReadStruct(6, false, TBulletFormat) ?? new BulletFormat();
        ITermType = input.ReadInt32(7, false, ITermType);
        input.ReadVector(8, false, VDecorationPrefix);
        input.ReadVector(9, false, VDecorationSuffix);
        input.ReadVector(10, false, VAtSomeone);
        LPid = input.ReadInt64(11, false, LPid);
        input.ReadVector(12, false, VBulletPrefix);
        SIconUrl = input.ReadString(13, false, SIconUrl);
        IType = input.ReadInt32(14, false, IType);
        input.ReadVector(15, false, VBulletSuffix);
    }
}

public interface IHuyaGiftPacket
{
    int IItemType { get; }

    int IItemCount { get; }

    long LSenderUid { get; }

    string SSenderNick { get; }
}

public sealed class UserIdentityInfo : IJceSerializable
{
    public JceVector<DecorationInfo> VDecorationPrefix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public JceVector<DecorationInfo> VDecorationSuffix { get; } = new(JceTypes.Struct<DecorationInfo>());

    public void WriteTo(JceOutputStream output)
    {
        VDecorationPrefix.WriteTo(output, 0);
        VDecorationSuffix.WriteTo(output, 1);
    }

    public void ReadFrom(JceInputStream input)
    {
        input.ReadVector(0, false, VDecorationPrefix);
        input.ReadVector(1, false, VDecorationSuffix);
    }
}

public sealed class StreamerNode : IJceSerializable
{
    public short IGiftLevel { get; set; }

    public short IStreamerLevel { get; set; }

    public short IMaterialType { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt16(0, IGiftLevel);
        output.WriteInt16(1, IStreamerLevel);
        output.WriteInt16(2, IMaterialType);
    }

    public void ReadFrom(JceInputStream input)
    {
        IGiftLevel = input.ReadInt16(0, false, IGiftLevel);
        IStreamerLevel = input.ReadInt16(1, false, IStreamerLevel);
        IMaterialType = input.ReadInt16(2, false, IMaterialType);
    }
}

public sealed class SendItemSubBroadcastPacket : IJceSerializable, IHuyaGiftPacket
{
    public int IItemType { get; set; }

    public string StrPayId { get; set; } = string.Empty;

    public int IItemCount { get; set; }

    public long LPresenterUid { get; set; }

    public long LSenderUid { get; set; }

    public string SPresenterNick { get; set; } = string.Empty;

    public string SSenderNick { get; set; } = string.Empty;

    public string SSendContent { get; set; } = string.Empty;

    public int IItemCountByGroup { get; set; }

    public int IItemGroup { get; set; }

    public int ISuperPupleLevel { get; set; }

    public int IComboScore { get; set; }

    public int IDisplayInfo { get; set; }

    public int IEffectType { get; set; }

    public string ISenderIcon { get; set; } = string.Empty;

    public string IPresenterIcon { get; set; } = string.Empty;

    public int ITemplateType { get; set; }

    public string SExpand { get; set; } = string.Empty;

    public bool BBusi { get; set; }

    public int IColorEffectType { get; set; }

    public string SPropsName { get; set; } = string.Empty;

    public short IAccpet { get; set; }

    public short IEventType { get; set; }

    public UserIdentityInfo UserInfo { get; set; } = new();

    public long LRoomId { get; set; }

    public long LHomeOwnerUid { get; set; }

    public StreamerNode StreamerInfo { get; set; } = new();

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IItemType);
        output.WriteString(1, StrPayId);
        output.WriteInt32(2, IItemCount);
        output.WriteInt64(3, LPresenterUid);
        output.WriteInt64(4, LSenderUid);
        output.WriteString(5, SPresenterNick);
        output.WriteString(6, SSenderNick);
        output.WriteString(7, SSendContent);
        output.WriteInt32(8, IItemCountByGroup);
        output.WriteInt32(9, IItemGroup);
        output.WriteInt32(10, ISuperPupleLevel);
        output.WriteInt32(11, IComboScore);
        output.WriteInt32(12, IDisplayInfo);
        output.WriteInt32(13, IEffectType);
        output.WriteString(14, ISenderIcon);
        output.WriteString(15, IPresenterIcon);
        output.WriteInt32(16, ITemplateType);
        output.WriteString(17, SExpand);
        output.WriteBoolean(18, BBusi);
        output.WriteInt32(19, IColorEffectType);
        output.WriteString(20, SPropsName);
        output.WriteInt16(21, IAccpet);
        output.WriteInt16(22, IEventType);
        output.WriteStruct(23, UserInfo);
        output.WriteInt64(24, LRoomId);
        output.WriteInt64(25, LHomeOwnerUid);
        output.WriteStruct(26, StreamerInfo);
    }

    public void ReadFrom(JceInputStream input)
    {
        IItemType = input.ReadInt32(0, false, IItemType);
        StrPayId = input.ReadString(1, false, StrPayId);
        IItemCount = input.ReadInt32(2, false, IItemCount);
        LPresenterUid = input.ReadInt64(3, false, LPresenterUid);
        LSenderUid = input.ReadInt64(4, false, LSenderUid);
        SPresenterNick = input.ReadString(5, false, SPresenterNick);
        SSenderNick = input.ReadString(6, false, SSenderNick);
        SSendContent = input.ReadString(7, false, SSendContent);
        IItemCountByGroup = input.ReadInt32(8, false, IItemCountByGroup);
        IItemGroup = input.ReadInt32(9, false, IItemGroup);
        ISuperPupleLevel = input.ReadInt32(10, false, ISuperPupleLevel);
        IComboScore = input.ReadInt32(11, false, IComboScore);
        IDisplayInfo = input.ReadInt32(12, false, IDisplayInfo);
        IEffectType = input.ReadInt32(13, false, IEffectType);
        ISenderIcon = input.ReadString(14, false, ISenderIcon);
        IPresenterIcon = input.ReadString(15, false, IPresenterIcon);
        ITemplateType = input.ReadInt32(16, false, ITemplateType);
        SExpand = input.ReadString(17, false, SExpand);
        BBusi = input.ReadBoolean(18, false, BBusi);
        IColorEffectType = input.ReadInt32(19, false, IColorEffectType);
        SPropsName = input.ReadString(20, false, SPropsName);
        IAccpet = input.ReadInt16(21, false, IAccpet);
        IEventType = input.ReadInt16(22, false, IEventType);
        UserInfo = input.ReadStruct(23, false, UserInfo) ?? new UserIdentityInfo();
        LRoomId = input.ReadInt64(24, false, LRoomId);
        LHomeOwnerUid = input.ReadInt64(25, false, LHomeOwnerUid);
        StreamerInfo = input.ReadStruct(26, false, StreamerInfo) ?? new StreamerNode();
    }
}

public sealed class SendItemNoticeWordBroadcastPacket : IJceSerializable, IHuyaGiftPacket
{
    public int IItemType { get; set; }

    public int IItemCount { get; set; }

    public long LSenderSid { get; set; }

    public long LSenderUid { get; set; }

    public string SSenderNick { get; set; } = string.Empty;

    public long LPresenterUid { get; set; }

    public string SPresenterNick { get; set; } = string.Empty;

    public long LNoticeChannelCount { get; set; }

    public int IItemCountByGroup { get; set; }

    public int IItemGroup { get; set; }

    public int IDisplayInfo { get; set; }

    public int ISuperPupleLevel { get; set; }

    public int ITemplateType { get; set; }

    public string SExpand { get; set; } = string.Empty;

    public bool BBusi { get; set; }

    public int IShowTime { get; set; }

    public long LPresenterYY { get; set; }

    public long LSid { get; set; }

    public long LSubSid { get; set; }

    public long LRoomId { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IItemType);
        output.WriteInt32(1, IItemCount);
        output.WriteInt64(2, LSenderSid);
        output.WriteInt64(3, LSenderUid);
        output.WriteString(4, SSenderNick);
        output.WriteInt64(5, LPresenterUid);
        output.WriteString(6, SPresenterNick);
        output.WriteInt64(7, LNoticeChannelCount);
        output.WriteInt32(8, IItemCountByGroup);
        output.WriteInt32(9, IItemGroup);
        output.WriteInt32(10, IDisplayInfo);
        output.WriteInt32(11, ISuperPupleLevel);
        output.WriteInt32(12, ITemplateType);
        output.WriteString(13, SExpand);
        output.WriteBoolean(14, BBusi);
        output.WriteInt32(15, IShowTime);
        output.WriteInt64(16, LPresenterYY);
        output.WriteInt64(17, LSid);
        output.WriteInt64(18, LSubSid);
        output.WriteInt64(19, LRoomId);
    }

    public void ReadFrom(JceInputStream input)
    {
        IItemType = input.ReadInt32(0, false, IItemType);
        IItemCount = input.ReadInt32(1, false, IItemCount);
        LSenderSid = input.ReadInt64(2, false, LSenderSid);
        LSenderUid = input.ReadInt64(3, false, LSenderUid);
        SSenderNick = input.ReadString(4, false, SSenderNick);
        LPresenterUid = input.ReadInt64(5, false, LPresenterUid);
        SPresenterNick = input.ReadString(6, false, SPresenterNick);
        LNoticeChannelCount = input.ReadInt64(7, false, LNoticeChannelCount);
        IItemCountByGroup = input.ReadInt32(8, false, IItemCountByGroup);
        IItemGroup = input.ReadInt32(9, false, IItemGroup);
        IDisplayInfo = input.ReadInt32(10, false, IDisplayInfo);
        ISuperPupleLevel = input.ReadInt32(11, false, ISuperPupleLevel);
        ITemplateType = input.ReadInt32(12, false, ITemplateType);
        SExpand = input.ReadString(13, false, SExpand);
        BBusi = input.ReadBoolean(14, false, BBusi);
        IShowTime = input.ReadInt32(15, false, IShowTime);
        LPresenterYY = input.ReadInt64(16, false, LPresenterYY);
        LSid = input.ReadInt64(17, false, LSid);
        LSubSid = input.ReadInt64(18, false, LSubSid);
        LRoomId = input.ReadInt64(19, false, LRoomId);
    }
}

public sealed class SendItemNoticeGameBroadcastPacket : IJceSerializable, IHuyaGiftPacket
{
    public int IItemType { get; set; }

    public int IItemCount { get; set; }

    public long LSenderUid { get; set; }

    public string SSenderNick { get; set; } = string.Empty;

    public long LPresenterUid { get; set; }

    public string SPresenterNick { get; set; } = string.Empty;

    public long LSid { get; set; }

    public long LSubSid { get; set; }

    public long LRoomId { get; set; }

    public int ITemplateType { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, IItemType);
        output.WriteInt32(1, IItemCount);
        output.WriteInt64(3, LSenderUid);
        output.WriteString(4, SSenderNick);
        output.WriteInt64(5, LPresenterUid);
        output.WriteString(6, SPresenterNick);
        output.WriteInt64(7, LSid);
        output.WriteInt64(8, LSubSid);
        output.WriteInt64(9, LRoomId);
        output.WriteInt32(10, ITemplateType);
    }

    public void ReadFrom(JceInputStream input)
    {
        IItemType = input.ReadInt32(0, false, IItemType);
        IItemCount = input.ReadInt32(1, false, IItemCount);
        LSenderUid = input.ReadInt64(3, false, LSenderUid);
        SSenderNick = input.ReadString(4, false, SSenderNick);
        LPresenterUid = input.ReadInt64(5, false, LPresenterUid);
        SPresenterNick = input.ReadString(6, false, SPresenterNick);
        LSid = input.ReadInt64(7, false, LSid);
        LSubSid = input.ReadInt64(8, false, LSubSid);
        LRoomId = input.ReadInt64(9, false, LRoomId);
        ITemplateType = input.ReadInt32(10, false, ITemplateType);
    }
}

public sealed class AttendeeCountNotice : IJceSerializable
{
    public int IAttendeeCount { get; set; }

    public void WriteTo(JceOutputStream output) => output.WriteInt32(0, IAttendeeCount);

    public void ReadFrom(JceInputStream input) => IAttendeeCount = input.ReadInt32(0, false, IAttendeeCount);
}
