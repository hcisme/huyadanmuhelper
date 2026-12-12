using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Transformation;
using Application = Avalonia.Application;

namespace DanmuHelper.Views;

public partial class TrayMenuWindow : Window
{
    private const int EdgeGap = 8;

    private static readonly TransformOperations HiddenTransform = TransformOperations.Parse("translateY(10px)");
    private static readonly TransformOperations VisibleTransform = TransformOperations.Parse("translateY(0px)");

    private readonly Border _mainBorder;
    private int _animationToken;
    private PixelPoint _anchor;
    private bool _pendingPosition;

    public TrayMenuWindow()
    {
        InitializeComponent();

        _mainBorder = this.FindControl<Border>("MainBorder")
                      ?? throw new InvalidOperationException("找不到控件: MainBorder");

        Deactivated += (_, _) => { _ = HideWithAnimation(); };
        SizeChanged += (_, _) => TryApplyPendingPosition();
    }

    public static TrayMenuWindow CreateWarmedUp()
    {
        var window = new TrayMenuWindow
        {
            ShowActivated = false,
            Position = new PixelPoint(-32000, -32000)
        };

        window.Show();
        window.Hide();
        return window;
    }

    public void ShowAtCursor(int x, int y)
    {
        _animationToken += 1;
        _mainBorder.Opacity = 0;
        _mainBorder.RenderTransform = HiddenTransform;

        _anchor = new PixelPoint(x, y);
        _pendingPosition = true;

        Position = _anchor;
        Topmost = false;
        Topmost = true;
        Show();
        Activate();

        TryApplyPendingPosition();
    }

    private void TryApplyPendingPosition()
    {
        if (!_pendingPosition) return;

        var size = ClientSize;
        if (size.Width < 1 || size.Height < 1) return;

        _pendingPosition = false;

        var screen = Screens.ScreenFromPoint(_anchor) ?? Screens.Primary;
        if (screen is null)
        {
            StartShowAnimation();
            return;
        }

        var menuWidth = Math.Max(1, (int)Math.Ceiling(size.Width * screen.Scaling));
        var menuHeight = Math.Max(1, (int)Math.Ceiling(size.Height * screen.Scaling));

        var working = screen.WorkingArea;
        var edge = GetTrayEdge(_anchor, working, screen.Bounds);

        var menuX = edge switch
        {
            TrayEdge.Top or TrayEdge.Bottom => _anchor.X - menuWidth + EdgeGap,
            TrayEdge.Left => working.X + EdgeGap,
            TrayEdge.Right => working.Right - menuWidth - EdgeGap,
            _ => _anchor.X
        };

        var menuY = edge switch
        {
            TrayEdge.Top => _anchor.Y + EdgeGap,
            TrayEdge.Bottom => _anchor.Y - menuHeight - EdgeGap,
            TrayEdge.Left or TrayEdge.Right => _anchor.Y - menuHeight / 2,
            _ => _anchor.Y
        };

        menuX = Math.Clamp(menuX, working.X, Math.Max(working.X, working.Right - menuWidth));
        menuY = Math.Clamp(menuY, screen.Bounds.Y, Math.Max(screen.Bounds.Y, screen.Bounds.Bottom - menuHeight));

        Position = new PixelPoint(menuX, menuY);
        StartShowAnimation();
    }

    private void StartShowAnimation()
    {
        _mainBorder.Opacity = 1;
        _mainBorder.RenderTransform = VisibleTransform;
    }

    private async Task HideWithAnimation()
    {
        _animationToken += 1;
        var currentToken = _animationToken;

        _mainBorder.Opacity = 0;
        _mainBorder.RenderTransform = HiddenTransform;

        await Task.Delay(100);

        if (_animationToken == currentToken) Hide();
    }

    private static TrayEdge GetTrayEdge(PixelPoint cursor, PixelRect working, PixelRect bounds)
    {
        if (cursor.Y >= working.Bottom) return TrayEdge.Bottom;
        if (cursor.Y < working.Y) return TrayEdge.Top;
        if (cursor.X < working.X) return TrayEdge.Left;
        if (cursor.X >= working.Right) return TrayEdge.Right;

        var top = Math.Abs(cursor.Y - bounds.Y);
        var bottom = Math.Abs(bounds.Bottom - cursor.Y);
        var left = Math.Abs(cursor.X - bounds.X);
        var right = Math.Abs(bounds.Right - cursor.X);
        var nearest = Math.Min(Math.Min(top, bottom), Math.Min(left, right));

        if (nearest == top) return TrayEdge.Top;
        if (nearest == bottom) return TrayEdge.Bottom;
        if (nearest == left) return TrayEdge.Left;
        return TrayEdge.Right;
    }

    private enum TrayEdge
    {
        Top,
        Bottom,
        Left,
        Right
    }

    private async void Exit_Click(object? sender, RoutedEventArgs e)
    {
        await HideWithAnimation();
        (Application.Current as App)?.ExitApplication();
    }

    private async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        await HideWithAnimation();
        (Application.Current as App)?.ShowSettings();
    }

    private async void Reload_Click(object? sender, RoutedEventArgs e)
    {
        await HideWithAnimation();
        (Application.Current as App)?.ReloadHuyaConnection();
    }
}
