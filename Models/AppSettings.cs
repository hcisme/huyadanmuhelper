namespace DanmuHelper.Models;

public sealed class AppSettings
{
    public const double DefaultDanmakuSpeed = 120;
    public const double MinDanmakuSpeed = 60;
    public const double MaxDanmakuSpeed = 240;

    public static double EffectiveDefaultDanmakuSpeed { get; } =
        Math.Clamp(DefaultDanmakuSpeed, MinDanmakuSpeed, MaxDanmakuSpeed);

    public string? RoomId { get; set; }

    public double DanmakuSpeed { get; set; } = EffectiveDefaultDanmakuSpeed;

    public bool ShowChat { get; set; } = true;

    public bool ShowGift { get; set; } = true;

    public bool ShowUserEnter { get; set; } = true;

    public bool ShowNobleGuard { get; set; } = true;

    public bool ShowSystem { get; set; } = true;

    public void Normalize()
    {
        DanmakuSpeed = Math.Clamp(DanmakuSpeed, MinDanmakuSpeed, MaxDanmakuSpeed);
        RoomId = string.IsNullOrWhiteSpace(RoomId) ? null : RoomId.Trim();
    }
}
