using XaiverDraw.Core;
using System.Text.Json;
using System.Numerics;
static class BmrBaitShapeTests
{
    internal static void Run(Action<bool,string> check)
    {
        foreach(var (zone,module,k,count,length) in new (uint,string,int,int,float)[]{(968,"DSW1",0,4,80),(968,"DSW1",1,18,16),(1122,"TOP",2,18,100),(1363,"DMU",3,4,125)})
        {
            var s=new BmrBaitShapeReference.Snapshot(1,zone,123,module,0,1,0,2,2,[new(k,0,0,0)]);
            string J(BmrBaitShapeReference.Snapshot a)=>JsonSerializer.Serialize(a);
            check(BmrBaitShapeReference.TryRead(J(s),zone,123,2,out var parsed),"valid scoped bait "+k);
            var lines=BmrBaitShapeReference.Lines(parsed,2,100,out var n);
            check(n==1&&lines.Count==count,"whole shape "+k);
            check(MathF.Abs(lines.Max(l=>MathF.Max(l.Segment.A.Z,l.Segment.B.Z))-length)<.001f,"exact native range "+k);
            check(BmrBaitShapeReference.Lines(s,2,count-1,out n).Count==0&&n==0,"atomic budget "+k);
            check(!BmrBaitShapeReference.TryRead(J(s with{Baits=[new(9,0,0,0)]}),zone,123,2,out _),"unknown kind "+k);
            check(!BmrBaitShapeReference.TryRead(J(s with{Baits=[new(k,0,0,0),new(k,0,0,0)]}),zone,123,2,out _),"duplicate "+k);
            check(!BmrBaitShapeReference.TryRead(J(s),zone,321,2,out _),"wrong player "+k);
            check(!BmrBaitShapeReference.TryRead(J(s),zone,123,5,out _),"wrong floor "+k);
            check(!BmrBaitShapeReference.TryRead(J(s).Replace("\"Rotation\":0","\"Rotation\":0,\"Extra\":0"),zone,123,2,out _),"extra field "+k);
        }
        check(BmrBaitShapeReference.Normalize([968,1122,1363,733,968]).Count==3,"strict opt-in scopes");
    }
}
