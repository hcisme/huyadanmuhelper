using System.Reflection;
using System.Threading.Channels;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using DanmuHelper.Constant;
using DanmuHelper.Models;
using DanmuHelper.Protocol;
using DanmuHelper.Services;
using DanmuHelper.Views;
using Serilog;
using Application = Avalonia.Application;

namespace DanmuHelper;

public partial class App : Application
{
    private static readonly TimeSpan EnterCooldown = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DanmuFlushInterval = TimeSpan.FromMilliseconds(33);
    private static readonly TimeSpan InitialReconnectDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxReconnectDelay = TimeSpan.FromSeconds(30);
    private const int MaxPendingDanmu = 200;
    private const int DanmuFlushBatchSize = 16;

    private readonly AppSettingsService _settingsService = new();
    public AppSettingsService SettingsService => _settingsService;
    private readonly SemaphoreSlim _huyaSyncLock = new(1, 1);
    private readonly CancellationTokenSource _appLifetimeCts = new();

    private TrayService? _trayService;
    private TrayMenuWindow? _trayMenuWindow;
    private SettingsWindow? _settingsWindow;
    private DanmuOverlayWindow? _danmuOverlay;
    private HuyaDanmuClient? _huyaClient;
    private string? _huyaRoomId;
    private DateTime _lastEnterShownAt;
    private int _autoReconnectRunning;
    private int _exiting;

