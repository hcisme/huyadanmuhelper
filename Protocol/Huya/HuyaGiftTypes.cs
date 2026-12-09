using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public sealed class GetPropsListRsp : IJceSerializable
{
    public JceVector<PropsItem> VPropsItemList { get; } = new(JceTypes.Struct<PropsItem>());

    public string SMd5 { get; set; } = string.Empty;

    public short INewEffectSwitch { get; set; }

    public short IMirrorRoomShowNum { get; set; }

    public short IGameRoomShowNum { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        VPropsItemList.WriteTo(output, 1);
        output.WriteString(2, SMd5);
        output.WriteInt16(3, INewEffectSwitch);
        output.WriteInt16(4, IMirrorRoomShowNum);
        output.WriteInt16(5, IGameRoomShowNum);
    }

    public void ReadFrom(JceInputStream input)
    {
        input.ReadVector(1, false, VPropsItemList);
        SMd5 = input.ReadString(2, false, SMd5);
        INewEffectSwitch = input.ReadInt16(3, false, INewEffectSwitch);
        IMirrorRoomShowNum = input.ReadInt16(4, false, IMirrorRoomShowNum);
        IGameRoomShowNum = input.ReadInt16(5, false, IGameRoomShowNum);
    }
}

public sealed class PropsItem : IJceSerializable
{
    public int IPropsId { get; set; }

    public string SPropsName { get; set; } = string.Empty;

    public int IPropsYb { get; set; }

    public int IPropsGreenBean { get; set; }

    public int IPropsWhiteBean { get; set; }

    public int IPropsGoldenBean { get; set; }

    public int IPropsRed { get; set; }

    public int IPropsPopular { get; set; }

    public int IPropsExpendNum { get; set; } = -1;

    public int IPropsFansValue { get; set; } = -1;

    public JceVector<int> VPropsNum { get; } = new(JceTypes.Int32);

    public int IPropsMaxNum { get; set; }

    public int IPropsBatterFlag { get; set; }

    public JceVector<int> VPropsChannel { get; } = new(JceTypes.Int32);

    public string SPropsToolTip { get; set; } = string.Empty;

    public JceVector<PropsIdentity> VPropsIdentity { get; } = new(JceTypes.Struct<PropsIdentity>());

    public int IPropsWeights { get; set; }

    public int IPropsLevel { get; set; }

    public DisplayInfo TDisplayInfo { get; set; } = new();

    public SpecialInfo TSpecialInfo { get; set; } = new();

    public int IPropsGrade { get; set; }

    public int IPropsGroupNum { get; set; }

    public string SPropsCommBannerResource { get; set; } = string.Empty;

    public string SPropsOwnBannerResource { get; set; } = string.Empty;

    public int IPropsShowFlag { get; set; }

    public int ITemplateType { get; set; }

    public int IShelfStatus { get; set; }

    public string SAndroidLogo { get; set; } = string.Empty;

    public string SIpadLogo { get; set; } = string.Empty;

    public string SIphoneLogo { get; set; } = string.Empty;

    public string SPropsCommBannerResourceEx { get; set; } = string.Empty;

    public string SPropsOwnBannerResourceEx { get; set; } = string.Empty;

    public JceVector<long> VPresenterUid { get; } = new(JceTypes.Int64);

    public JceVector<PropView> VPropView { get; } = new(JceTypes.Struct<PropView>());

    public short IFaceUSwitch { get; set; }

    public short IDisplayCd { get; set; }

    public short ICount { get; set; }

    public int IVbCount { get; set; }

