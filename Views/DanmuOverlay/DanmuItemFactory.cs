using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using DanmuHelper.Models;
using Brushes = Avalonia.Media.Brushes;
using Color = Avalonia.Media.Color;
using FontFamily = Avalonia.Media.FontFamily;

namespace DanmuHelper.Views.DanmuOverlay;

internal static class DanmuItemFactory
{
    private static readonly IBrush ChatNickBrush = new SolidColorBrush(Color.Parse("#7CD4FF"));
    private static readonly IBrush GiftNickBrush = new SolidColorBrush(Color.Parse("#FFD166"));
    private static readonly IBrush EnterNickBrush = new SolidColorBrush(Color.Parse("#8BE28B"));
    private static readonly IBrush NobleGuardBrush = new SolidColorBrush(Color.Parse("#D8B4FE"));
    private static readonly IBrush SystemNickBrush = new SolidColorBrush(Color.Parse("#C7C7C7"));
    private static readonly IBrush ContentBrush = Brushes.White;
    private static readonly IBrush NobleDarkTextBrush = new SolidColorBrush(Color.Parse("#1F1F1F"));
    private static readonly SolidColorBrush DefaultBubbleBrush = new(Color.Parse("#A6000000"));

    // 贵族等级兜底配色：1 剑士、2 骑士、3 领主、4 公爵、5 君王、6 帝皇、7 超神帝皇
    // 1-3 级服务端不下发背景色，使用图片取样的等级色；4/5 级优先使用服务端实测色
    private static readonly SolidColorBrush[] NobleBubbleBrushes =
    [
        new(Color.Parse("#CC95280C")),
        new(Color.Parse("#CC14CB36")),
        new(Color.Parse("#CC2067D8")),
        new(Color.Parse("#CCFF3434")),
        new(Color.Parse("#CC8145FF")),
        new(Color.Parse("#CCFF7A00")),
        new(Color.Parse("#CCFFC24A"))
    ];

    /// <summary>根据弹幕数据和界面缩放值创建一条带昵称、正文和气泡背景的控件。</summary>
    public static Border Create(DanmuLine line, double viewportWidth, double scale)
    {
        var fontSize = Math.Round(20 * scale, 1);
        var paddingX = Math.Round(10 * scale, 1);
        var paddingY = Math.Round(3 * scale, 1);
        var cornerRadius = Math.Round(6 * scale, 1);

        var text = new TextBlock
        {
            FontFamily = new FontFamily("Microsoft YaHei UI"),
            FontSize = fontSize,
            FontWeight = FontWeight.Bold,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxLines = 1,
            MaxWidth = Math.Max(200 * scale, viewportWidth * 0.65)
        };

        text.Inlines!.Add(new Run { Text = $"{line.NickName}：", Foreground = GetNickBrush(line) });
        text.Inlines!.Add(new Run { Text = NormalizeText(line.Text), Foreground = ContentBrush });

        return new Border
        {
            Background = GetBubbleBrush(line),
            CornerRadius = new CornerRadius(cornerRadius),
            Padding = new Thickness(paddingX, paddingY),
            Child = text
        };
    }

    /// <summary>贵族消息按气泡亮度选深色或白色昵称，其余消息按类型取色。</summary>
    private static IBrush GetNickBrush(DanmuLine line)
    {
        if (line.NobleLevel is >= 1 and <= 7)
        {
            return GetContrastBrush(GetBubbleColor(line));
        }

        return GetNickBrush(line.Kind);
    }

    /// <summary>返回各消息类型对应的昵称颜色。</summary>
    private static IBrush GetNickBrush(DanmuLineKind kind) => kind switch
    {
        DanmuLineKind.Gift => GiftNickBrush,
        DanmuLineKind.Enter => EnterNickBrush,
        DanmuLineKind.NobleGuard => NobleGuardBrush,
        DanmuLineKind.System => SystemNickBrush,
        _ => ChatNickBrush
    };

    /// <summary>返回气泡背景刷：服务端颜色优先，没有则按贵族等级取兜底色。</summary>
    private static IBrush GetBubbleBrush(DanmuLine line)
    {
        if (line.BackgroundColor is { } argb)
        {
            return new SolidColorBrush(Color.FromUInt32(argb));
        }

        return line.NobleLevel is >= 1 and <= 7
            ? NobleBubbleBrushes[line.NobleLevel - 1]
            : DefaultBubbleBrush;
    }

    /// <summary>返回气泡背景色，供昵称对比度计算使用。</summary>
    private static Color GetBubbleColor(DanmuLine line)
    {
        if (line.BackgroundColor is { } argb)
        {
            return Color.FromUInt32(argb);
        }

        return line.NobleLevel is >= 1 and <= 7
            ? NobleBubbleBrushes[line.NobleLevel - 1].Color
            : DefaultBubbleBrush.Color;
    }

    /// <summary>根据背景亮度选择深色或白色文字。</summary>
    private static IBrush GetContrastBrush(Color background)
    {
        var luminance = 0.2126 * ToLinear(background.R)
                        + 0.7152 * ToLinear(background.G)
                        + 0.0722 * ToLinear(background.B);
        return luminance > 0.3 ? NobleDarkTextBrush : Brushes.White;
    }

    /// <summary>把 sRGB 通道转换为线性亮度分量。</summary>
    private static double ToLinear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    /// <summary>把正文中的换行替换为空格，保证单行显示。</summary>
    private static string NormalizeText(string text) => text.Replace("\r", " ").Replace("\n", " ");
}