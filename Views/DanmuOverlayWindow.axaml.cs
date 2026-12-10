using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Threading;
using DanmuHelper.Models;
using Brushes = Avalonia.Media.Brushes;
using Color = Avalonia.Media.Color;
using FontFamily = Avalonia.Media.FontFamily;
using Size = Avalonia.Size;

namespace DanmuHelper.Views;

public partial class DanmuOverlayWindow : Window
{
    private const int LaneCount = 5; // 普通弹幕轨道数，进房轨道单独一行
    private const double EnterLaneTop = 40; // 进房轨道顶部距窗口上沿（px）
    private const double LaneHeight = 38; // 单条轨道高度（px）
    private const double LaneSpacing = 8; // 相邻轨道垂直间距（px）
    private const double LaneStep = LaneHeight + LaneSpacing; // 相邻轨道顶部的垂直步长（px）
    private const double LaneTop = EnterLaneTop + LaneStep; // 第一条普通轨道的顶部偏移（px）
    private const double BandHeight = LaneTop + (LaneCount - 1) * LaneStep + LaneHeight; // 弹幕带总高度（px）
    public double Speed { get; set; } = AppSettings.DefaultDanmakuSpeed;
    private const double LaneGap = 24;
    private const double SpawnGap = 8;
    private const int MaxQueued = 100;
    private const int MaxEnterQueued = 20;
    private const int EnterLane = -1;

    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_TRANSPARENT = 0x00000020L;
    private const long WS_EX_LAYERED = 0x00080000L;
    private const long WS_EX_NOACTIVATE = 0x08000000L;
    private const long WS_EX_TOOLWINDOW = 0x00000080L;
    private const int SWP_NOSIZE = 0x0001;
    private const int SWP_NOMOVE = 0x0002;
    private const int SWP_NOACTIVATE = 0x0010;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    private static readonly IBrush ChatNickBrush = new SolidColorBrush(Color.Parse("#7CD4FF"));
    private static readonly IBrush GiftNickBrush = new SolidColorBrush(Color.Parse("#FFD166"));
    private static readonly IBrush EnterNickBrush = new SolidColorBrush(Color.Parse("#8BE28B"));
    private static readonly IBrush NobleGuardBrush = new SolidColorBrush(Color.Parse("#D8B4FE"));
    private static readonly IBrush SystemNickBrush = new SolidColorBrush(Color.Parse("#C7C7C7"));
    private static readonly IBrush ContentBrush = Brushes.White;

    private readonly Canvas _canvas;
    private readonly DispatcherTimer _hideTimer;
    private readonly List<MovingDanmaku> _moving = [];
    private readonly Queue<DanmuLine> _pending = new();
    private readonly Queue<DanmuLine> _pendingEnter = new();
    private readonly DateTime[] _laneFreeAt = new DateTime[LaneCount];
    private DateTime _enterFreeAt;
    private int _nextLane;
    private TimeSpan? _lastFrameTime;
    private bool _animationLoopRunning;