    public JceVector<string> VWebPropsNum { get; } = new(JceTypes.String);

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(1, IPropsId);
        output.WriteString(2, SPropsName);
        output.WriteInt32(3, IPropsYb);
        output.WriteInt32(4, IPropsGreenBean);
        output.WriteInt32(5, IPropsWhiteBean);
        output.WriteInt32(6, IPropsGoldenBean);
        output.WriteInt32(7, IPropsRed);
        output.WriteInt32(8, IPropsPopular);
        output.WriteInt32(9, IPropsExpendNum);
        output.WriteInt32(10, IPropsFansValue);
        VPropsNum.WriteTo(output, 11);
        output.WriteInt32(12, IPropsMaxNum);
        output.WriteInt32(13, IPropsBatterFlag);
        VPropsChannel.WriteTo(output, 14);
        output.WriteString(15, SPropsToolTip);
        VPropsIdentity.WriteTo(output, 16);
        output.WriteInt32(17, IPropsWeights);
        output.WriteInt32(18, IPropsLevel);
        output.WriteStruct(19, TDisplayInfo);
        output.WriteStruct(20, TSpecialInfo);
        output.WriteInt32(21, IPropsGrade);
        output.WriteInt32(22, IPropsGroupNum);
        output.WriteString(23, SPropsCommBannerResource);
        output.WriteString(24, SPropsOwnBannerResource);
        output.WriteInt32(25, IPropsShowFlag);
        output.WriteInt32(26, ITemplateType);
        output.WriteInt32(27, IShelfStatus);
        output.WriteString(28, SAndroidLogo);
        output.WriteString(29, SIpadLogo);
        output.WriteString(30, SIphoneLogo);
        output.WriteString(31, SPropsCommBannerResourceEx);
        output.WriteString(32, SPropsOwnBannerResourceEx);
        VPresenterUid.WriteTo(output, 33);
        VPropView.WriteTo(output, 34);
        output.WriteInt16(35, IFaceUSwitch);
        output.WriteInt16(36, IDisplayCd);
        output.WriteInt16(37, ICount);
        output.WriteInt32(38, IVbCount);
        VWebPropsNum.WriteTo(output, 39);
    }

    public void ReadFrom(JceInputStream input)
    {
        IPropsId = input.ReadInt32(1, false, IPropsId);
        SPropsName = input.ReadString(2, false, SPropsName);
        IPropsYb = input.ReadInt32(3, false, IPropsYb);
        IPropsGreenBean = input.ReadInt32(4, false, IPropsGreenBean);
        IPropsWhiteBean = input.ReadInt32(5, false, IPropsWhiteBean);
        IPropsGoldenBean = input.ReadInt32(6, false, IPropsGoldenBean);
        IPropsRed = input.ReadInt32(7, false, IPropsRed);
        IPropsPopular = input.ReadInt32(8, false, IPropsPopular);
        IPropsExpendNum = input.ReadInt32(9, false, IPropsExpendNum);
        IPropsFansValue = input.ReadInt32(10, false, IPropsFansValue);
        input.ReadVector(11, false, VPropsNum);
        IPropsMaxNum = input.ReadInt32(12, false, IPropsMaxNum);
        IPropsBatterFlag = input.ReadInt32(13, false, IPropsBatterFlag);
        input.ReadVector(14, false, VPropsChannel);
        SPropsToolTip = input.ReadString(15, false, SPropsToolTip);
        input.ReadVector(16, false, VPropsIdentity);
        IPropsWeights = input.ReadInt32(17, false, IPropsWeights);
        IPropsLevel = input.ReadInt32(18, false, IPropsLevel);
        TDisplayInfo = input.ReadStruct(19, false, TDisplayInfo) ?? new DisplayInfo();
        TSpecialInfo = input.ReadStruct(20, false, TSpecialInfo) ?? new SpecialInfo();
        IPropsGrade = input.ReadInt32(21, false, IPropsGrade);
        IPropsGroupNum = input.ReadInt32(22, false, IPropsGroupNum);
        SPropsCommBannerResource = input.ReadString(23, false, SPropsCommBannerResource);
        SPropsOwnBannerResource = input.ReadString(24, false, SPropsOwnBannerResource);
        IPropsShowFlag = input.ReadInt32(25, false, IPropsShowFlag);
        ITemplateType = input.ReadInt32(26, false, ITemplateType);
        IShelfStatus = input.ReadInt32(27, false, IShelfStatus);
        SAndroidLogo = input.ReadString(28, false, SAndroidLogo);
        SIpadLogo = input.ReadString(29, false, SIpadLogo);
        SIphoneLogo = input.ReadString(30, false, SIphoneLogo);
        SPropsCommBannerResourceEx = input.ReadString(31, false, SPropsCommBannerResourceEx);
        SPropsOwnBannerResourceEx = input.ReadString(32, false, SPropsOwnBannerResourceEx);
        input.ReadVector(33, false, VPresenterUid);
        input.ReadVector(34, false, VPropView);
        IFaceUSwitch = input.ReadInt16(35, false, IFaceUSwitch);
        IDisplayCd = input.ReadInt16(36, false, IDisplayCd);
        ICount = input.ReadInt16(37, false, ICount);
        IVbCount = input.ReadInt32(38, false, IVbCount);
        input.ReadVector(39, false, VWebPropsNum);
    }
}

