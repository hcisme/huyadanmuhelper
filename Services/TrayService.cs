using System.Runtime.InteropServices;
using WinForms = System.Windows.Forms;

namespace DanmuHelper.Services;

public sealed class TrayService
{
    private NotifyIcon? _notifyIcon;
    private readonly object _disposeLock = new();
    private bool _disposed;
    private Action<int, int>? _showMenuAt;

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    public void Initialize(string appName, Action<int, int> showMenuAt)
    {
        _showMenuAt = showMenuAt;

        var processPath = Environment.ProcessPath;
        Icon icon;
        try
        {
            icon = string.IsNullOrEmpty(processPath)
                ? SystemIcons.Application
                : Icon.ExtractAssociatedIcon(processPath) ?? SystemIcons.Application;
        }
        catch
        {
            icon = SystemIcons.Application;
        }

        _notifyIcon = new NotifyIcon
        {
            Icon = icon,
            Text = appName,
            Visible = true
        };

        _notifyIcon.MouseClick += OnMouseClick;
    }

    public void Dispose()
    {
        lock (_disposeLock)
        {
            if (_disposed) return;
            _disposed = true;
        }

        if (_notifyIcon is null) return;

        _notifyIcon.Visible = false;
        _notifyIcon.MouseClick -= OnMouseClick;
        _notifyIcon.Dispose();
        _notifyIcon = null;
    }

    private void OnMouseClick(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        if (_showMenuAt is null) return;

        if (GetCursorPos(out var point))
        {
            _showMenuAt(point.X, point.Y);
        }
    }
}