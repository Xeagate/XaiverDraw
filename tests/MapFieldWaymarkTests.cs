using System.Numerics;
using XaiverDraw.Core;

static class MapFieldWaymarkTests
{
    public static void Run(Action<bool,string> check)
    {
        var map=new MapIdentity(733,1);var other=new MapIdentity(733,2);
        check(MapFieldWaymarks.SameContext(true,map,map),"field marker same current territory/map");
        check(!MapFieldWaymarks.SameContext(false,map,map)&&!MapFieldWaymarks.SameContext(true,map,other)&&
            !MapFieldWaymarks.SameContext(true,map,new(734,1))&&!MapFieldWaymarks.SameContext(true,new(0,1),new(0,1)),
            "field marker invalid inactive or changed context rejected");
        var mark=MapFieldWaymarks.FromNative(0,true,12345,-2000,-5678)!.Value;
        check(mark.Label=="A"&&Vector3.Distance(mark.Position,new(12.345f,-2,-5.678f))<.0001f,"native thousandths exact world coordinates");
        check(MapFieldWaymarks.FromNative(0,false,12345,0,0)==null&&MapFieldWaymarks.FromNative(8,true,0,0,0)==null&&
            MapFieldWaymarks.FromNative(-1,true,0,0,0)==null&&MapFieldWaymarks.FromNative(2,true,int.MaxValue,0,0)==null,
            "inactive invalid slot and implausible coordinate rejected");
        var eight=Enumerable.Range(0,8).Select(i=>MapFieldWaymarks.FromNative(i,true,i*1000,0,-i*1000)!.Value).ToArray();
        check(eight.Select(m=>m.Label).SequenceEqual(new[]{"A","B","C","D","1","2","3","4"}),"eight canonical field marker slots");
        check(MapFieldWaymarks.Normalize(eight.Reverse()).SequenceEqual(eight),"field markers sorted distinct and bounded");
        check(MapFieldWaymarks.Normalize(eight.Append(eight[0])).Count==7,"ambiguous duplicate slot not rendered");
        check(MapFieldWaymarks.Normalize(new[]{new MapWaymark(4,new(float.NaN,0,0)),new MapWaymark(99,Vector3.Zero)}).Count==0,
            "invalid marker geometry ignored");
        check(MapFieldWaymarks.Size(float.NaN)==MapFieldWaymarks.DefaultSize&&MapFieldWaymarks.Size(-1)==MapFieldWaymarks.MinSize&&
            MapFieldWaymarks.Size(1000)==MapFieldWaymarks.MaxSize,"field mark size preference normalized");
        var rec=new MapRecording();
        check(!rec.Capture(false,map,0,[],[],[],eight)&&rec.Frames.Count==0,"waymarks recording remains opt-in");
        check(rec.Capture(true,map,0,[],[],[],eight)&&rec.At(0)!.Waymarks!.SequenceEqual(eight),"record snapshot exact");
        eight[0]=new MapWaymark(0,new(10,0,10));
        check(rec.At(0)!.Waymarks![0].Position==Vector3.Zero,"historical marker snapshot immutable from live input");
        check(rec.Capture(true,map,.2,[],[],[],[])&&rec.At(1)!.Waymarks!.Count==0&&rec.At(0)!.Waymarks!.Count==8,
            "marker removal clears current observation without rewriting history");
        check(rec.Capture(true,other,.3,[],[],[])&&rec.At(2)!.Waymarks!.Count==0,"map transition never reuses previous marker");
        rec.Clear();check(rec.Frames.Count==0,"clear removes recorded waymarks");
    }
}