public sealed class PropsIdentity : IJceSerializable
{
    public int IPropsIdType { get; set; }

    public string SPropsPic18 { get; set; } = string.Empty;

    public string SPropsPic24 { get; set; } = string.Empty;

    public string SPropsPicGif { get; set; } = string.Empty;

    public string SPropsBannerResource { get; set; } = string.Empty;

    public string SPropsBannerSize { get; set; } = string.Empty;

    public string SPropsBannerMaxTime { get; set; } = string.Empty;

    public string SPropsChatBannerResource { get; set; } = string.Empty;

    public string SPropsChatBannerSize { get; set; } = string.Empty;

    public string SPropsChatBannerMaxTime { get; set; } = string.Empty;

    public int IPropsChatBannerPos { get; set; }

    public int IPropsChatBannerIsCombo { get; set; }

    public string SPropsRollContent { get; set; } = string.Empty;

    public int IPropsBannerAnimationstyle { get; set; }

    public string SPropFaceu { get; set; } = string.Empty;

    public string SPropH5Resource { get; set; } = string.Empty;

    public string SPropsWeb { get; set; } = string.Empty;

    public int SWitch { get; set; }

    public string SCornerMark { get; set; } = string.Empty;

    public int IPropViewId { get; set; }

    public string SPropStreamerResource { get; set; } = string.Empty;

    public short IStreamerFrameRate { get; set; }

    public string SPropsPic108 { get; set; } = string.Empty;

    public string SPcBannerResource { get; set; } = string.Empty;

    public string SPropBigGiftPc { get; set; } = string.Empty;

    public string SPropBigGiftWeb { get; set; } = string.Empty;

    public int IWebBigGiftFrameRate { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(1, IPropsIdType);
        output.WriteString(2, SPropsPic18);
        output.WriteString(3, SPropsPic24);
        output.WriteString(4, SPropsPicGif);
        output.WriteString(5, SPropsBannerResource);
        output.WriteString(6, SPropsBannerSize);
        output.WriteString(7, SPropsBannerMaxTime);
        output.WriteString(8, SPropsChatBannerResource);
        output.WriteString(9, SPropsChatBannerSize);
        output.WriteString(10, SPropsChatBannerMaxTime);
        output.WriteInt32(11, IPropsChatBannerPos);
        output.WriteInt32(12, IPropsChatBannerIsCombo);
        output.WriteString(13, SPropsRollContent);
        output.WriteInt32(14, IPropsBannerAnimationstyle);
        output.WriteString(15, SPropFaceu);
        output.WriteString(16, SPropH5Resource);
        output.WriteString(17, SPropsWeb);
        output.WriteInt32(18, SWitch);
        output.WriteString(19, SCornerMark);
        output.WriteInt32(20, IPropViewId);
        output.WriteString(21, SPropStreamerResource);
        output.WriteInt16(22, IStreamerFrameRate);
        output.WriteString(23, SPropsPic108);
        output.WriteString(24, SPcBannerResource);
        output.WriteString(25, SPropBigGiftPc);
        output.WriteString(26, SPropBigGiftWeb);
        output.WriteInt32(27, IWebBigGiftFrameRate);
    }

