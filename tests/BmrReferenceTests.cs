using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;

internal static class BmrReferenceTests
{
    public static void Run(Action<bool,string> check)
    {
        var circle=new BmrReference.ShapeRow(0,10,20,0,5,0,0,0,0,0);
        var ring=new BmrReference.ShapeRow(1,10,20,0,9,3,0,0,0,0);
        var rect=new BmrReference.ShapeRow(3,10,20,MathF.PI/2,0,0,15,4,2,0);
        var cone=new BmrReference.ShapeRow(2,10,20,MathF.PI/2,8,0,0,0,0,MathF.PI/4);
        var data=new BmrReference.Snapshot(1,733,123,[circle,ring,rect,cone]);
        var raw=JsonSerializer.Serialize(data);
        check(BmrReference.TryRead(raw,733,123,out var actual),"BMR shape snapshot parses exact schema");
        check(actual!.Shapes.SequenceEqual(data.Shapes),"BMR shape coordinates exact");
        check(BmrReference.Lines(actual,5).Count==64+128+4+18,"BMR four primitive outlines");
        var capped=BmrReference.Lines(data,5,65,out var complete);
        check(capped.SequenceEqual(BmrReference.Lines(data with{Shapes=[circle]},5))&&complete==1,"BMR global cap preserves whole circle and suppresses clipped following ring");
        check(BmrReference.Lines(data with{Shapes=[ring]},5,127,out complete).Count==0&&complete==0,"BMR global cap never paints partial ring");
        check(BmrReference.Lines(data with{Shapes=[ring]},5,128,out complete).Count==128&&complete==1,"BMR exact ring budget retains both boundaries");
        check(BmrReference.Lines(data,5,0,out complete).Count==0&&complete==0,"BMR exhausted global budget no shape");
        check(BmrReference.Lines(data,5,DrawEngine.MaxSegments,out complete).SequenceEqual(BmrReference.Lines(data,5))&&complete==4,"BMR unrestricted frame unchanged");
        var rl=BmrReference.Lines(data with{Shapes=[rect]},5);
        check(Math.Abs(rl.Min(l=>l.Segment.A.X)-6)<.01f&&Math.Abs(rl.Max(l=>l.Segment.A.X)-25)<.01f,"BMR two-sided rectangle uses original front/back and rotation");
        check(rl.All(l=>l.Color==BmrReference.ReferenceColor&&Math.Abs(l.Segment.A.Y-5.04f)<.01f),"BMR distinct reference color and plane");
        check(!BmrReference.TryRead(raw,734,123,out _),"BMR other territory rejected");
        check(!BmrReference.TryRead(raw,733,124,out _),"BMR mismatched local player rejected");
        check(!BmrReference.TryRead(raw.Replace("\"Version\":1","\"Version\":2"),733,123,out _),"BMR incompatible schema rejected");
        check(!BmrReference.TryRead(raw.Replace("\"Version\":1","\"Version\":1,\"Version\":1"),733,123,out _),"BMR duplicate field rejected");
        check(!BmrReference.TryRead(raw.Replace("\"Kind\":0","\"Kind\":99"),733,123,out _),"BMR unsupported shape rejected");
        foreach(var bad in new[]{circle with{Radius=-5},ring with{Inner=10},rect with{Back=-1},cone with{HalfAngle=4},circle with{Front=1}})
            check(!BmrReference.TryRead(JsonSerializer.Serialize(data with{Shapes=[bad]}),733,123,out _),"BMR invalid shape rejected");
        check(!BmrReference.TryRead(JsonSerializer.Serialize(data with{Shapes=[circle,circle]}),733,123,out _),"BMR duplicate rows rejected");
        check(!BmrReference.TryRead(JsonSerializer.Serialize(data with{Shapes=Enumerable.Repeat(circle,65).ToArray()}),733,123,out _),"BMR oversized frame rejected");
        check(BmrReference.TryRead(JsonSerializer.Serialize(data with{Shapes=[]}),733,123,out var empty)&&BmrReference.Lines(empty,0).Count==0,"BMR empty frame clears immediately");
        check(!BmrReference.TryRead("",733,123,out _),"BMR missing provider clears");
        check(BmrReference.Eligible(true,true,true,true,733,123)&&!BmrReference.Eligible(true,false,true,true,733,123)&&!BmrReference.Eligible(true,true,true,false,733,123)&&!BmrReference.Eligible(false,true,true,true,733,123),"BMR explicit context and opt-in required");
    }
}
