using System.Diagnostics;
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
using Application = Avalonia.Application;

namespace DanmuHelper;

public partial class App : Application
{
    private static readonly TimeSpan EnterCooldown = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DanmuFlushInterval = TimeSpan.FromMilliseconds(33);
    private const int MaxPendingDanmu = 200;
    private const int DanmuFlushBatchSize = 16;

    private readonly AppSettingsService _settingsService = new();
    public AppSettingsService SettingsService => _settingsService;
    private readonly SemaphoreSlim _huyaSyncLock = new(1, 1);

    private TrayService? _trayService;
    private TrayMenuWindow? _trayMenuWindow;
    private SettingsWindow? _settingsWindow;
    private DanmuOverlayWindow? _danmuOverlay;
    private HuyaDanmuClient? _huyaClient;
    private string? _huyaRoomId;
    private DateTime _lastEnterShownAt;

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

        if (string.IsNullOrWhiteSpace(roomId))
        {
            Trace.WriteLine("[Huya] 未配置房间号，跳过连接");
            return;
        }

        var client = new HuyaDanmuClient(new HuyaDanmuOptions { RoomId = roomId });
        _huyaClient = client;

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
                ReportHuyaError(error.Message);
            }
        };

        try
        {
            await client.StartAsync();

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
                ReportHuyaError("连接未建立");
            }
        }
        catch (Exception ex)
        {
            ReportHuyaError($"启动失败: {ex.Message}");
        }
    }

    private void ReportHuyaError(string message)
    {
        // Trace.WriteLine($"[Huya] {message}");
        // Dispatcher.UIThread.Post(() => PushDanmu("虎牙", message, DanmuLineKind.System));
    }

    private void EnqueueDanmu(DanmuLine line)
    {
        if (!IsKindVisible(line.Kind)) return;

        _pendingDanmu.Writer.TryWrite(line);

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

            PushDanmu(line);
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
        (_danmuOverlay ??= new DanmuOverlayWindow()).Push(line);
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
        if (!await _huyaSyncLock.WaitAsync(0))
        {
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
        finally
        {
            _huyaSyncLock.Release();
        }
    }

    private async Task SyncHuyaClientWithSettingsAsync()
    {
        await _huyaSyncLock.WaitAsync();
        try
        {
            var desiredRoomId = string.IsNullOrWhiteSpace(_settingsService.Settings.RoomId)
                ? null
                : _settingsService.Settings.RoomId.Trim();

            if (desiredRoomId is null)
            {
                await StopHuyaClientAsync();
                _danmuOverlay?.Clear();
                return;
            }

            if (string.Equals(_huyaRoomId, desiredRoomId, StringComparison.Ordinal))
            {
                return;
            }

            await StopHuyaClientAsync();
            _danmuOverlay?.Clear();

            await StartHuyaClientAsync(desiredRoomId);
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

        try
        {
            await Task.WhenAny(client.DisposeAsync().AsTask(), Task.Delay(2000));
        }
        catch
        {
            // ignored
        }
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