    public void ReadFrom(JceInputStream input)
    {
        IPropsIdType = input.ReadInt32(1, false, IPropsIdType);
        SPropsPic18 = input.ReadString(2, false, SPropsPic18);
        SPropsPic24 = input.ReadString(3, false, SPropsPic24);
        SPropsPicGif = input.ReadString(4, false, SPropsPicGif);
        SPropsBannerResource = input.ReadString(5, false, SPropsBannerResource);
        SPropsBannerSize = input.ReadString(6, false, SPropsBannerSize);
        SPropsBannerMaxTime = input.ReadString(7, false, SPropsBannerMaxTime);
        SPropsChatBannerResource = input.ReadString(8, false, SPropsChatBannerResource);
        SPropsChatBannerSize = input.ReadString(9, false, SPropsChatBannerSize);
        SPropsChatBannerMaxTime = input.ReadString(10, false, SPropsChatBannerMaxTime);
        IPropsChatBannerPos = input.ReadInt32(11, false, IPropsChatBannerPos);
        IPropsChatBannerIsCombo = input.ReadInt32(12, false, IPropsChatBannerIsCombo);
        SPropsRollContent = input.ReadString(13, false, SPropsRollContent);
        IPropsBannerAnimationstyle = input.ReadInt32(14, false, IPropsBannerAnimationstyle);
        SPropFaceu = input.ReadString(15, false, SPropFaceu);
        SPropH5Resource = input.ReadString(16, false, SPropH5Resource);
        SPropsWeb = input.ReadString(17, false, SPropsWeb);
        SWitch = input.ReadInt32(18, false, SWitch);
        SCornerMark = input.ReadString(19, false, SCornerMark);
        IPropViewId = input.ReadInt32(20, false, IPropViewId);
        SPropStreamerResource = input.ReadString(21, false, SPropStreamerResource);
        IStreamerFrameRate = input.ReadInt16(22, false, IStreamerFrameRate);
        SPropsPic108 = input.ReadString(23, false, SPropsPic108);
        SPcBannerResource = input.ReadString(24, false, SPcBannerResource);
        SPropBigGiftPc = input.ReadString(25, false, SPropBigGiftPc);
        SPropBigGiftWeb = input.ReadString(26, false, SPropBigGiftWeb);
        IWebBigGiftFrameRate = input.ReadInt32(27, false, IWebBigGiftFrameRate);
    }
}

public sealed class DisplayInfo : IJceSerializable
{
    public int IMarqueeScopeMin { get; set; }

    public int IMarqueeScopeMax { get; set; }

    public int ICurrentVideoNum { get; set; }

    public int ICurrentVideoMin { get; set; }

    public int ICurrentVideoMax { get; set; }

    public int IAllVideoNum { get; set; }

    public int IAllVideoMin { get; set; }

    public int IAllVideoMax { get; set; }

    public int ICurrentScreenNum { get; set; }

    public int ICurrentScreenMin { get; set; }

    public int ICurrentScreenMax { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(1, IMarqueeScopeMin);
        output.WriteInt32(2, IMarqueeScopeMax);
        output.WriteInt32(3, ICurrentVideoNum);
        output.WriteInt32(4, ICurrentVideoMin);
        output.WriteInt32(5, ICurrentVideoMax);
        output.WriteInt32(6, IAllVideoNum);
        output.WriteInt32(7, IAllVideoMin);
        output.WriteInt32(8, IAllVideoMax);
        output.WriteInt32(9, ICurrentScreenNum);
        output.WriteInt32(10, ICurrentScreenMin);
        output.WriteInt32(11, ICurrentScreenMax);
    }

    public void ReadFrom(JceInputStream input)
    {
        IMarqueeScopeMin = input.ReadInt32(1, false, IMarqueeScopeMin);
        IMarqueeScopeMax = input.ReadInt32(2, false, IMarqueeScopeMax);
        ICurrentVideoNum = input.ReadInt32(3, false, ICurrentVideoNum);
        ICurrentVideoMin = input.ReadInt32(4, false, ICurrentVideoMin);
        ICurrentVideoMax = input.ReadInt32(5, false, ICurrentVideoMax);
        IAllVideoNum = input.ReadInt32(6, false, IAllVideoNum);
        IAllVideoMin = input.ReadInt32(7, false, IAllVideoMin);
        IAllVideoMax = input.ReadInt32(8, false, IAllVideoMax);
        ICurrentScreenNum = input.ReadInt32(9, false, ICurrentScreenNum);
        ICurrentScreenMin = input.ReadInt32(10, false, ICurrentScreenMin);
        ICurrentScreenMax = input.ReadInt32(11, false, ICurrentScreenMax);
    }
}

