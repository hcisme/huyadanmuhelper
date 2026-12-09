using DanmuHelper.Protocol.Jce;

namespace DanmuHelper.Protocol.Huya;

public static class TafMx
{
    public static readonly IReadOnlyDictionary<long, Func<IJceSerializable>> UriMapping =
        new Dictionary<long, Func<IJceSerializable>>
        {
            [1001] = () => new NobleNotice(),
            [1002] = () => new NobleEnterNotice(),
            [1005] = () => new NobleEnterNotice(),
            [1006] = () => new NobleLevelNotice(),
            [1400] = () => new MessageNotice(),
            [6110] = () => new VipEnterBanner(),
            [6210] = () => new VipBarListRsp(),
            [6211] = () => new VipBarListStatInfo(),
            [6501] = () => new SendItemSubBroadcastPacket(),
            [6502] = () => new SendItemNoticeWordBroadcastPacket(),
            [6507] = () => new SendItemNoticeGameBroadcastPacket(),
            [8006] = () => new AttendeeCountNotice(),
            [1020001] = () => new GuardianPresenterInfoNotice()
        };

    public static readonly IReadOnlyDictionary<string, Func<IJceSerializable>> WupMapping =
        new Dictionary<string, Func<IJceSerializable>>(StringComparer.Ordinal)
        {
            ["getPropsList"] = () => new GetPropsListRsp(),
            ["getVipBarList"] = () => new VipBarListRsp(),
            ["OnUserHeartBeat"] = () => new UserHeartBeatRsp(),
            ["OnUserEvent"] = () => new UserEventRsp()
        };
}
