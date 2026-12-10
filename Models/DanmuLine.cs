namespace DanmuHelper.Models;

public enum DanmuLineKind
{
    Chat,
    Gift,
    Enter,
    NobleGuard,
    System
}

public sealed record DanmuLine(
    string NickName,
    string Text,
    DanmuLineKind Kind = DanmuLineKind.Chat,
    int NobleLevel = 0,
    uint? BackgroundColor = null
);