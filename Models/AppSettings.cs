namespace DanmuHelper.Models;

public sealed class AppSettings
{
    // 弹幕速度
    public const double DefaultDanmakuSpeed = 120;
    public const double MinDanmakuSpeed = 60;
    public const double MaxDanmakuSpeed = 240;

    // 弹幕缩放
    public const double DefaultDanmakuScale = 1.0;
    public const double MinDanmakuScale = 0.7;
    public const double MaxDanmakuScale = 1.3;

    public static double EffectiveDefaultDanmakuSpeed { get; } =
        Math.Clamp(DefaultDanmakuSpeed, MinDanmakuSpeed, MaxDanmakuSpeed);

    public string? RoomId { get; set; }

    public double DanmakuSpeed { get; set; } = EffectiveDefaultDanmakuSpeed;

    public double DanmakuScale { get; set; } = DefaultDanmakuScale;

    public bool ShowChat { get; set; } = true;

    public bool ShowGift { get; set; } = true;

    public bool ShowUserEnter { get; set; } = true;

    public bool ShowNobleGuard { get; set; } = true;

    public bool ShowSystem { get; set; } = true;

    public void Normalize()
    {
        DanmakuSpeed = Math.Clamp(DanmakuSpeed, MinDanmakuSpeed, MaxDanmakuSpeed);
        DanmakuScale = Math.Round(Math.Clamp(DanmakuScale, MinDanmakuScale, MaxDanmakuScale), 2);
        RoomId = string.IsNullOrWhiteSpace(RoomId) ? null : RoomId.Trim();
    }
}