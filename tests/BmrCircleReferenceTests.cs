using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;
internal static class BmrCircleReferenceTests
{
    public static void Run(Action<bool,string> check)
    {
        var tower=new BmrCircleReference.Row(0,10,20,3);var bait=new BmrCircleReference.Row(1,30,40,5);
        (uint Z,string M,int N,bool Towers,bool Baits)[] cases=[(733,"UCOB",6,true,true),(777,"UWU",5,false,true),(887,"TEA",4,true,true),(968,"DSW1",2,false,false),(968,"DSW2",7,true,true),(1122,"TOP",6,true,true),(1238,"FRU",4,true,true),(1363,"DMU",5,true,true)];
        foreach(var c in cases)for(int i=0;i<c.N;i++)
        {
            var rows=new List<BmrCircleReference.Row>();if(c.Towers)rows.Add(tower);if(c.Baits)rows.Add(bait);
            var f=new BmrCircleReference.Snapshot(1,c.Z,123,c.M,i,42,0,2,2,rows.ToArray());var wire=JsonSerializer.Serialize(f);
            check(BmrCircleReference.TryRead(wire,c.Z,123,2,out var parsed)&&parsed!.Circles.SequenceEqual(f.Circles),$"{c.M} {i} exact wire");
            var lines=BmrCircleReference.Lines(parsed,2,128,true,true,out var n);
            check(n==rows.Count&&lines.Count==rows.Count*64,$"{c.M} {i} exact selected circle set");
            if(c.Towers)check(lines.Take(64).All(l=>l.Color==BmrCircleReference.TowerColor&&Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(10,20))-3)<.01f),$"{c.M} {i} exact tower geometry");
            if(c.Baits)check(lines.TakeLast(64).All(l=>l.Color==BmrCircleReference.BaitColor&&Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(30,40))-5)<.01f),$"{c.M} {i} exact bait geometry");
            check(BmrCircleReference.Lines(parsed,2,128,false,false,out n).Count==0&&n==0,$"{c.M} both default off");
            check(BmrCircleReference.Lines(parsed,2,64,true,false,out n).Count==(c.Towers?64:0)&&n==(c.Towers?1:0),$"{c.M} tower independent");
            check(BmrCircleReference.Lines(parsed,2,64,false,true,out n).Count==(c.Baits?64:0)&&n==(c.Baits?1:0),$"{c.M} bait independent");
            if(rows.Count>0)check(BmrCircleReference.Lines(parsed,2,rows.Count*64-1,true,true,out n).Count==0&&n==0,$"{c.M} atomic full set budget");
            check(!BmrCircleReference.TryRead(wire,c.Z,456,2,out _)&&!BmrCircleReference.TryRead(wire,c.Z+1,123,2,out _),$"{c.M} foreign scope");
        }
        var data=new BmrCircleReference.Snapshot(1,733,123,"UCOB",1,42,1,.1f,2,[tower,bait]);var raw=JsonSerializer.Serialize(data);
        foreach(var bad in new[]{data with{Version=2},data with{Module="DSW1"},data with{Phase=6},data with{Circles=[tower,tower]},data with{Circles=[tower with{Kind=3}]},data with{Circles=[tower with{Radius=0}]}})
            check(!BmrCircleReference.TryRead(JsonSerializer.Serialize(bad),733,123,2,out _)&&BmrCircleReference.Lines(bad,2,8192,true,true,out _).Count==0,"invalid frame rejected");
        check(!BmrCircleReference.TryRead(JsonSerializer.Serialize(data with{Territory=777,Module="UWU"}),777,123,2,out _),"UWU tower unsupported");
        check(!BmrCircleReference.TryRead(JsonSerializer.Serialize(data with{Territory=968,Module="DSW1",Circles=[bait]}),968,123,2,out _),"DSW1 bait unsupported");
        check(!BmrCircleReference.TryRead(raw,733,123,2.501f,out _)&&!BmrCircleReference.TryRead("",733,123,2,out _),"wrong floor/missing source clear");
        check(BmrCircleReference.Lines(data,2,128,true,true,out _).All(l=>Math.Abs(l.Segment.A.Y-.14f)<.001f),"authored plane retained");
        check(BmrCircleReference.NormalizeTowers([733,733,777,1363,9999]).SequenceEqual(new uint[]{733,1363})&&BmrCircleReference.NormalizeBaits(null).Count==0,"known duty opt-in normalization");
    }
}
