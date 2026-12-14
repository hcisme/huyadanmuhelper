using System.Text;
using Avalonia;
using DanmuHelper.Utils;
using Serilog;

namespace DanmuHelper;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    private const string MutexName = @"Global\DanmuHelper.SingleInstance";
    private const string FallbackMutexName = @"Local\DanmuHelper.SingleInstance";

    private static Mutex? _singleInstanceMutex;

    [STAThread]
    public static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            LoggerManager.Initialize();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"日志初始化失败: {ex.Message}");
        }

        if (!TryAcquireSingleInstance())
        {
            Log.Warning("程序已经在运行中");
            LoggerManager.Close();
            return;
        }

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
            _singleInstanceMutex = null;
            Log.Information("程序退出");
            LoggerManager.Close();
        }
    }

    private static bool TryAcquireSingleInstance()
    {
        try
        {
            _singleInstanceMutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
            return createdNew;
        }
        catch (UnauthorizedAccessException)
        {
            // Some environments cannot create objects in the Global namespace.
            _singleInstanceMutex = new Mutex(initiallyOwned: true, FallbackMutexName, out var createdNew);
            return createdNew;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}