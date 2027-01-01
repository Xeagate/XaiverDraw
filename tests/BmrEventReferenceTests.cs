using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;
internal static class BmrEventReferenceTests
{
    public static void Run(Action<bool,string> check)
    {
        var tether=new BmrEventReference.Row(1,30,40,35,45,0);
        (uint Z,string M,int N,float Distance)[] cases=[(733,"UCOB",6,0),(777,"UWU",5,24),(887,"TEA",4,0),(968,"DSW1",2,16),(968,"DSW2",7,16),(1122,"TOP",6,0),(1238,"FRU",4,15),(1363,"DMU",5,15)];
        foreach(var c in cases)for(int i=0;i<c.N;i++)
        {
            var rows=new List<BmrEventReference.Row>{tether};if(c.Distance>0)rows.Add(new(0,100,100,0,0,c.Distance));
            var f=new BmrEventReference.Snapshot(1,c.Z,123,c.M,i,42,0,2,2,rows.ToArray());var wire=JsonSerializer.Serialize(f);
            check(BmrEventReference.TryRead(wire,c.Z,123,2,out var parsed)&&parsed!.Events.SequenceEqual(f.Events),$"{c.M}/{i} exact wire");
            int expected=1+(c.Distance>0?BmrEventReference.MeasureSegments:0);
            var lines=BmrEventReference.Lines(parsed,2,expected,true,true,out var n);
            check(lines.Count==expected&&n==rows.Count,$"{c.M}/{i} complete group");
            var tetherLine=lines[0];check(tetherLine.Color==BmrEventReference.TetherColor&&tetherLine.Segment.A==new Vector3(30,2.04f,40)&&tetherLine.Segment.B==new Vector3(35,2.04f,45),$"{c.M}/{i} exact native endpoints");
            if(c.Distance>0)check(lines.Skip(1).All(l=>l.Color==BmrEventReference.KnockbackColor)&&Math.Abs(lines[^1].Segment.A.X-100-c.Distance)<.001f&&lines[^1].Segment.A.Z==99.6f&&lines[^1].Segment.B.Z==100.4f,$"{c.M}/{i} exact fixed ruler length; no destination");
            check(BmrEventReference.Lines(parsed,2,expected,false,false,out n).Count==0&&n==0,$"{c.M} both independent off");
            check(BmrEventReference.Lines(parsed,2,expected,true,false,out n).Count==(c.Distance>0?11:0),$"{c.M} knockback only");
            check(BmrEventReference.Lines(parsed,2,1,false,true,out n).Count==1&&n==1,$"{c.M} tether only");
            check(BmrEventReference.Lines(parsed,2,expected-1,true,true,out n).Count==0&&n==0,$"{c.M} whole set budget");
            check(!BmrEventReference.TryRead(wire,c.Z,999,2,out _)&&!BmrEventReference.TryRead(wire,c.Z+1,123,2,out _),$"{c.M} foreign scope");
        }
        var a=new BmrEventReference.Row(0,10,20,0,0,10);
        var d=new BmrEventReference.Snapshot(1,777,123,"UWU",0,1,1,.1f,2,[a,tether]);var raw=JsonSerializer.Serialize(d);
        check(BmrEventReference.TryRead(raw,777,123,2,out _)&&BmrEventReference.Lines(d,2,12,true,true,out _).All(l=>Math.Abs(l.Segment.A.Y-.14f)<.001f),"UWU native alternative10 + authored plane");
        foreach(var bad in new[]{d with{Version=2},d with{Module="UCOB"},d with{Phase=5},d with{Events=[a,a]},d with{Events=[a with{ToX=2}]},d with{Events=[a with{Distance=15}]},d with{Events=[tether with{ToX=30,ToZ=40}]},d with{Events=[tether with{Distance=5}]}})
            check(!BmrEventReference.TryRead(JsonSerializer.Serialize(bad),777,123,2,out _)&&BmrEventReference.Lines(bad,2,8192,true,true,out _).Count==0,"invalid frame rejected");
        check(!BmrEventReference.TryRead(raw.Replace("\"Kind\":0","\"Kind\":0,\"Kind\":0"),777,123,2,out _),"duplicate JSON field rejected");
        check(!BmrEventReference.TryRead(JsonSerializer.Serialize(d with{Events=Enumerable.Range(0,65).Select(i=>tether with{ToX=100+i}).ToArray()}),777,123,2,out _),"over-limit wire rejected");
        check(!BmrEventReference.TryRead(raw,777,123,2.501f,out _)&&!BmrEventReference.TryRead("",777,123,2,out _),"wrong floor/missing state clears");
        check(BmrEventReference.NormalizeKnockbacks([733,777,968,1238,1363,1363]).SequenceEqual(new uint[]{777,968,1238,1363})&&BmrEventReference.NormalizeTethers(null).Count==0,"exact opt-in duty set");
    }
}
