using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.WebSockets;
using System.Text.RegularExpressions;
using DanmuHelper.Protocol.Huya;
using DanmuHelper.Protocol.Jce;
using DanmuHelper.Protocol.Taf;
using Serilog;

namespace DanmuHelper.Protocol;

public sealed class HuyaDanmuClient : IAsyncDisposable
{
    private const string MobileUserAgent =
        "Mozilla/5.0 (iPhone; CPU iPhone OS 13_2_3 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/13.0.3 Mobile/15E148 Safari/604.1 Edg/91.0.4472.124";

    private readonly HuyaDanmuOptions _options;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private readonly ConcurrentDictionary<int, GiftInfo> _giftInfo = new();

    private ClientWebSocket? _client;
    private CancellationTokenSource? _lifetimeCts;
    private Task? _receiveTask;
    private Task? _heartbeatTask;
    private Task? _watchdogTask;
    private HuyaRoomInfo? _roomInfo;
    private bool _disposed;

    private DateTime _lastFrameAtUtc = DateTime.UtcNow;
    private DateTime _lastPushAtUtc = DateTime.UtcNow;
    private DateTime _lastChatAtUtc = DateTime.UtcNow;
    private DateTime _lastChatLogAtUtc;
    private int _frameCount;
    private int _pushCount;
    private int _chatCount;
    private bool _frameStallLogged;
    private bool _pushStallLogged;
    private bool _chatStallLogged;
    private bool _notConnectedLogged;
    private int _connectionLostNotified;
    private readonly HashSet<int> _unknownCommandTypes = [];
    private readonly HashSet<long> _unknownUris = [];
    private readonly HashSet<string> _unknownWupFunctions = new(StringComparer.Ordinal);

    public HuyaDanmuClient(HuyaDanmuOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        if (string.IsNullOrWhiteSpace(options.RoomId))
        {
            throw new ArgumentException("RoomId is required.", nameof(options));
        }

        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.All
        };
        _httpClient = new HttpClient(handler)
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    public event Action<ChatMessage>? ChatReceived;

    public event Action<GiftMessage>? GiftReceived;

    public event Action<UserEnterMessage>? UserEnterReceived;

    public event Action<NobleRankMessage>? NobleRankReceived;

    public event Action<NobleGuardNotice>? NobleGuardNoticeReceived;

    public event Action<HuyaError>? ErrorReceived;

    public event Action<string>? LogReceived;

    public event Action? ConnectionLost;

    public bool IsConnected => _client?.State == WebSocketState.Open;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        if (_lifetimeCts is not null)
        {
            throw new InvalidOperationException("Client already started.");
        }

        Log.Information("[Huya] 开始连接房间 {RoomId}，WS={WsApi}", _options.RoomId, _options.WsApi);

        _lifetimeCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _lifetimeCts.Token;

        _roomInfo = await GetRoomInfoAsync(token).ConfigureAwait(false);
        if (_roomInfo is null)
        {
            Log.Warning("[Huya] 房间 {RoomId} 信息解析失败，连接终止", _options.RoomId);
            return;
        }

        Log.Information(
            "[Huya] 房间信息解析成功: presenterUid={PresenterUid}, channelId={ChannelId}, subChannelId={SubChannelId}, yyuid={Yyuid}",
            _roomInfo.PresenterUid,
            _roomInfo.LChannelId,
            _roomInfo.LSubChannelId,
            _roomInfo.Yyuid);

        _client = new ClientWebSocket();
        _client.Options.SetRequestHeader("User-Agent", MobileUserAgent);

        try
        {
            await _client.ConnectAsync(new Uri(_options.WsApi), token).ConfigureAwait(false);
            Log.Information("[Huya] WebSocket 连接成功: {WsApi}", _options.WsApi);
        }
        catch (Exception ex)
        {
            EmitError(1, $"websocket连接失败: {ex.Message}", ex);
            return;
        }