    private bool HasWork => _moving.Count > 0 || _pending.Count > 0 || _pendingEnter.Count > 0;

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static partial IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy,
        uint uFlags);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static partial IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    public DanmuOverlayWindow()
    {
        InitializeComponent();

        _canvas = this.FindControl<Canvas>("DanmakuCanvas")
                  ?? throw new InvalidOperationException("找不到控件: DanmakuCanvas");

        _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _hideTimer.Tick += (_, _) => HideWhenIdle();

        Opened += (_, _) => ApplyClickThrough();
    }

    public void WarmUp()
    {
        UpdateWindowBounds();
        Show();
        Hide();
    }

    public void Push(DanmuLine line)
    {
        _hideTimer.Stop();

        if (!IsVisible)
        {
            UpdateWindowBounds();
            Show();
        }

        var queue = line.Kind == DanmuLineKind.Enter ? _pendingEnter : _pending;
        var limit = line.Kind == DanmuLineKind.Enter ? MaxEnterQueued : MaxQueued;
        queue.Enqueue(line);
        while (queue.Count > limit)
        {
            queue.Dequeue();
        }

        TryDispatch();
        EnsureTopmost();
        StartAnimationLoop();
    }

    public void Clear()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Clear);
            return;
        }

        _hideTimer.Stop();
        _pending.Clear();
        _pendingEnter.Clear();

        foreach (var item in _moving)
        {
            _canvas.Children.Remove(item.Control);
        }

        _moving.Clear();
        Array.Clear(_laneFreeAt, 0, _laneFreeAt.Length);
        _enterFreeAt = default;
        _nextLane = 0;
        _lastFrameTime = null;
        Hide();
    }

    private void StartAnimationLoop()
    {
        if (_animationLoopRunning && IsVisible) return;

        _animationLoopRunning = true;
        _lastFrameTime = null;
        RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan timestamp)
    {
        if (!HasWork)
        {
            StopAnimationLoop();
            return;
        }

        var deltaSeconds = _lastFrameTime is { } last
            ? Math.Clamp((timestamp - last).TotalSeconds, 0, 0.1)
            : 0;
        _lastFrameTime = timestamp;

        for (var i = _moving.Count - 1; i >= 0; i--)
        {
            var item = _moving[i];
            item.X -= Speed * deltaSeconds;
            item.Transform.X = item.X;

            if (item.X + item.Width < 0)
            {
                _canvas.Children.Remove(item.Control);
                _moving.RemoveAt(i);
            }
        }

        TryDispatch();

        if (!HasWork)
        {
            StopAnimationLoop();
            return;
        }

        RequestAnimationFrame(OnAnimationFrame);
    }

    private void StopAnimationLoop()
    {
        _animationLoopRunning = false;
        _hideTimer.Start();
    }

    private void TryDispatch()
    {
        if (_pendingEnter.Count > 0 && DateTime.UtcNow >= _enterFreeAt)
        {
            Spawn(_pendingEnter.Dequeue(), EnterLane);
        }

        var now = DateTime.UtcNow;

        while (_pending.Count > 0)
        {
            var lane = -1;
            for (var offset = 0; offset < LaneCount; offset++)
            {
                var index = (_nextLane + offset) % LaneCount;
                if (_laneFreeAt[index] <= now)
                {
                    lane = index;
                    break;
                }
            }

            if (lane < 0) break;

            _nextLane = (lane + 1) % LaneCount;
            Spawn(_pending.Dequeue(), lane);
        }
    }

    private void Spawn(DanmuLine line, int lane)
    {
        var item = CreateItem(line);
        _canvas.Children.Add(item);
        item.Measure(Size.Infinity);

        var width = Math.Max(1, item.DesiredSize.Width);
        var canvasWidth = _canvas.Bounds.Width > 0 ? _canvas.Bounds.Width : Width;
        var startX = canvasWidth + SpawnGap;
        var transform = new TranslateTransform(startX, 0);

        item.RenderTransform = transform;
        Canvas.SetLeft(item, 0);
        Canvas.SetTop(item, lane == EnterLane ? EnterLaneTop : LaneTop + lane * LaneStep);

        _moving.Add(new MovingDanmaku { Control = item, Transform = transform, Width = width, X = startX });

        var freeAt = DateTime.UtcNow + TimeSpan.FromSeconds((width + LaneGap) / Speed);
        if (lane == EnterLane)
        {
            _enterFreeAt = freeAt;
        }
        else
        {
            _laneFreeAt[lane] = freeAt;
        }
    }

    private Border CreateItem(DanmuLine line)
    {
        var text = new TextBlock
        {
            FontFamily = new FontFamily("Microsoft YaHei UI"),
            FontSize = 20,
            FontWeight = FontWeight.Bold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
            MaxWidth = Math.Max(200, Width * 0.65)
        };

        text.Inlines!.Add(new Run { Text = $"{line.NickName}：", Foreground = GetNickBrush(line.Kind) });
        text.Inlines!.Add(new Run { Text = NormalizeText(line.Text), Foreground = ContentBrush });

        return new Border
        {
            Background = new SolidColorBrush(Color.Parse("#A6000000")),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(10, 3),
            Child = text
        };
    }

    private void HideWhenIdle()
    {
        _hideTimer.Stop();
        if (HasWork) return;
        
        _animationLoopRunning = false;
        Hide();
    }

    private void UpdateWindowBounds()
    {
        var screen = Screens.Primary;
        if (screen is null) return;

        var scaling = screen.Scaling;
        var area = screen.WorkingArea;

        Width = area.Width / scaling;
        Height = BandHeight;
        Position = new PixelPoint(area.X, area.Y);
    }

    private void ApplyClickThrough()
    {
        var handle = TryGetPlatformHandle();
        if (handle is null || handle.Handle == IntPtr.Zero) return;

        var style = GetWindowLongPtr(handle.Handle, GWL_EXSTYLE).ToInt64();
        style |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
        SetWindowLongPtr(handle.Handle, GWL_EXSTYLE, new IntPtr(style));

        EnsureTopmost();
    }

    private void EnsureTopmost()
    {
        var handle = TryGetPlatformHandle();
        if (handle is null || handle.Handle == IntPtr.Zero) return;

        SetWindowPos(handle.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    private static string NormalizeText(string text) => text.Replace("\r", " ").Replace("\n", " ");

    private static IBrush GetNickBrush(DanmuLineKind kind) => kind switch
    {
        DanmuLineKind.Gift => GiftNickBrush,
        DanmuLineKind.Enter => EnterNickBrush,
        DanmuLineKind.NobleGuard => NobleGuardBrush,
        DanmuLineKind.System => SystemNickBrush,
        _ => ChatNickBrush
    };

    private sealed class MovingDanmaku
    {
        public required Border Control { get; init; }

        public required TranslateTransform Transform { get; init; }

        public required double Width { get; init; }

        public double X { get; set; }
    }
}
