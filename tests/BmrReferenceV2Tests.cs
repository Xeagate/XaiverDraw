using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;

internal static class BmrReferenceV2Tests
{
    public static void Run(Action<bool,string> check)
    {
        var circle=new BmrReference.ShapeRow(0,10,20,0,5,0,0,0,0,0);
        var ring=new BmrReference.ShapeRow(1,10,20,0,9,3,0,0,0,0);
        var cone=new BmrReference.ShapeRow(2,10,20,MathF.PI/2,8,0,0,0,0,MathF.PI/4);
        var rect=new BmrReference.ShapeRow(3,10,20,MathF.PI/2,0,0,15,4,2,0);
        var signed=new BmrReference.ShapeRow(3,10,20,MathF.PI/2,0,0,40,-4,40,0);
        var cross=new BmrReference.ShapeRow(4,10,20,MathF.PI/2,0,0,100,0,5,0);
        (uint Zone,string Module,int Phases)[] cases=[
            (733,"UCOB",6),(777,"UWU",5),(887,"TEA",4),(968,"DSW1",2),
            (968,"DSW2",7),(1122,"TOP",6),(1238,"FRU",4),(1363,"DMU",5)
        ];
        foreach(var c in cases)
        {
            for(int phase=0;phase<c.Phases;phase++)
            {
                var frame=new BmrReferenceV2.Snapshot(2,c.Zone,123,c.Module,phase,42,0,2,2,[circle]);
                var raw=JsonSerializer.Serialize(frame);
                check(BmrReferenceV2.TryRead(raw,c.Zone,123,2,out var result)&&result!.Phase==phase&&result.Shapes.SequenceEqual(frame.Shapes),
                    $"V2 {c.Module} native phase {phase} exact scoped frame");
                check(!BmrReferenceV2.TryRead(raw,c.Zone+1,123,2,out _)&&!BmrReferenceV2.TryRead(raw,c.Zone,456,2,out _),
                    $"V2 {c.Module} rejects other territory/player");
                check(BmrReferenceV2.Lines(result,2,64,out var complete).Count==64&&complete==1,$"V2 {c.Module} complete outline");
            }
            check(!BmrReferenceV2.Scope(c.Zone,c.Module,-1)&&!BmrReferenceV2.Scope(c.Zone,c.Module,c.Phases),
                $"V2 {c.Module} excludes unknown phase");
        }
        check(!BmrReferenceV2.Scope(968,"TOP",0)&&!BmrReferenceV2.Scope(1122,"DSW1",0)&&
            BmrReferenceV2.Scope(968,"DSW1",1)&&BmrReferenceV2.Scope(968,"DSW2",6)&&!BmrReferenceV2.Scope(968,"DSW",0),
            "V2 exact distinct DSR module variants, not broad region/type alias");
        var data=new BmrReferenceV2.Snapshot(2,1122,123,"TOP",1,42,1,.1f,2,[circle,ring,cone,rect,signed,cross]);
        var wire=JsonSerializer.Serialize(data);
        check(BmrReferenceV2.TryRead(wire,1122,123,2,out var parsed)&&parsed!.Shapes.SequenceEqual(data.Shapes),"V2 full exact wire");
        var lines=BmrReferenceV2.Lines(parsed,2,DrawEngine.MaxSegments,out var all);
        check(lines.Count==64+128+18+4+4+12&&all==6,"V2 five primitive kinds and signed rectangle complete");
        check(lines.All(l=>l.Color==BmrReferenceV2.ReferenceColor&&Math.Abs(l.Segment.A.Y-.14f)<.001f),"V2 authored plane not replaced by local sample");
        var left=BmrReferenceV2.Lines(data with{Shapes=[signed]},2,4,out all);
        check(all==1&&Math.Abs(left.Min(l=>l.Segment.A.X)-14)<.01f&&Math.Abs(left.Max(l=>l.Segment.A.X)-50)<.01f,
            "V2 signed rectangle starts +4 ends +40 matching native source");
        var crossLines=BmrReferenceV2.Lines(data with{Shapes=[cross]},2,12,out all);
        check(all==1&&crossLines.Count==12&&Math.Abs(crossLines.Min(l=>l.Segment.A.X)+90)<.01f&&Math.Abs(crossLines.Max(l=>l.Segment.A.X)-110)<.01f&&
            Math.Abs(crossLines.Min(l=>l.Segment.A.Z)+80)<.01f&&Math.Abs(crossLines.Max(l=>l.Segment.A.Z)-120)<.01f,
            "V2 exact cross exterior bounds and rotation");
        check(crossLines.Zip(crossLines.Skip(1).Append(crossLines[0])).All(p=>Vector3.Distance(p.First.Segment.B,p.Second.Segment.A)<.001f),
            "V2 cross exterior continuous and closed");
        check(BmrReferenceV2.Lines(data with{Shapes=[cross]},2,11,out all).Count==0&&all==0,
            "V2 no partially clipped cross");
        check(BmrReferenceV2.Lines(data with{Shapes=[circle,ring,cross]},2,65,out all).Count==64&&all==1,
            "V2 lower priority whole-prefix budget");
        check(BmrReferenceV2.Lines(data with{Shapes=[ring]},2,127,out all).Count==0&&all==0,"V2 no partially clipped ring");
        check(BmrReferenceV2.Lines(data with{Shapes=[]},2,8192,out all).Count==0&&all==0,"V2 valid empty frame clears");
        check(!BmrReferenceV2.TryRead(wire,1122,123,2.501f,out _)&&BmrReferenceV2.Lines(data,2.501f,8192,out all).Count==0,
            "V2 cross-plugin sample Y mismatch rejected");
        check(BmrReferenceV2.TryRead(wire,1122,123,2.5f,out _),"V2 exact sample freshness tolerance boundary");
        foreach(var invalid in new[]{
            data with{Version=1},data with{Module="DSW2"},data with{Phase=6},data with{PlaneSource=2},
            data with{PlaneSource=0},data with{Player=0},data with{Shapes=[circle,circle]},
            data with{Shapes=[cross with{HalfWidth=101}]},data with{Shapes=[cross with{Back=1}]},
            data with{Shapes=[signed with{Back=-50}]},data with{Shapes=[signed with{Radius=1}]},
            data with{Shapes=[circle with{Kind=99}]},data with{Shapes=Enumerable.Repeat(circle,65).ToArray()}
        })
            check(!BmrReferenceV2.TryRead(JsonSerializer.Serialize(invalid),1122,123,2,out _)&&
                BmrReferenceV2.Lines(invalid,2,8192,out all).Count==0,"V2 invalid frame rejected without partial rendering");
        check(!BmrReferenceV2.TryRead(wire.Replace("\"Version\":2","\"Version\":2,\"Version\":2"),1122,123,2,out _),
            "V2 duplicate root field rejected");
        check(!BmrReferenceV2.TryRead(wire.Replace("\"Kind\":0","\"Kind\":0,\"Kind\":0"),1122,123,2,out _),
            "V2 duplicate shape field rejected");
        check(!BmrReferenceV2.TryRead(wire.Replace("\"State\":42","\"State\":42,\"Extra\":0"),1122,123,2,out _),
            "V2 extra unrecognized field rejected");
        check(!BmrReferenceV2.TryRead("",1122,123,2,out _),"V2 missing provider clears, no cached shapes");
        check(!BmrReference.TryRead(wire,733,123,out _),"V1 continues rejecting V2");
        check(BmrReferenceV2.Normalize([733,777,777,968,0,9999]).SequenceEqual(new uint[]{777,968}),
            "V2 config normalizes only supported additional duties, leaves V1 switch independent");
        check(BmrReferenceV2.Normalize(null).Count==0&&!BmrReferenceV2.EnabledFor(777,true,[])&&
            BmrReferenceV2.EnabledFor(733,true,[])&&!BmrReferenceV2.EnabledFor(733,false,[733,777])&&
            BmrReferenceV2.EnabledFor(777,false,[777]),"V2 all new scopes default off, old UCoB opt-in isolated");
        check(BmrReferenceV2.Eligible(true,true,true,true,1122,123)&&!BmrReferenceV2.Eligible(true,false,true,true,1122,123)&&
            !BmrReferenceV2.Eligible(true,true,false,true,1122,123)&&!BmrReferenceV2.Eligible(true,true,true,false,1122,123)&&
            !BmrReferenceV2.Eligible(false,true,true,true,1122,123),"V2 actual context gates preserved");
    }
}
