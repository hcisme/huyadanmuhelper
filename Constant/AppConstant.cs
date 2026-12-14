namespace DanmuHelper.Constant;

public static class AppConstant
{
    public const string AppName = "DanmuHelper";
    public const string SettingFilename = "settings.json";
    
    private const string LogsDirectoryName = "logs";
    private const string LogFileName = "app_log.txt";
    private static string LocalDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        AppName
    );
    
    public static string LogsDirectory { get; } = Path.Combine(LocalDataDirectory, LogsDirectoryName);

    public static string LogFilePath { get; } = Path.Combine(LogsDirectory, LogFileName);
}