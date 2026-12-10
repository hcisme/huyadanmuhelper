namespace DanmuHelper.Views.DanmuOverlay;

// 轨道布局：所有轨道高度、y 坐标和轨道索引都集中在这里。
internal static class DanmuLayout
{
    // 普通弹幕轨道数（进房和高贵族各占一行，不计入这里）
    public const int RegularLaneCount = 4;

    // 进房轨道顶部距窗口上沿（px）
    public const double EnterLaneTop = 40;

    // 单条轨道高度（px）
    public const double LaneHeight = 38;

    // 相邻轨道垂直间距（px）
    public const double LaneSpacing = 8;

    // 相邻轨道顶部的垂直步长（px）
    public const double LaneStep = LaneHeight + LaneSpacing;

    // 公爵及以上弹幕轨道顶部偏移（px）
    public const double NobleLaneTop = EnterLaneTop + LaneStep;

    // 第一条普通轨道的顶部偏移（px）
    public const double RegularLaneTop = NobleLaneTop + LaneStep;

    // 弹幕带总高度（px）
    public const double BandHeight = RegularLaneTop + (RegularLaneCount - 1) * LaneStep + LaneHeight;

    // 同轨两条弹幕之间预留的水平间距（px）
    public const double LaneGap = 24;

    // 弹幕从屏幕右侧进入时预留的距离（px）
    public const double SpawnGap = 8;

    // 进房轨道的哨兵索引
    public const int EnterLane = -1;

    // 公爵及以上轨道的哨兵索引
    public const int NobleLane = -2;

    /// <summary>把轨道索引换算成 Canvas 顶部坐标。</summary>
    public static double GetTop(int lane) => lane switch
    {
        EnterLane => EnterLaneTop,
        NobleLane => NobleLaneTop,
        _ => RegularLaneTop + lane * LaneStep
    };
}
