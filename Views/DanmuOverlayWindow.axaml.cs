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
    private static readonly SolidColorBrush DefaultBubbleBrush = new(Color.Parse("#A6000000"));
    private static readonly IBrush NobleDarkTextBrush = new SolidColorBrush(Color.Parse("#1F1F1F"));

    // 贵族等级兜底配色：1 剑士、2 骑士、3 领主、4 公爵、5 君王、6 帝皇、7 超神帝皇
    // 1-3 级服务端不下发背景色，使用图片取样的等级色；4/5 级优先使用服务端实测色
    private static readonly SolidColorBrush[] NobleBubbleBrushes =
    [
        new SolidColorBrush(Color.Parse("#CC95280C")),
        new SolidColorBrush(Color.Parse("#CC14CB36")),
        new SolidColorBrush(Color.Parse("#CC2067D8")),
        new SolidColorBrush(Color.Parse("#CCFF3434")),
        new SolidColorBrush(Color.Parse("#CC8145FF")),
        new SolidColorBrush(Color.Parse("#CCFF7A00")),
        new SolidColorBrush(Color.Parse("#CCFFC24A"))
    ];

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

        text.Inlines!.Add(new Run { Text = $"{line.NickName}：", Foreground = GetNickBrush(line) });
        text.Inlines!.Add(new Run { Text = NormalizeText(line.Text), Foreground = ContentBrush });

        return new Border
        {
            Background = GetBubbleBrush(line),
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

    private static IBrush GetNickBrush(DanmuLine line)
    {
        if (line is { Kind: DanmuLineKind.Chat, NobleLevel: >= 1 and <= 7 })
        {
            return GetContrastBrush(GetBubbleColor(line));
        }

        return GetNickBrush(line.Kind);
    }

    private static IBrush GetNickBrush(DanmuLineKind kind) => kind switch
    {
        DanmuLineKind.Gift => GiftNickBrush,
        DanmuLineKind.Enter => EnterNickBrush,
        DanmuLineKind.NobleGuard => NobleGuardBrush,
        DanmuLineKind.System => SystemNickBrush,
        _ => ChatNickBrush
    };

    private static IBrush GetBubbleBrush(DanmuLine line)
    {
        if (line.BackgroundColor is { } argb)
        {
            return new SolidColorBrush(Color.FromUInt32(argb));
        }

        return line.NobleLevel is >= 1 and <= 7
            ? NobleBubbleBrushes[line.NobleLevel - 1]
            : DefaultBubbleBrush;
    }

    private static Color GetBubbleColor(DanmuLine line)
    {
        if (line.BackgroundColor is { } argb)
        {
            return Color.FromUInt32(argb);
        }

        return line.NobleLevel is >= 1 and <= 7
            ? NobleBubbleBrushes[line.NobleLevel - 1].Color
            : DefaultBubbleBrush.Color;
    }

    private static IBrush GetContrastBrush(Color background)
    {
        var luminance = 0.2126 * ToLinear(background.R)
                        + 0.7152 * ToLinear(background.G)
                        + 0.0722 * ToLinear(background.B);
        return luminance > 0.3 ? NobleDarkTextBrush : Brushes.White;
    }

    private static double ToLinear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private sealed class MovingDanmaku
    {
        public required Border Control { get; init; }

        public required TranslateTransform Transform { get; init; }

        public required double Width { get; init; }

        public double X { get; set; }
    }
}
