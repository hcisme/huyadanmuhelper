using System.Diagnostics;
using System.Text.Json;
using DanmuHelper.Constant;
using DanmuHelper.Models;

namespace DanmuHelper.Services;

public sealed class AppSettingsService
{
    public string SettingsDirectory { get; }

    public string SettingsPath { get; }

    public AppSettings Settings { get; private set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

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
                    Settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
                }
                catch (Exception ex)
                {
                    BackupBrokenSettings();
                    Debug.WriteLine($"[Settings] 读取失败，已重建默认配置: {ex.Message}");
                    Settings = new AppSettings();
                }
            }
            else
            {
                Settings = new AppSettings();
            }

            Settings.Normalize();
            Save();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Settings] 初始化失败: {ex.Message}");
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
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, JsonOptions));
            Settings = settings;
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Settings] 保存失败: {ex.Message}");
            return false;
        }
    }

    private void BackupBrokenSettings()
    {
        try
        {
            File.Copy(SettingsPath, SettingsPath + ".bad", overwrite: true);
        }
        catch
        {
            // ignored
        }
    }
}
