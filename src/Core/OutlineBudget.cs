namespace XaiverDraw.Core;

/// <summary>
/// Per-frame shared visual budget. A complete outline or an explicitly grouped
/// set is reserved at once. Once the prefix cannot fit, lower-priority contours
/// are omitted rather than fragmenting a ring, symbol, or party-wide set.
/// No encounter, target, timing or movement policy.
/// </summary>
public sealed class OutlineBudget
{
    public OutlineBudget(int limit=DrawEngine.MaxSegments)
    {
        if(limit<0||limit>DrawEngine.MaxSegments)throw new ArgumentOutOfRangeException(nameof(limit));
        Limit=limit;
    }
    public int Limit {get;}
    public int Used {get;private set;}
    public int Shown {get;private set;}
    public int Omitted {get;private set;}
    public int Remaining=>Limit-Used;
    public bool Blocked=>Omitted>0;
    // BMR is lower-priority than every independent native producer.
    public int BmrRemaining=>Blocked?0:Remaining;
    public string? Warning=>Blocked?$"本體輪廓省略 {Omitted} 個｜非安全判定":null;

    public bool TryReserve(int segments,int outlines=1)
    {
        // Empty/invalid geometry is not a budget omission.
        if(segments<=0||outlines<=0||outlines>segments)return false;
        if(Blocked||segments>Remaining)
        {
            Omitted+=outlines;
            return false;
        }
        Used+=segments;
        Shown+=outlines;
        return true;
    }
}