public sealed class SpecialInfo : IJceSerializable
{
    public int IFirstSingle { get; set; }

    public int IFirstGroup { get; set; }

    public string SFirstTips { get; set; } = string.Empty;

    public int ISecondSingle { get; set; }

    public int ISecondGroup { get; set; }

    public string SSecondTips { get; set; } = string.Empty;

    public int IThirdSingle { get; set; }

    public int IThirdGroup { get; set; }

    public string SThirdTips { get; set; } = string.Empty;

    public int IWorldSingle { get; set; }

    public int IWorldGroup { get; set; }

    public int IAmbilightNum { get; set; }

    public int IAmbilightUpgradeNum { get; set; }

    public int IWorldBannerNum { get; set; }

    public short IShowType { get; set; }

    public short IOpenFaceu { get; set; }

    public short IOpenGesture { get; set; }

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(1, IFirstSingle);
        output.WriteInt32(2, IFirstGroup);
        output.WriteString(3, SFirstTips);
        output.WriteInt32(4, ISecondSingle);
        output.WriteInt32(5, ISecondGroup);
        output.WriteString(6, SSecondTips);
        output.WriteInt32(7, IThirdSingle);
        output.WriteInt32(8, IThirdGroup);
        output.WriteString(9, SThirdTips);
        output.WriteInt32(10, IWorldSingle);
        output.WriteInt32(11, IWorldGroup);
        output.WriteInt32(12, IAmbilightNum);
        output.WriteInt32(13, IAmbilightUpgradeNum);
        output.WriteInt32(14, IWorldBannerNum);
        output.WriteInt16(15, IShowType);
        output.WriteInt16(16, IOpenFaceu);
        output.WriteInt16(17, IOpenGesture);
    }

    public void ReadFrom(JceInputStream input)
    {
        IFirstSingle = input.ReadInt32(1, false, IFirstSingle);
        IFirstGroup = input.ReadInt32(2, false, IFirstGroup);
        SFirstTips = input.ReadString(3, false, SFirstTips);
        ISecondSingle = input.ReadInt32(4, false, ISecondSingle);
        ISecondGroup = input.ReadInt32(5, false, ISecondGroup);
        SSecondTips = input.ReadString(6, false, SSecondTips);
        IThirdSingle = input.ReadInt32(7, false, IThirdSingle);
        IThirdGroup = input.ReadInt32(8, false, IThirdGroup);
        SThirdTips = input.ReadString(9, false, SThirdTips);
        IWorldSingle = input.ReadInt32(10, false, IWorldSingle);
        IWorldGroup = input.ReadInt32(11, false, IWorldGroup);
        IAmbilightNum = input.ReadInt32(12, false, IAmbilightNum);
        IAmbilightUpgradeNum = input.ReadInt32(13, false, IAmbilightUpgradeNum);
        IWorldBannerNum = input.ReadInt32(14, false, IWorldBannerNum);
        IShowType = input.ReadInt16(15, false, IShowType);
        IOpenFaceu = input.ReadInt16(16, false, IOpenFaceu);
        IOpenGesture = input.ReadInt16(17, false, IOpenGesture);
    }
}

public sealed class PropView : IJceSerializable
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public JceMap<long, short> Uids { get; } = new(JceTypes.Int64, JceTypes.Int16);

    public string Tips { get; set; } = string.Empty;

    public JceMap<long, short> Gameids { get; } = new(JceTypes.Int64, JceTypes.Int16);

    public void WriteTo(JceOutputStream output)
    {
        output.WriteInt32(0, Id);
        output.WriteString(1, Name);
        Uids.WriteTo(output, 2);
        output.WriteString(3, Tips);
        Gameids.WriteTo(output, 4);
    }

    public void ReadFrom(JceInputStream input)
    {
        Id = input.ReadInt32(0, false, Id);
        Name = input.ReadString(1, false, Name);
        input.ReadMap(2, false, Uids);
        Tips = input.ReadString(3, false, Tips);
        input.ReadMap(4, false, Gameids);
    }
}
