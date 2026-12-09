using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Transformation;
using Application = Avalonia.Application;
using Size = Avalonia.Size;

namespace DanmuHelper.Views;

public partial class TrayMenuWindow : Window
{
    private const int EdgeGap = 8;

    private static readonly TransformOperations HiddenTransform = TransformOperations.Parse("translateY(10px)");
    private static readonly TransformOperations VisibleTransform = TransformOperations.Parse("translateY(0px)");

    private readonly Border _mainBorder;
    private int _animationToken;

    public TrayMenuWindow()
    {
        InitializeComponent();

        _mainBorder = this.FindControl<Border>("MainBorder")
                      ?? throw new InvalidOperationException("找不到控件: MainBorder");

        Deactivated += (_, _) => { _ = HideWithAnimation(); };
    }

    /// <summary>
    /// 预先创建并完成一次 Show/Hide，抵消首次弹出的创建与渲染开销，避免第一次右键明显卡顿。
    /// </summary>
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
        var cursor = new PixelPoint(x, y);
        var screen = Screens.ScreenFromPoint(cursor) ?? Screens.Primary;

        if (screen is null)
        {
            ShowWithAnimation(x, y);
            return;
        }

        ApplyTemplate();
        Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        var desired = DesiredSize;
        if (desired.Width <= 0 || desired.Height <= 0)
        {
            desired = Bounds.Size;
        }

        if (desired.Width <= 0 || desired.Height <= 0)
        {
            desired = new Size(120, 40);
        }

        var menuWidth = Math.Max(1, (int)Math.Ceiling(desired.Width * screen.Scaling));
        var menuHeight = Math.Max(1, (int)Math.Ceiling(desired.Height * screen.Scaling));

        var working = screen.WorkingArea;
        var edge = GetTrayEdge(cursor, working, screen.Bounds);

        var menuX = edge switch
        {
            TrayEdge.Top or TrayEdge.Bottom => cursor.X - menuWidth + EdgeGap,
            TrayEdge.Left => working.X + EdgeGap,
            TrayEdge.Right => working.Right - menuWidth - EdgeGap,
            _ => cursor.X
        };

        var menuY = edge switch
        {
            TrayEdge.Top => working.Y + EdgeGap,
            TrayEdge.Bottom => working.Bottom - menuHeight - EdgeGap,
            TrayEdge.Left or TrayEdge.Right => cursor.Y - menuHeight / 2,
            _ => cursor.Y
        };

        menuX = Math.Clamp(menuX, working.X, Math.Max(working.X, working.Right - menuWidth));
        menuY = Math.Clamp(menuY, working.Y, Math.Max(working.Y, working.Bottom - menuHeight));

        ShowWithAnimation(menuX, menuY);
    }

    public void ShowWithAnimation(int x, int y)
    {
        _animationToken += 1;

        _mainBorder.Opacity = 0;
        _mainBorder.RenderTransform = HiddenTransform;

        Position = new PixelPoint(x, y);
        Topmost = false;
        Topmost = true;
        Show();
        Activate();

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

        // 任务栏自动隐藏时，退化为判断最近的一条屏幕边缘。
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
}