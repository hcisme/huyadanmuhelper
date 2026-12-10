namespace DanmuHelper.Protocol;

public sealed record ChatMessage(
    string RoomId,
    long Timestamp,
    string Uid,
    string NickName,
    string Text,
    int NobleLevel = 0,
    bool UseGroundColor = false,
    int GroundColor = -1,
    int GroundAlpha = 100);

public sealed record GiftMessage(
    string RoomId,
    long Timestamp,
    string Uid,
    string NickName,
    int Type,
    int GiftId,
    int GiftCount,
    string GiftName,
    string GiftIcon,
    double GiftPrice,
    double TotalPrice);

public sealed record UserEnterMessage(
    string RoomId,
    long Timestamp,
    string Uid,
    string NickName,
    string NobleName,
    int NobleLevel,
    int GuardLevel);

public sealed record NobleRankItem(
    string Uid,
    string NickName,
    string NobleName,
    int NobleLevel,
    int GuardLevel,
    int UserLevel);

public sealed record NobleRankMessage(
    string RoomId,
    long Timestamp,
    int Total,
    int TotalNum,
    IReadOnlyList<NobleRankItem> Items);

public sealed record NobleGuardNotice(
    string RoomId,
    long Timestamp,
    int Uri,
    string Kind,
    string Uid,
    string NickName,
    string NobleName,
    int NobleLevel,
    int GuardLevel,
    string Text);

public sealed record HuyaError(int Type, string Message, Exception? Exception = null);

public sealed class HuyaDanmuOptions
{
    public string RoomId { get; init; } = string.Empty;

    public string Subsid { get; init; } = string.Empty;

    public string Topsid { get; init; } = string.Empty;

    public string Yyuid { get; init; } = string.Empty;

    public string SHuYaUA { get; init; } = "webh5&2106011457&websocket";

    public string WsApi { get; init; } = "wss://cdnws.api.huya.com";

    public int HeartbeatTime { get; init; } = 60;

    public int Timeout { get; init; } = 60;

    public string Cookies { get; init; } = string.Empty;

    public Action<ChatMessage>? OnChat { get; init; }

    public Action<GiftMessage>? OnGift { get; init; }

    public Action<UserEnterMessage>? OnUserEnter { get; init; }

    public Action<NobleRankMessage>? OnNobleRank { get; init; }

    public Action<NobleGuardNotice>? OnNobleGuardNotice { get; init; }

    public Action<HuyaError>? OnError { get; init; }

    public Action<string>? OnLog { get; init; }
}
