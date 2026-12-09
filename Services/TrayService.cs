using System.Runtime.InteropServices;
using WinForms = System.Windows.Forms;

namespace DanmuHelper.Services;

public sealed partial class TrayService
{
    private const string TrayIconResourceName = "DanmuHelper.Assets.tray.ico";

    private NotifyIcon? _notifyIcon;
    private readonly object _disposeLock = new();
    private bool _disposed;
    private Action<int, int>? _showMenuAt;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out NativePoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    public void Initialize(string appName, Action<int, int> showMenuAt)
    {
        _showMenuAt = showMenuAt;

        _notifyIcon = new NotifyIcon
        {
            Icon = LoadTrayIcon(),
            Text = appName,
            Visible = true
        };

        _notifyIcon.MouseClick += OnMouseClick;
    }

    private static Icon LoadTrayIcon()
    {
        try
        {
            using var stream = typeof(TrayService).Assembly.GetManifestResourceStream(TrayIconResourceName);
            if (stream is not null)
            {
                var size = WinForms.SystemInformation.SmallIconSize;
                return new Icon(stream, size.Width, size.Height);
            }
        }
        catch
        {
            // Fall back to the executable icon below.
        }

        var processPath = Environment.ProcessPath;
        try
        {
            return string.IsNullOrEmpty(processPath)
                ? SystemIcons.Application
                : Icon.ExtractAssociatedIcon(processPath) ?? SystemIcons.Application;
        }
        catch
        {
            return SystemIcons.Application;
        }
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