        await SendInitialPacketsAsync(token).ConfigureAwait(false);

        var now = DateTime.UtcNow;
        _lastFrameAtUtc = now;
        _lastPushAtUtc = now;
        _lastChatAtUtc = now;
        _frameCount = 0;
        _pushCount = 0;
        _chatCount = 0;
        _frameStallLogged = false;
        _pushStallLogged = false;
        _chatStallLogged = false;
        _notConnectedLogged = false;
        _connectionLostNotified = 0;

        _receiveTask = Task.Run(() => ReceiveLoopAsync(_client, token), CancellationToken.None);
        _heartbeatTask = Task.Run(() => HeartbeatLoopAsync(token), CancellationToken.None);
        _watchdogTask = Task.Run(() => WatchdogLoopAsync(token), CancellationToken.None);

        Log.Information(
            "[Huya] 初始订阅包发送完成，接收、心跳和看门狗已启动: heartbeat={HeartbeatSeconds}s",
            _options.HeartbeatTime);
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_lifetimeCts is null)
        {
            return;
        }

        Log.Information("[Huya] 正在停止房间 {RoomId} 的连接", _options.RoomId);
        _lifetimeCts.Cancel();

        if (_client is { State: WebSocketState.Open or WebSocketState.CloseReceived })
        {
            try
            {
                await _client.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch
            {
            }
        }

        await WaitForTaskAsync(_receiveTask).ConfigureAwait(false);
        await WaitForTaskAsync(_heartbeatTask).ConfigureAwait(false);
        await WaitForTaskAsync(_watchdogTask).ConfigureAwait(false);

        _client?.Dispose();
        _client = null;
        _lifetimeCts.Dispose();
        _lifetimeCts = null;

        Log.Information("[Huya] 房间 {RoomId} 的连接已停止", _options.RoomId);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await StopAsync().ConfigureAwait(false);
        _httpClient.Dispose();
        _sendLock.Dispose();
    }

    private async Task SendInitialPacketsAsync(CancellationToken cancellationToken)
    {
        await TrySendWupAsync("PropsUIServer", "getPropsList", CreateGiftRequest(), cancellationToken)
            .ConfigureAwait(false);
        await TrySendWupAsync("liveui", "getVipBarList", CreateVipBarRequest(), cancellationToken)
            .ConfigureAwait(false);
        await TryRegisterChatAsync(cancellationToken).ConfigureAwait(false);
        await TrySendWupAsync("onlineui", "OnUserEvent", CreateUserEventRequest(), cancellationToken)
            .ConfigureAwait(false);
        await TrySendHeartbeatAsync(cancellationToken).ConfigureAwait(false);
    }

    private GetPropsListReq CreateGiftRequest()
    {
        return new GetPropsListReq
        {
            TUserId = CreateUserId(),
            ITemplateType = (int)EClientTemplateType.TPL_MIRROR
        };
    }

    private UserEventReq CreateUserEventRequest()
    {
        return new UserEventReq
        {
            TId = CreateUserId(0),
            LTid = _roomInfo!.LChannelId,
            LSid = _roomInfo.LSubChannelId,
            LPid = _roomInfo.Yyuid,
            EOp = 1,
            BWatchVideo = true,
            BAnonymous = true
        };
    }

    private VipListReq CreateVipBarRequest()
    {
        return new VipListReq
        {
            TUserId = CreateUserId(),
            LTid = _roomInfo!.LChannelId,
            LSid = _roomInfo.LSubChannelId,
            IStart = 0,
            ICount = 20,
            LPid = _roomInfo.Yyuid
        };
    }

    private UserHeartBeatReq CreateHeartbeatRequest()
    {
        return new UserHeartBeatReq
        {
            TId = CreateUserId(0),
            LTid = _roomInfo!.LChannelId,
            LSid = _roomInfo.LSubChannelId,
            LPid = _roomInfo.Yyuid,
            ELineType = (int)EStreamLineType.STREAM_LINE_AL,
            BWatchVideo = true,
            IFps = 0,
            IAttendee = 0,
            ILastHeartElapseTime = 0
        };
    }

    private UserId CreateUserId(long? uid = null)
    {
        return new UserId
        {
            LUid = uid ?? _roomInfo!.PresenterUid,
            SHuYaUA = _options.SHuYaUA,
            SCookie = _options.Cookies,
            SGuid = _roomInfo!.SGuid,
            SToken = string.Empty
        };
    }

    private async Task TrySendWupAsync(
        string servant,
        string function,
        IJceSerializable request,
        CancellationToken cancellationToken)
    {
        try
        {
            var wup = new Wup();
            wup.SetServant(servant);
            wup.SetFunc(function);
            wup.WriteStruct("tReq", request);

            var command = new WebSocketCommand
            {
                ICmdType = (int)EWebSocketCommandType.EWSCmd_WupReq,
                VData = wup.Encode()
            };

            var output = new JceOutputStream();
            command.WriteTo(output);
            await SendRawAsync(output.ToArray(), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            EmitError(2, $"{servant}.{function} 发送失败: {ex.Message}", ex);
        }
    }

    private async Task TryRegisterChatAsync(CancellationToken cancellationToken)
    {
        try
        {
            var request = new WsRegisterGroupReq();
            request.VGroupId.Value.Add($"live:{_roomInfo!.PresenterUid}");
            request.VGroupId.Value.Add($"chat:{_roomInfo.PresenterUid}");

            var requestStream = new JceOutputStream();
            request.WriteTo(requestStream);

            var command = new WebSocketCommand
            {
                ICmdType = (int)EWebSocketCommandType.EWSCmdC2S_RegisterGroupReq,
                VData = requestStream.ToArray()
            };

            var output = new JceOutputStream();
            command.WriteTo(output);
            await SendRawAsync(output.ToArray(), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            EmitError(2, $"聊天分组订阅发送失败: {ex.Message}", ex);
        }
    }

    private async Task TrySendHeartbeatAsync(CancellationToken cancellationToken)
    {
        await TrySendWupAsync("onlineui", "OnUserHeartBeat", CreateHeartbeatRequest(), cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task SendRawAsync(byte[] data, CancellationToken cancellationToken)
    {
        var client = _client;
        if (client is null)
        {
            throw new InvalidOperationException("WebSocket is not connected.");
        }

        await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await client.SendAsync(data, WebSocketMessageType.Binary, true, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket client, CancellationToken cancellationToken)
    {
        var buffer = new byte[16 * 1024];
        using var messageBuffer = new MemoryStream();
        var connectionLost = false;

        Log.Information("[Huya] 开始接收消息: room={RoomId}", _options.RoomId);

        try
        {
            while (!cancellationToken.IsCancellationRequested && client.State == WebSocketState.Open)
            {
                messageBuffer.SetLength(0);
                WebSocketReceiveResult result;
                do
                {
                    result = await client.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        Log.Warning(
                            "[Huya] 服务端关闭 WebSocket: room={RoomId}, status={Status}, description={Description}",
                            _options.RoomId,
                            result.CloseStatus,
                            result.CloseStatusDescription);
                        connectionLost = !cancellationToken.IsCancellationRequested;
                        EmitError(1, $"{_options.RoomId} websocket断开");
                        return;
                    }

                    messageBuffer.Write(buffer, 0, result.Count);
                } while (!result.EndOfMessage);

                if (result.MessageType is WebSocketMessageType.Binary or WebSocketMessageType.Text)
                {
                    HandleFrame(messageBuffer.ToArray());
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                connectionLost = true;
                EmitError(1, $"{_options.RoomId} websocket异常: {ex.Message}", ex);
            }
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested && client.State != WebSocketState.Open)
            {
                connectionLost = true;
            }

            Log.Information(
                "[Huya] 接收循环结束: room={RoomId}, state={State}, frames={Frames}, pushes={Pushes}, chats={Chats}",
                _options.RoomId,
                client.State,
                _frameCount,
                _pushCount,
                _chatCount);

            if (connectionLost)
            {
                Log.Warning("[Huya] 连接已意外断开，停止本次心跳和看门狗: room={RoomId}", _options.RoomId);
                NotifyConnectionLost();
            }
        }
    }

    private void NotifyConnectionLost()
    {
        if (Interlocked.Exchange(ref _connectionLostNotified, 1) != 0)
        {
            return;
        }

        try
        {
            _lifetimeCts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        try
        {
            ConnectionLost?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Huya] 处理断线事件失败");
        }
    }

    private async Task HeartbeatLoopAsync(CancellationToken cancellationToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.HeartbeatTime));
        using var timer = new PeriodicTimer(interval);

        Log.Information("[Huya] 心跳循环开始: room={RoomId}, interval={Interval}s", _options.RoomId, interval.TotalSeconds);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    await TrySendHeartbeatAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            EmitError(1, $"心跳循环异常: {ex.Message}", ex);
        }
        finally
        {
            Log.Information("[Huya] 心跳循环结束: room={RoomId}", _options.RoomId);
        }
    }

    private async Task WatchdogLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        var frameTimeout = TimeSpan.FromSeconds(Math.Max(90, _options.HeartbeatTime * 2.5));
        var pushTimeout = TimeSpan.FromMinutes(5);
        var chatTimeout = TimeSpan.FromMinutes(5);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!IsConnected)
                {
                    if (!_notConnectedLogged)
                    {
                        _notConnectedLogged = true;
                        Log.Warning(
                            "[Huya] 看门狗检测到连接不是打开状态: room={RoomId}, state={State}",
                            _options.RoomId,
                            _client?.State.ToString() ?? "null");
                    }

                    continue;
                }

                _notConnectedLogged = false;

                var now = DateTime.UtcNow;

                if (now - _lastFrameAtUtc >= frameTimeout && !_frameStallLogged)
                {
                    _frameStallLogged = true;
                    Log.Warning(
                        "[Huya] {Timeout} 秒未收到任何 WebSocket 帧，连接可能已半断开: room={RoomId}, frames={Frames}, pushes={Pushes}",
                        (int)frameTimeout.TotalSeconds,
                        _options.RoomId,
                        _frameCount,
                        _pushCount);
                    NotifyConnectionLost();
                    return;
                }

                if (now - _lastPushAtUtc >= pushTimeout && !_pushStallLogged)
                {
                    _pushStallLogged = true;
                    Log.Warning(
                        "[Huya] 已超过 {Minutes} 分钟未收到推送帧，直播间可能无人说话或订阅已失效: room={RoomId}, pushes={Pushes}, chats={Chats}",
                        (int)pushTimeout.TotalMinutes,
                        _options.RoomId,
                        _pushCount,
                        _chatCount);
                }

                if (now - _lastChatAtUtc >= chatTimeout && !_chatStallLogged)
                {
                    _chatStallLogged = true;
                    Log.Warning(
                        "[Huya] 已超过 {Minutes} 分钟未收到聊天消息: room={RoomId}, chats={Chats}",
                        (int)chatTimeout.TotalMinutes,
                        _options.RoomId,
                        _chatCount);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            EmitError(1, $"看门狗循环异常: {ex.Message}", ex);
        }
        finally
        {
            Log.Information("[Huya] 看门狗循环结束: room={RoomId}", _options.RoomId);
        }
    }

    private void HandleFrame(byte[] frame)
    {
        try
        {
            _lastFrameAtUtc = DateTime.UtcNow;
            _frameCount++;
            _frameStallLogged = false;

            var input = new JceInputStream(frame);
            var command = new WebSocketCommand();
            command.ReadFrom(input);

            switch ((EWebSocketCommandType)command.ICmdType)
            {
                case EWebSocketCommandType.EWSCmd_WupRsp:
                    HandleWupResponse(command.VData);
                    break;
                case EWebSocketCommandType.EWSCmdS2C_MsgPushReq:
                    HandlePush(command.VData);
                    break;
                case EWebSocketCommandType.EWSCmdS2C_MsgPushReq_V2:
                    HandlePushV2(command.VData);
                    break;
                default:
                    if (_unknownCommandTypes.Add(command.ICmdType))
                    {
                        Log.Warning(
                            "[Huya] 未处理的 WebSocket 命令类型: type={Type}, length={Length}",
                            command.ICmdType,
                            frame.Length);
                    }

                    break;
            }
        }
        catch (Exception ex)
        {
            EmitError(1, $"处理 WebSocket 帧失败 (length={frame.Length}): {ex.Message}", ex);
        }
    }

    private void HandleWupResponse(byte[] data)
    {
        Wup? wup = null;
        try
        {
            wup = Wup.Decode(data);
            if (!TafMx.WupMapping.TryGetValue(wup.SFuncName, out var factory))
            {
                if (_unknownWupFunctions.Add(wup.SFuncName))
                {
                    Log.Warning("[Huya] 未处理的 WUP 响应: function={Function}, length={Length}", wup.SFuncName, data.Length);
                }

                return;
            }

            if (!wup.HasKey("tRsp"))
            {
                EmitError(2, $"WUP {wup.SFuncName} 返回错误: {FormatStatus(wup)}");
                return;
            }

            var message = factory();
            wup.ReadStruct("tRsp", message);

            switch (message)
            {
                case GetPropsListRsp props:
                    UpdateGiftInfo(props);
                    break;
                case UserEventRsp userEvent:
                    EmitLog($"[WUP] OnUserEvent tid={userEvent.LTid} sid={userEvent.LSid}");
                    break;
                case UserHeartBeatRsp heartBeat:
                    if (heartBeat.IRet != 0)
                    {
                        EmitLog($"[WUP] OnUserHeartBeat ret={heartBeat.IRet}");
                    }

                    break;
                case VipBarListRsp vipBar:
                    EmitNobleRank(vipBar);
                    break;
            }
        }
        catch (Exception ex)
        {
            EmitError(
                2,
                $"WUP 解包失败: function={wup?.SFuncName ?? "unknown"}, length={data.Length}, error={ex.Message}",
                ex);
        }
    }

    private void HandlePush(byte[] data)
    {
        _lastPushAtUtc = DateTime.UtcNow;
        _pushCount++;
        _pushStallLogged = false;

        var input = new JceInputStream(data);
        var push = new WSPushMessage();
        push.ReadFrom(input);
        DispatchPush(push.IUri, push.SMsg);
    }

    private void HandlePushV2(byte[] data)
    {
        _lastPushAtUtc = DateTime.UtcNow;
        _pushCount++;
        _pushStallLogged = false;

        var input = new JceInputStream(data);
        var push = new WSPushMessageV2();
        push.ReadFrom(input);

        foreach (var item in push.VItems.Value)
        {
            DispatchPush(item.IUri, item.SMsg);
        }
    }

    private void DispatchPush(long uri, byte[] payload)
    {
        if (!TafMx.UriMapping.TryGetValue(uri, out var factory))
        {
            if (_unknownUris.Add(uri))
            {
                Log.Warning("[Huya] 未处理的推送 URI: uri={Uri}, length={Length}", uri, payload.Length);
            }

            return;
        }

        IJceSerializable message;
        try
        {
            message = factory();
            message.ReadFrom(new JceInputStream(payload));
        }
        catch (Exception ex)
        {
            var prefixLength = Math.Min(96, payload.Length);
            EmitError(
                2,
                $"推送解包失败: uri={uri}, length={payload.Length}, hexPrefix={Convert.ToHexString(payload.AsSpan(0, prefixLength))}, error={ex.Message}",
                ex);
            return;
        }

        switch (uri)
        {
            case 1400 when message is MessageNotice notice:
                _lastChatAtUtc = DateTime.UtcNow;
                _chatCount++;
                _chatStallLogged = false;
                if (_chatCount == 1 || DateTime.UtcNow - _lastChatLogAtUtc >= TimeSpan.FromMinutes(1))
                {
                    _lastChatLogAtUtc = DateTime.UtcNow;
                    Log.Information(
                        "[Huya] 聊天消息正常: room={RoomId}, count={Count}, nick={NickName}, textLength={TextLength}",
                        _options.RoomId,
                        _chatCount,
                        notice.TUserInfo.SNickName,
                        notice.SContent.Length);
                }

                var ground = notice.TBulletFormat.TBorderGroundFormat;
                EmitChat(new ChatMessage(
                    _options.RoomId,
                    NowMilliseconds(),
                    notice.TUserInfo.LUid.ToString(CultureInfo.InvariantCulture),
                    notice.TUserInfo.SNickName,
                    notice.SContent,
                    notice.TUserInfo.INobleLevel,
                    ground.IEnableUse != 0,
                    ground.IGroundColour,
                    ground.IGroundColourDiaphaneity)
                );
                break;
            case 6110 when message is VipEnterBanner enter:
                EmitUserEnter(new UserEnterMessage(
                    _options.RoomId,
                    NowMilliseconds(),
                    enter.LUid.ToString(CultureInfo.InvariantCulture),
                    enter.SNickName,
                    enter.TNobleInfo.SNobleName,
                    enter.TNobleInfo.INobleLevel,
                    enter.TGuardInfo.IGuardLevel));
                break;
            case 6501 or 6502 or 6507 when message is IHuyaGiftPacket gift:
                EmitGift(uri, gift);
                break;
            case 8006 when message is AttendeeCountNotice attendee:
                Log.Debug("[在线人数] {Count}", attendee.IAttendeeCount);
                break;
            case 6210 when message is VipBarListRsp vipBar:
                EmitNobleRank(vipBar);
                break;
            case 6211 when message is VipBarListStatInfo stat:
                // EmitLog($"[贵族榜] 贵族/守护人数 total={stat.ITotal} totalNum={stat.ITotalNum}");
                break;
            case 1001 when message is NobleNotice noble:
                EmitNobleGuardNotice(uri, "贵族通知", noble.TNobleInfo, noble.SBubble);
                break;
            case 1002 or 1005 when message is NobleEnterNotice nobleEnter:
                EmitNobleGuardNotice(uri, "贵族进房", nobleEnter.TNobleInfo, string.Empty);
                break;
            case 1006 when message is NobleLevelNotice nobleLevel:
                EmitNobleGuardNotice(uri, "贵族等级变化", nobleLevel.TNobleInfo, nobleLevel.SBubble);
                break;
            case 1020001 when message is GuardianPresenterInfoNotice guardian:
                EmitGuardianNotice(guardian);
                break;
        }
    }

    private void EmitNobleRank(VipBarListRsp vipBar)
    {
        var items = vipBar.VVipBarItem.Value
            .Select(item => new NobleRankItem(
                item.LUid.ToString(CultureInfo.InvariantCulture),
                item.SNickName,
                item.TNobleInfo.SNobleName,
                item.TNobleInfo.INobleLevel,
                item.TGuardInfo.IGuardLevel,
                item.IUserLevel))
            .ToList();

        EmitNobleRank(new NobleRankMessage(
            _options.RoomId,
            NowMilliseconds(),
            vipBar.ITotal,
            vipBar.ITotalNum,
            items));
    }

    private void EmitNobleGuardNotice(long uri, string kind, NobleBase? noble, string text)
    {
        EmitNobleGuardNotice(new NobleGuardNotice(
            _options.RoomId,
            NowMilliseconds(),
            (int)uri,
            kind,
            noble?.LUid.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            noble?.SNickName ?? string.Empty,
            noble?.SName ?? string.Empty,
            noble?.ILevel ?? 0,
            0,
            text));
    }

    private void EmitGuardianNotice(GuardianPresenterInfoNotice guardian)
    {
        var uid = guardian.LGuardianUid != 0 ? guardian.LGuardianUid : guardian.LUid;
        var nick = string.IsNullOrEmpty(guardian.SGuardianNick) ? guardian.SNick : guardian.SGuardianNick;
        var text = string.IsNullOrEmpty(guardian.SGuardName)
            ? $"守护开通 {guardian.IOpenDays} 天"
            : $"守护 {guardian.SGuardName}，开通 {guardian.IOpenDays} 天";

        EmitNobleGuardNotice(new NobleGuardNotice(
            _options.RoomId,
            NowMilliseconds(),
            1020001,
            "守护开通/续费",
            uid.ToString(CultureInfo.InvariantCulture),
            nick,
            string.Empty,
            guardian.INobleLevel,
            guardian.ILevel,
            text));
    }

    private void UpdateGiftInfo(GetPropsListRsp response)
    {
        foreach (var item in response.VPropsItemList.Value)
        {
            var name = item.SPropsName;
            var icon = string.Empty;
            try
            {
                if (item.VPropView.Value.Count > 0)
                {
                    name = item.VPropView.Value[0].Name;
                }

                if (item.VPropsIdentity.Value.Count > 0)
                {
                    icon = item.VPropsIdentity.Value[0].SPropsWeb.Split('&')[0];
                }

                _giftInfo[item.IPropsId] = new GiftInfo(name, icon, item.IPropsYb / 100.0);
            }
            catch (Exception ex)
            {
                EmitLog($"[礼物] 解析道具 {item.IPropsId} 失败: {ex.Message}");
            }
        }

        Log.Information("[Huya] 礼物道具列表更新完成: count={Count}", _giftInfo.Count);
    }

    private void EmitGift(long uri, IHuyaGiftPacket packet)
    {
        var info = _giftInfo.GetValueOrDefault(packet.IItemType) ?? new GiftInfo(string.Empty, string.Empty, 0);
        EmitGift(new GiftMessage(
            _options.RoomId,
            NowMilliseconds(),
            packet.LSenderUid.ToString(CultureInfo.InvariantCulture),
            packet.SSenderNick,
            (int)uri,
            packet.IItemType,
            packet.IItemCount,
            info.Name,
            info.Icon,
            info.Price,
            packet.IItemCount * info.Price));
    }

    private async Task<HuyaRoomInfo?> GetRoomInfoAsync(CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, _options.Timeout)));

        try
        {
            var room = Uri.EscapeDataString(_options.RoomId);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://m.huya.com/{room}");
            request.Headers.TryAddWithoutValidation("user-agent", MobileUserAgent);
            request.Headers.TryAddWithoutValidation("accept-language", "zh-CN,zh;q=0.9");

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                EmitError(0, $"获取房间{_options.RoomId}信息失败: HTTP {(int)response.StatusCode}");
                return null;
            }

            var html = await response.Content.ReadAsStringAsync(timeoutCts.Token).ConfigureAwait(false);
            Log.Information(
                "[Huya] 房间页请求成功: room={RoomId}, status={Status}, htmlLength={HtmlLength}",
                _options.RoomId,
                (int)response.StatusCode,
                html.Length);
            var presenterUidMatch = Regex.Match(html, "\"lUid\"\\s*:\\s*\"?(\\d+)\"?\\s*,\\s*\"iIsProfile\"");
            var yyuidMatch = Regex.Match(html, "\"lYyid\"\\s*:\\s*\"?(\\d+)\"?\\s*,\\s*\"sNick\"");
            var channelIdMatch = Regex.Match(html, "\"lChannelId\"\\s*:\\s*\"?(\\d+)\"?\\s*,\\s*\"lSubChannelId\"");
            var subChannelIdMatch =
                Regex.Match(html, "\"lSubChannelId\"\\s*:\\s*\"?(\\d+)\"?\\s*,\\s*\"lPresenterUid\"");

            if (!presenterUidMatch.Success || !yyuidMatch.Success)
            {
                EmitError(
                    0,
                    $"无法解析房间{_options.RoomId}信息: presenterUid={presenterUidMatch.Success}, yyuid={yyuidMatch.Success}, channelId={channelIdMatch.Success}, subChannelId={subChannelIdMatch.Success}, htmlLength={html.Length}");
                return null;
            }

            if (!channelIdMatch.Success)
            {
                EmitError(0, $"房间{_options.RoomId}不存在或已停播");
                return null;
            }

            return new HuyaRoomInfo(
                long.Parse(presenterUidMatch.Groups[1].Value, CultureInfo.InvariantCulture),
                long.Parse(channelIdMatch.Groups[1].Value, CultureInfo.InvariantCulture),
                subChannelIdMatch.Success
                    ? long.Parse(subChannelIdMatch.Groups[1].Value, CultureInfo.InvariantCulture)
                    : 0,
                long.Parse(yyuidMatch.Groups[1].Value, CultureInfo.InvariantCulture),
                string.Empty);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            EmitError(0, $"获取房间{_options.RoomId}信息超时");
            return null;
        }
        catch (Exception ex)
        {
            EmitError(0, $"获取房间{_options.RoomId}信息失败: {ex.Message}", ex);
            return null;
        }
    }

    private static string FormatStatus(Wup wup)
    {
        if (wup.Status.Value.TryGetValue("STATUS_RESULT_DESC", out var description))
        {
            return description;
        }

        if (wup.Status.Value.TryGetValue("message", out var message))
        {
            return message;
        }

        return string.Join(", ", wup.Status.Value.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private static long NowMilliseconds() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static async Task WaitForTaskAsync(Task? task)
    {
        if (task is null)
        {
            return;
        }

        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void EmitChat(ChatMessage message)
    {
        _options.OnChat?.Invoke(message);
        ChatReceived?.Invoke(message);
    }

    private void EmitGift(GiftMessage message)
    {
        _options.OnGift?.Invoke(message);
        GiftReceived?.Invoke(message);
    }

    private void EmitUserEnter(UserEnterMessage message)
    {
        _options.OnUserEnter?.Invoke(message);
        UserEnterReceived?.Invoke(message);
    }

    private void EmitNobleRank(NobleRankMessage message)
    {
        _options.OnNobleRank?.Invoke(message);
        NobleRankReceived?.Invoke(message);
    }

    private void EmitNobleGuardNotice(NobleGuardNotice message)
    {
        _options.OnNobleGuardNotice?.Invoke(message);
        NobleGuardNoticeReceived?.Invoke(message);
    }

    private void EmitError(int type, string message, Exception? exception = null)
    {
        if (exception is null)
        {
            Log.Error("[Huya] 错误 type={Type}: {Message}", type, message);
        }
        else
        {
            Log.Error(exception, "[Huya] 错误 type={Type}: {Message}", type, message);
        }

        var error = new HuyaError(type, message, exception);
        _options.OnError?.Invoke(error);
        ErrorReceived?.Invoke(error);
    }

    private void EmitLog(string message)
    {
        Log.Information("[Huya] {Message}", message);
        _options.OnLog?.Invoke(message);
        LogReceived?.Invoke(message);
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed record HuyaRoomInfo(
        long PresenterUid,
        long LChannelId,
        long LSubChannelId,
        long Yyuid,
        string SGuid);

    private sealed record GiftInfo(string Name, string Icon, double Price);
}
