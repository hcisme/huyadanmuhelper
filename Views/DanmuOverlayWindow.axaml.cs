using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using DanmuHelper.Models;
using DanmuHelper.Views.DanmuOverlay;
using OverlayWindowInterop = DanmuHelper.Views.DanmuOverlay.OverlayWindowInterop;
using Size = Avalonia.Size;

namespace DanmuHelper.Views;

public partial class DanmuOverlayWindow : Window
{
    private readonly Canvas _canvas;
    private readonly DispatcherTimer _hideTimer;
    private readonly DanmuScheduler _scheduler = new();
    private readonly List<MovingDanmaku> _moving = [];
    private TimeSpan? _lastFrameTime;
    private bool _animationLoopRunning;

    public double Speed { get; set; } = AppSettings.EffectiveDefaultDanmakuSpeed;

    private bool HasWork => _moving.Count > 0 || _scheduler.HasPending;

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

        _scheduler.Enqueue(line);
        _scheduler.Dispatch(DateTime.UtcNow, Speed, Spawn);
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
        _scheduler.Clear();

        foreach (var item in _moving)
        {
            _canvas.Children.Remove(item.Control);
        }

        _moving.Clear();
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

        MoveItems(deltaSeconds);
        _scheduler.Dispatch(DateTime.UtcNow, Speed, Spawn);

        if (!HasWork)
        {
            StopAnimationLoop();
            return;
        }

        RequestAnimationFrame(OnAnimationFrame);
    }

    private void MoveItems(double deltaSeconds)
    {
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
    }

    private void StopAnimationLoop()
    {
        _animationLoopRunning = false;
        _hideTimer.Start();
    }

    private double Spawn(DanmuLine line, int lane)
    {
        var item = DanmuItemFactory.Create(line, Width);
        _canvas.Children.Add(item);
        item.Measure(Size.Infinity);

        var width = Math.Max(1, item.DesiredSize.Width);
        var canvasWidth = _canvas.Bounds.Width > 0 ? _canvas.Bounds.Width : Width;
        var startX = canvasWidth + DanmuLayout.SpawnGap;
        var transform = new TranslateTransform(startX, 0);

        item.RenderTransform = transform;
        Canvas.SetLeft(item, 0);
        Canvas.SetTop(item, DanmuLayout.GetTop(lane));

        _moving.Add(new MovingDanmaku { Control = item, Transform = transform, Width = width, X = startX });
        return width;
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
        Height = DanmuLayout.BandHeight;
        Position = new PixelPoint(area.X, area.Y);
    }

    private void ApplyClickThrough()
    {
        var handle = TryGetPlatformHandle();
        if (handle is null || handle.Handle == IntPtr.Zero) return;

        OverlayWindowInterop.ApplyClickThrough(handle.Handle);
        EnsureTopmost();
    }

    private void EnsureTopmost()
    {
        var handle = TryGetPlatformHandle();
        if (handle is null || handle.Handle == IntPtr.Zero) return;

        OverlayWindowInterop.EnsureTopmost(handle.Handle);
    }

    private sealed class MovingDanmaku
    {
        public required Border Control { get; init; }

        public required TranslateTransform Transform { get; init; }

        public required double Width { get; init; }

        public double X { get; set; }
    }
}
