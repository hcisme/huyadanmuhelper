using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using DanmuHelper.Models;
using DanmuHelper.Services;

namespace DanmuHelper.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettingsService _settingsService;
    private readonly bool _initialized;

    public SettingsWindow() : this((Avalonia.Application.Current as App)?.SettingsService ?? new AppSettingsService())
    {
    }

    public SettingsWindow(AppSettingsService settingsService)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        InitializeComponent();
        FitToWorkingArea();
        Opened += (_, _) => FitToWorkingArea();

        var settings = settingsService.Settings;
        RoomIdBox.Text = settings.RoomId ?? string.Empty;
        
        SpeedSlider.Minimum = AppSettings.MinDanmakuSpeed;
        SpeedSlider.Maximum = AppSettings.MaxDanmakuSpeed;
        SpeedSlider.Value = settings.DanmakuSpeed;
        
        ScaleSlider.Minimum = AppSettings.MinDanmakuScale;
        ScaleSlider.Maximum = AppSettings.MaxDanmakuScale;
        ScaleSlider.Value = settings.DanmakuScale;

        OpacitySlider.Minimum = AppSettings.MinDanmakuOpacity;
        OpacitySlider.Maximum = AppSettings.MaxDanmakuOpacity;
        OpacitySlider.Value = settings.DanmakuOpacity;
        
        ShowChatToggle.IsChecked = settings.ShowChat;
        ShowGiftToggle.IsChecked = settings.ShowGift;
        ShowUserEnterToggle.IsChecked = settings.ShowUserEnter;
        ShowNobleGuardToggle.IsChecked = settings.ShowNobleGuard;
        ShowSystemToggle.IsChecked = settings.ShowSystem;

        _initialized = true;
        UpdateSpeedLabel(SpeedSlider.Value);
        UpdateScaleLabel(ScaleSlider.Value);
        UpdateOpacityLabel(OpacitySlider.Value);
    }

    private void FitToWorkingArea()
    {
        var screen = Screens.Primary;
        if (screen is null) return;

        var workingHeight = screen.WorkingArea.Height / screen.Scaling;
        MaxHeight = Math.Max(320, workingHeight - 40);
    }

    private void SpeedSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_initialized)
        {
            UpdateSpeedLabel(e.NewValue);
        }
    }

    private void UpdateSpeedLabel(double value)
    {
        SpeedValueText.Text = Math.Round(value).ToString("0");
    }

    private void ScaleSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_initialized)
        {
            UpdateScaleLabel(e.NewValue);
        }
    }

    private void UpdateScaleLabel(double value)
    {
        ScaleValueText.Text = Math.Round(value * 100).ToString("0") + "%";
    }

    private void OpacitySlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_initialized)
        {
            UpdateOpacityLabel(e.NewValue);
        }
    }

    private void UpdateOpacityLabel(double value)
    {
        OpacityValueText.Text = Math.Round(value * 100).ToString("0") + "%";
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Ok_Click(object? sender, RoutedEventArgs e)
    {
        var roomId = RoomIdBox.Text?.Trim();
        if (!string.IsNullOrEmpty(roomId) && !roomId.All(char.IsAsciiDigit))
        {
            ShowError("房间号只能是数字。");
            RoomIdBox.Focus();
            return;
        }

        var edited = new AppSettings
        {
            RoomId = roomId,
            DanmakuSpeed = SpeedSlider.Value,
            DanmakuScale = ScaleSlider.Value,
            DanmakuOpacity = OpacitySlider.Value,
            ShowChat = ShowChatToggle.IsChecked == true,
            ShowGift = ShowGiftToggle.IsChecked == true,
            ShowUserEnter = ShowUserEnterToggle.IsChecked == true,
            ShowNobleGuard = ShowNobleGuardToggle.IsChecked == true,
            ShowSystem = ShowSystemToggle.IsChecked == true
        };

        if (!_settingsService.TrySave(edited))
        {
            ShowError("保存配置失败，请检查配置文件是否可写后重试。");
            return;
        }

        (Avalonia.Application.Current as App)?.ApplySettings();
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.IsVisible = true;
    }
}
