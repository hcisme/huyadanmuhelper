namespace DanmuHelper.Views.DanmuOverlay;

// 轨道布局：以 100% 为基准，所有尺寸按 Scale 等比缩放。
internal readonly record struct DanmuLayout(double Scale)
{
    // 普通弹幕轨道数（进房和高贵族各占一行，不计入这里）
    public const int RegularLaneCount = 4;

    // 100% 缩放时的基准尺寸（px）
    private const double BaseEnterLaneTop = 40;
    private const double BaseLaneHeight = 38;
    private const double BaseLaneSpacing = 8;
    private const double BaseLaneGap = 24;
    private const double BaseSpawnGap = 8;

    // 进房轨道顶部距窗口上沿
    public double EnterLaneTop => BaseEnterLaneTop * Scale;

    // 单条轨道高度
    public double LaneHeight => BaseLaneHeight * Scale;

    // 相邻轨道垂直间距
    public double LaneSpacing => BaseLaneSpacing * Scale;

    // 相邻轨道顶部的垂直步长
    public double LaneStep => LaneHeight + LaneSpacing;

    // 公爵及以上弹幕轨道顶部偏移
    public double NobleLaneTop => EnterLaneTop + LaneStep;

    // 第一条普通轨道的顶部偏移
    public double RegularLaneTop => NobleLaneTop + LaneStep;

    // 弹幕带总高度
    public double BandHeight => RegularLaneTop + (RegularLaneCount - 1) * LaneStep + LaneHeight;

    // 同轨两条弹幕之间预留的水平间距
    public double LaneGap => BaseLaneGap * Scale;

    // 弹幕从屏幕右侧进入时预留的距离
    public double SpawnGap => BaseSpawnGap * Scale;

    // 进房轨道的哨兵索引
    public const int EnterLane = -1;

    // 公爵及以上轨道的哨兵索引
    public const int NobleLane = -2;

    /// <summary>把轨道索引换算成 Canvas 顶部坐标。</summary>
    public double GetTop(int lane) => lane switch
    {
        EnterLane => EnterLaneTop,
        NobleLane => NobleLaneTop,
        _ => RegularLaneTop + lane * LaneStep
    };
}
