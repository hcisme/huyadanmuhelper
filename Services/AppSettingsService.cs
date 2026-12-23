using System.Text.Json;
using DanmuHelper.Constant;
using DanmuHelper.Models;
using Serilog;

namespace DanmuHelper.Services;

public sealed class AppSettingsService
{
    public string SettingsDirectory { get; }

    public string SettingsPath { get; }

    public AppSettings Settings { get; private set; } = new();

    public AppSettingsService()
    {
        SettingsDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            AppConstant.AppName
        );
        SettingsPath = Path.Combine(SettingsDirectory, AppConstant.SettingFilename);
    }

    public void Load()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);

            if (File.Exists(SettingsPath))
            {
                try
                {
                    var json = File.ReadAllText(SettingsPath);
                    Settings = JsonSerializer.Deserialize(json, AppSettingsJsonContext.Default.AppSettings)
                               ?? new AppSettings();
                }
                catch (Exception ex)
                {
                    BackupBrokenSettings();
                    Log.Warning(ex, "[Settings] 读取配置失败，已备份并重建默认配置: {SettingsPath}", SettingsPath);
                    Settings = new AppSettings();
                }
            }
            else
            {
                Log.Information("[Settings] 配置文件不存在，使用默认配置");
                Settings = new AppSettings();
            }

            Settings.Normalize();
            Save();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Settings] 配置初始化失败，使用内存中的默认配置: {SettingsPath}", SettingsPath);
            Settings = new AppSettings();
            Settings.Normalize();
        }
    }

    public bool Save()
    {
        return TrySave(Settings);
    }

    public bool TrySave(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Normalize();

        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            File.WriteAllText(
                SettingsPath,
                JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings)
            );
            Settings = settings;
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[Settings] 配置保存失败: {SettingsPath}", SettingsPath);
            return false;
        }
    }

    private void BackupBrokenSettings()
    {
        try
        {
            File.Copy(SettingsPath, SettingsPath + ".bad", overwrite: true);
            Log.Warning("[Settings] 损坏的配置已备份: {BackupPath}", SettingsPath + ".bad");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "[Settings] 备份损坏配置失败: {SettingsPath}", SettingsPath);
        }
    }
}