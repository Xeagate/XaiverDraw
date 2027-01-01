using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;
internal static class BmrTargetReferenceTests
{
    public static void Run(Action<bool,string> check)
    {
        var stack=new BmrTargetReference.Row(0,123,10,20,6);
        var spread=new BmrTargetReference.Row(1,456,30,40,5);
        (uint Z,string M,int N)[] cases=[(733,"UCOB",6),(777,"UWU",5),(887,"TEA",4),(968,"DSW1",2),(968,"DSW2",7),(1122,"TOP",6),(1238,"FRU",4),(1363,"DMU",5)];
        foreach(var c in cases)
        for(int i=0;i<c.N;i++)
        {
            var f=new BmrTargetReference.Snapshot(1,c.Z,123,c.M,i,42,0,2,2,[stack,spread]);var wire=JsonSerializer.Serialize(f);
            check(BmrTargetReference.TryRead(wire,c.Z,123,2,out var parsed)&&parsed!.Targets.SequenceEqual(f.Targets),$"{c.M} exact target frame phase {i}");
            var lines=BmrTargetReference.Lines(parsed,2,128,out var rendered);
            check(lines.Count==128&&rendered==2&&lines.Take(64).All(l=>l.Color==BmrTargetReference.StackColor)&&lines.Skip(64).All(l=>l.Color==BmrTargetReference.SpreadColor),$"{c.M} distinct stack/spread circles");
            check(lines.Take(64).All(l=>Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(10,20))-6)<.01f)&&
                lines.Skip(64).All(l=>Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(30,40))-5)<.01f),$"{c.M} exact center and radius");
            check(BmrTargetReference.Lines(parsed,2,127,out rendered).Count==0&&rendered==0,$"{c.M} entire group suppressed under budget");
            check(!BmrTargetReference.TryRead(wire,c.Z,999,2,out _)&&!BmrTargetReference.TryRead(wire,c.Z+1,123,2,out _),$"{c.M} wrong player/zone fails closed");
        }
        var data=new BmrTargetReference.Snapshot(1,733,123,"UCOB",0,1,1,.1f,2,[stack,spread]);var raw=JsonSerializer.Serialize(data);
        var shown=BmrTargetReference.Lines(data,2,128,out var n);
        check(shown.All(l=>Math.Abs(l.Segment.A.Y-.14f)<.001f)&&n==2,"authored single plane exact");
        check(BmrTargetReference.Lines(data with{Targets=[]},2,8192,out n).Count==0&&n==0,"empty clears");
        foreach(var bad in new[]{data with{Version=2},data with{Module="TOP"},data with{Phase=6},data with{PlaneSource=2},data with{Targets=[stack,stack]},
          data with{Targets=[stack with{Target=0}]},data with{Targets=[stack with{Kind=2}]},data with{Targets=[stack with{Radius=-1}]},data with{Targets=[stack with{Target=0xE0000000}]}})
            check(!BmrTargetReference.TryRead(JsonSerializer.Serialize(bad),733,123,2,out _)&&BmrTargetReference.Lines(bad,2,8192,out n).Count==0,"invalid target frame fails closed");
        check(!BmrTargetReference.TryRead(raw,733,123,2.501f,out _)&&!BmrTargetReference.TryRead("",733,123,2,out _),"floor mismatch and missing provider clear");
        check(!BmrTargetReference.TryRead(raw.Replace("\"Kind\":0","\"Kind\":0,\"Extra\":1"),733,123,2,out _),"unknown field rejected");
        check(!BmrTargetReference.TryRead(raw.Replace("\"Kind\":0","\"Kind\":0,\"Kind\":0"),733,123,2,out _),"duplicate field rejected");
        check(BmrTargetReference.Normalize(null).Count==0&&BmrTargetReference.Normalize([733,733,777,9999]).SequenceEqual(new uint[]{733,777}),"all seven independently default off and normalize");
    }
}
