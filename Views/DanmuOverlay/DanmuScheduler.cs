using DanmuHelper.Models;

namespace DanmuHelper.Views.DanmuOverlay;

internal sealed class DanmuScheduler
{
    // 各队列上限，超限时丢最旧的一条
    private const int MaxRegularQueued = 80;
    private const int MaxEnterQueued = 10;
    private const int MaxNobleQueued = 25;

    // 公爵及以上聊天的等级门槛
    private const int NobleChatLevel = 4;

    private readonly Queue<DanmuLine> _regular = new();
    private readonly Queue<DanmuLine> _enter = new();
    private readonly Queue<DanmuLine> _noble = new();
    private readonly DateTime[] _laneFreeAt = new DateTime[DanmuLayout.RegularLaneCount];
    private DateTime _enterFreeAt;
    private DateTime _nobleFreeAt;
    private int _nextLane;

    /// <summary>是否还有弹幕在队列中等待出队。</summary>
    public bool HasPending => _regular.Count > 0 || _enter.Count > 0 || _noble.Count > 0;

    /// <summary>按消息类型分流到普通、进房或贵族队列，并丢弃超出上限的最旧消息。</summary>
    public void Enqueue(DanmuLine line)
    {
        Queue<DanmuLine> queue;
        int limit;

        if (line.Kind == DanmuLineKind.Enter)
        {
            queue = _enter;
            limit = MaxEnterQueued;
        }
        else if (line is { Kind: DanmuLineKind.Chat, NobleLevel: >= NobleChatLevel })
        {
            queue = _noble;
            limit = MaxNobleQueued;
        }
        else
        {
            queue = _regular;
            limit = MaxRegularQueued;
        }

        queue.Enqueue(line);
        while (queue.Count > limit)
        {
            queue.Dequeue();
        }
    }

    /// <summary>把等待中的弹幕放到空闲轨道；spawn 返回宽度，用于计算轨道下次可用的时间。</summary>
    public void Dispatch(DateTime now, double speed, DanmuLayout layout, Func<DanmuLine, int, double> spawn)
    {
        if (_enter.Count > 0 && now >= _enterFreeAt)
        {
            _enterFreeAt = now + OccupiedFor(spawn(_enter.Dequeue(), DanmuLayout.EnterLane), speed, layout);
        }

        if (_noble.Count > 0 && now >= _nobleFreeAt)
        {
            _nobleFreeAt = now + OccupiedFor(spawn(_noble.Dequeue(), DanmuLayout.NobleLane), speed, layout);
        }

        while (_regular.Count > 0)
        {
            var lane = FindFreeLane(now);
            if (lane < 0) break;

            _nextLane = (lane + 1) % DanmuLayout.RegularLaneCount;
            _laneFreeAt[lane] = now + OccupiedFor(spawn(_regular.Dequeue(), lane), speed, layout);
        }
    }

    /// <summary>从上次轮询位置开始找一条空闲的普通轨道，没有则返回 -1。</summary>
    private int FindFreeLane(DateTime now)
    {
        for (var offset = 0; offset < DanmuLayout.RegularLaneCount; offset++)
        {
            var index = (_nextLane + offset) % DanmuLayout.RegularLaneCount;
            if (_laneFreeAt[index] <= now)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>按弹幕宽度和当前速度计算轨道需要占用的时长。</summary>
    private static TimeSpan OccupiedFor(double width, double speed, DanmuLayout layout)
        => TimeSpan.FromSeconds((width + layout.LaneGap) / speed);

    /// <summary>清空所有队列和轨道冷却状态。</summary>
    public void Clear()
    {
        _regular.Clear();
        _enter.Clear();
        _noble.Clear();
        Array.Clear(_laneFreeAt, 0, _laneFreeAt.Length);
        _enterFreeAt = default;
        _nobleFreeAt = default;
        _nextLane = 0;
    }
}
