using System.Reflection;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using DanmuHelper.Constant;
using DanmuHelper.Services;
using DanmuHelper.Views;
using Application = Avalonia.Application;

namespace DanmuHelper;

public partial class App : Application
{
    private TrayService? _trayService;
    private TrayMenuWindow? _trayMenuWindow;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var appName = Assembly.GetExecutingAssembly().GetName().Name ?? AppConstant.AppName;
            _trayService = new TrayService();
            _trayService.Initialize(appName, ShowTrayMenu);
            AppDomain.CurrentDomain.ProcessExit += (_, _) => _trayService?.Dispose();

            _trayMenuWindow = TrayMenuWindow.CreateWarmedUp();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ShowTrayMenu(int x, int y)
    {
        (_trayMenuWindow ??= new TrayMenuWindow()).ShowAtCursor(x, y);
    }

    public void ExitApplication()
    {
        _trayService?.Dispose();
        _trayService = null;

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}