    private readonly Channel<DanmuLine> _pendingDanmu = Channel.CreateBounded<DanmuLine>(
        new BoundedChannelOptions(MaxPendingDanmu)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        }
    );

    private DispatcherTimer? _danmuFlushTimer;
    private int _flushScheduled;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            _settingsService.Load();

            _trayService = new TrayService();
            _trayService.Initialize(
                Assembly.GetExecutingAssembly().GetName().Name ?? AppConstant.AppName,
                ShowTrayMenu
            );
            AppDomain.CurrentDomain.ProcessExit += (_, _) => _trayService?.Dispose();

            _trayMenuWindow = TrayMenuWindow.CreateWarmedUp();

            _danmuOverlay = new DanmuOverlayWindow
            {
                Speed = _settingsService.Settings.DanmakuSpeed,
                Scale = _settingsService.Settings.DanmakuScale,
                Opacity = _settingsService.Settings.DanmakuOpacity
            };
            _danmuOverlay.WarmUp();

            _danmuFlushTimer = new DispatcherTimer { Interval = DanmuFlushInterval };
            _danmuFlushTimer.Tick += (_, _) => FlushPendingDanmu();

            _ = StartHuyaClientAsync(_settingsService.Settings.RoomId);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task StartHuyaClientAsync(string? roomId, bool showConnectedNotice = true)
    {
        roomId = string.IsNullOrWhiteSpace(roomId) ? null : roomId.Trim();
        _huyaRoomId = roomId;
        _lastEnterShownAt = default;

        Log.Information("[Huya] 启动弹幕客户端，房间={RoomId}", roomId ?? "(未配置)");

        if (string.IsNullOrWhiteSpace(roomId))
        {
            Log.Information("[Huya] 未配置房间号，跳过连接");
            return;
        }

        var client = new HuyaDanmuClient(new HuyaDanmuOptions { RoomId = roomId });
        _huyaClient = client;
        Log.Information("[Huya] 已创建客户端，房间={RoomId}", roomId);

        client.ChatReceived += message =>
        {
            if (!ReferenceEquals(_huyaClient, client)) return;
            var background = message.UseGroundColor
                ? ToArgb(message.GroundColor, message.GroundAlpha)
                : null;
            EnqueueDanmu(new DanmuLine(
                message.NickName,
                message.Text,
                DanmuLineKind.Chat,
                message.NobleLevel,
                background));
        };

        client.GiftReceived += message =>
        {
            if (!ReferenceEquals(_huyaClient, client)) return;

            var giftName = string.IsNullOrWhiteSpace(message.GiftName) ? "礼物" : message.GiftName;
            var text = $"送出 {giftName} x{message.GiftCount}";
            EnqueueDanmu(new DanmuLine(message.NickName, text, DanmuLineKind.Gift));
        };

        client.UserEnterReceived += message =>
        {
            if (!ReferenceEquals(_huyaClient, client)) return;

            var now = DateTime.UtcNow;
            if (now - _lastEnterShownAt < EnterCooldown) return;
            _lastEnterShownAt = now;

            EnqueueDanmu(new DanmuLine(
                message.NickName,
                "进入了直播间",
                DanmuLineKind.Enter,
                message.NobleLevel));
        };

        client.NobleGuardNoticeReceived += message =>
        {
            if (!ReferenceEquals(_huyaClient, client)) return;

            var text = string.IsNullOrWhiteSpace(message.Text) ? "开通了守护" : message.Text;
            EnqueueDanmu(new DanmuLine(message.NickName, text, DanmuLineKind.NobleGuard));
        };

        client.ErrorReceived += error =>
        {
            if (ReferenceEquals(_huyaClient, client))
            {
                ReportHuyaError(error.Message, error.Exception);
            }
        };

        client.ConnectionLost += () => OnHuyaConnectionLost(client);

        try
        {
            await client.StartAsync();

            Log.Information(
                "[Huya] 启动流程结束，房间={RoomId}, 已连接={IsConnected}",
                roomId,
                client.IsConnected);

            if (!ReferenceEquals(_huyaClient, client)) return;

            if (client.IsConnected)
            {
                if (showConnectedNotice)
                {
                    Dispatcher.UIThread.Post(() => PushDanmu("虎牙", $"{roomId} 已连接", DanmuLineKind.System));
                }
            }
            else
            {
                Log.Warning("[Huya] 连接未建立，房间={RoomId}，将自动重试", roomId);
                ReportHuyaError("连接未建立");
                ScheduleAutoReconnect();
            }
        }
        catch (Exception ex)
        {
            ReportHuyaError($"启动失败: {ex.Message}", ex);

            try
            {
                await client.DisposeAsync();
            }
            catch (Exception cleanupEx)
            {
                Log.Warning(cleanupEx, "[Huya] 清理启动失败的客户端时发生异常");
            }

            ScheduleAutoReconnect();
        }
    }

    private void OnHuyaConnectionLost(HuyaDanmuClient client)
    {
        if (Volatile.Read(ref _exiting) != 0) return;
        if (!ReferenceEquals(_huyaClient, client)) return;

        Log.Warning("[Huya] 检测到连接意外断开: room={RoomId}", _huyaRoomId);
        ScheduleAutoReconnect();
    }

    private void ScheduleAutoReconnect()
    {
        if (Volatile.Read(ref _exiting) != 0) return;
        if (GetConfiguredRoomId() is null) return;

        var client = _huyaClient;
        if (client is null || client.IsConnected) return;
        if (Interlocked.CompareExchange(ref _autoReconnectRunning, 1, 0) != 0) return;

        _ = AutoReconnectLoopAsync();
    }

    private async Task AutoReconnectLoopAsync()
    {
        var delay = InitialReconnectDelay;

        try
        {
            while (Volatile.Read(ref _exiting) == 0)
            {
                var current = _huyaClient;
                if (current is null)
                {
                    Log.Information("[Huya] 没有活动客户端，结束自动重连");
                    return;
                }

                if (current.IsConnected)
                {
                    Log.Information("[Huya] 连接已恢复，结束自动重连");
                    return;
                }

                var roomId = GetConfiguredRoomId();
                if (roomId is null)
                {
                    Log.Information("[Huya] 房间号为空，结束自动重连");
                    return;
                }

                Log.Warning(
                    "[Huya] 连接不可用，{DelaySeconds} 秒后自动重连: room={RoomId}",
                    (int)delay.TotalSeconds,
                    roomId);

                await Task.Delay(delay, _appLifetimeCts.Token).ConfigureAwait(false);
                await _huyaSyncLock.WaitAsync(_appLifetimeCts.Token).ConfigureAwait(false);
                try
                {
                    if (Volatile.Read(ref _exiting) != 0) return;

                    var desiredRoomId = GetConfiguredRoomId();
                    if (desiredRoomId is null) return;
                    if (_huyaClient?.IsConnected == true) return;

                    Log.Information("[Huya] 正在自动重连: room={RoomId}", desiredRoomId);
                    await StopHuyaClientAsync().ConfigureAwait(false);
                    Dispatcher.UIThread.Post(() => _danmuOverlay?.Clear());
                    await StartHuyaClientAsync(desiredRoomId, showConnectedNotice: false).ConfigureAwait(false);
                }
                finally
                {
                    _huyaSyncLock.Release();
                }

                if (_huyaClient?.IsConnected == true)
                {
                    Log.Information("[Huya] 自动重连成功: room={RoomId}", roomId);
                    return;
                }

                delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, MaxReconnectDelay.TotalSeconds));
            }
        }
        catch (OperationCanceledException)
        {
            Log.Information("[Huya] 自动重连已取消");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Huya] 自动重连失败");
        }
        finally
        {
            Interlocked.Exchange(ref _autoReconnectRunning, 0);

            if (Volatile.Read(ref _exiting) == 0 &&
                GetConfiguredRoomId() is not null &&
                _huyaClient is { IsConnected: false })
            {
                ScheduleAutoReconnect();
            }
        }
    }

    private string? GetConfiguredRoomId()
    {
        var roomId = _settingsService.Settings.RoomId;
        return string.IsNullOrWhiteSpace(roomId) ? null : roomId.Trim();
    }

    private void ReportHuyaError(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            Log.Error("[Huya] {Message}", message);
        }
        else
        {
            Log.Error(exception, "[Huya] {Message}", message);
        }
    }

    private void EnqueueDanmu(DanmuLine line)
    {
        if (!IsKindVisible(line.Kind)) return;

        if (!_pendingDanmu.Writer.TryWrite(line))
        {
            Log.Warning("[Danmu] 待显示队列写入失败，消息被丢弃: kind={Kind}, nick={NickName}", line.Kind, line.NickName);
            return;
        }

        if (Interlocked.Exchange(ref _flushScheduled, 1) == 0)
        {
            Dispatcher.UIThread.Post(StartFlushTimer, DispatcherPriority.Background);
        }
    }

    private void StartFlushTimer()
    {
        _danmuFlushTimer?.Start();
    }

    private void FlushPendingDanmu()
    {
        for (var i = 0; i < DanmuFlushBatchSize; i++)
        {
            if (!_pendingDanmu.Reader.TryRead(out var line))
            {
                break;
            }

            try
            {
                PushDanmu(line);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "[Danmu] 显示弹幕失败: kind={Kind}, nick={NickName}", line.Kind, line.NickName);
            }
        }

        if (_pendingDanmu.Reader.TryPeek(out _)) return;

        _danmuFlushTimer?.Stop();
        Volatile.Write(ref _flushScheduled, 0);

        if (_pendingDanmu.Reader.TryPeek(out _) &&
            Interlocked.Exchange(ref _flushScheduled, 1) == 0)
        {
            Dispatcher.UIThread.Post(StartFlushTimer, DispatcherPriority.Background);
        }
    }

    private void ClearPendingDanmu()
    {
        while (_pendingDanmu.Reader.TryRead(out _))
        {
        }
    }

    private void PushDanmu(
        string nickName,
        string text,
        DanmuLineKind kind = DanmuLineKind.Chat,
        int nobleLevel = 0,
        uint? backgroundColor = null)
    {
        PushDanmu(new DanmuLine(nickName, text, kind, nobleLevel, backgroundColor));
    }

    private void PushDanmu(DanmuLine line)
    {
        if (!IsKindVisible(line.Kind)) return;

        try
        {
            (_danmuOverlay ??= new DanmuOverlayWindow()).Push(line);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Danmu] 弹幕浮层处理失败: kind={Kind}, nick={NickName}", line.Kind, line.NickName);
        }
    }

    private static uint? ToArgb(int rgb, int alphaPercent)
    {
        if (rgb < 0) return null;

        var alpha = (uint)Math.Clamp(alphaPercent, 0, 100) * 255u / 100u;
        return (alpha << 24) | ((uint)rgb & 0xFFFFFFu);
    }

    public void ApplySettings()
    {
        _danmuOverlay?.Speed = _settingsService.Settings.DanmakuSpeed;
        _danmuOverlay?.Scale = _settingsService.Settings.DanmakuScale;
        _danmuOverlay?.Opacity = _settingsService.Settings.DanmakuOpacity;
        _ = SyncHuyaClientWithSettingsAsync();
    }

    public void ShowSettings()
    {
        if (_settingsWindow is { } existing)
        {
            existing.Show();
            existing.Activate();
            return;
        }

        var window = new SettingsWindow(_settingsService);
        _settingsWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_settingsWindow, window))
            {
                _settingsWindow = null;
            }
        };

        window.Show();
        window.Activate();
    }

    public void ReloadHuyaConnection()
    {
        _ = ReloadHuyaConnectionAsync();
    }

    private async Task ReloadHuyaConnectionAsync()
    {
        Log.Information("[Huya] 收到手动重连请求");

        if (!await _huyaSyncLock.WaitAsync(0))
        {
            Log.Warning("[Huya] 手动重连被跳过：已有连接切换任务在执行");
            return;
        }

        try
        {
            var roomId = string.IsNullOrWhiteSpace(_settingsService.Settings.RoomId)
                ? null
                : _settingsService.Settings.RoomId.Trim();

            if (roomId is null)
            {
                return;
            }

            await StopHuyaClientAsync();
            _danmuOverlay?.Clear();

            await StartHuyaClientAsync(roomId);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Huya] 手动重连失败");
        }
        finally
        {
            _huyaSyncLock.Release();
        }
    }

    private async Task SyncHuyaClientWithSettingsAsync()
    {
        Log.Information("[Huya] 正在根据设置同步连接");
        await _huyaSyncLock.WaitAsync();
        try
        {
            var desiredRoomId = string.IsNullOrWhiteSpace(_settingsService.Settings.RoomId)
                ? null
                : _settingsService.Settings.RoomId.Trim();

            if (desiredRoomId is null)
            {
                Log.Information("[Huya] 房间号为空，停止连接并清空弹幕");
                await StopHuyaClientAsync();
                _danmuOverlay?.Clear();
                return;
            }

            var sameRoom = string.Equals(_huyaRoomId, desiredRoomId, StringComparison.Ordinal);
            if (sameRoom && _huyaClient?.IsConnected == true)
            {
                Log.Information("[Huya] 房间号未变化，保持当前连接: {RoomId}", desiredRoomId);
                return;
            }

            if (sameRoom)
            {
                Log.Warning("[Huya] 房间号未变化但连接不可用，重新连接: {RoomId}", desiredRoomId);
            }
            else
            {
                Log.Information("[Huya] 房间号变更: {OldRoomId} -> {NewRoomId}", _huyaRoomId, desiredRoomId);
            }

            await StopHuyaClientAsync();
            _danmuOverlay?.Clear();

            await StartHuyaClientAsync(desiredRoomId);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Huya] 应用设置后同步连接失败");
        }
        finally
        {
            _huyaSyncLock.Release();
        }
    }

    private async Task StopHuyaClientAsync()
    {
        var client = _huyaClient;
        _huyaClient = null;
        _huyaRoomId = null;
        ClearPendingDanmu();

        if (client is null)
        {
            return;
        }

        Log.Information("[Huya] 正在停止旧连接");
        try
        {
            await Task.WhenAny(client.DisposeAsync().AsTask(), Task.Delay(2000));
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[Huya] 停止旧连接时发生异常");
        }
        Log.Information("[Huya] 旧连接已停止");
    }

    private bool IsKindVisible(DanmuLineKind kind) => kind switch
    {
        DanmuLineKind.Chat => _settingsService.Settings.ShowChat,
        DanmuLineKind.Gift => _settingsService.Settings.ShowGift,
        DanmuLineKind.Enter => _settingsService.Settings.ShowUserEnter,
        DanmuLineKind.NobleGuard => _settingsService.Settings.ShowNobleGuard,
        DanmuLineKind.System => _settingsService.Settings.ShowSystem,
        _ => true
    };

    private void ShowTrayMenu(int x, int y)
    {
        (_trayMenuWindow ??= new TrayMenuWindow()).ShowAtCursor(x, y);
    }

    public async void ExitApplication()
    {
        if (Interlocked.Exchange(ref _exiting, 1) != 0) return;

        Log.Information("收到退出请求，取消自动重连");
        _appLifetimeCts.Cancel();

        _danmuFlushTimer?.Stop();
        _trayService?.Dispose();
        _trayService = null;

        await StopHuyaClientAsync();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
