using System.Numerics;
using System.Text.Json;

namespace XaiverDraw.Core;

// A separate read-only display channel; no rule import, state machine or action control.
public static class BmrReference
{
    public const uint Territory=733;
    public const int MaxShapes=64, MaxJsonChars=32768;
    public const uint ReferenceColor=0xFFEEA6CC;
    public sealed record ShapeRow(int Kind,float X,float Z,float Rotation,float Radius,float Inner,float Front,float Back,float HalfWidth,float HalfAngle);
    public sealed record Snapshot(int Version,uint Territory,ulong Player,ShapeRow[] Shapes);
    private static bool In(float v,float lo,float hi)=>float.IsFinite(v)&&v>=lo&&v<=hi;
    private static bool Fields(JsonElement e,params string[] names)
    {
        if(e.ValueKind!=JsonValueKind.Object)return false;
        var keys=e.EnumerateObject().Select(p=>p.Name).ToArray();
        return keys.Length==names.Length&&keys.Distinct(StringComparer.Ordinal).Count()==keys.Length&&
            keys.All(k=>names.Contains(k,StringComparer.Ordinal));
    }
    public static bool Eligible(bool active,bool enabled,bool inDuty,bool inCombat,uint territory,ulong player)
        =>active&&enabled&&inDuty&&inCombat&&territory==Territory&&player!=0;

    public static bool TryRead(string? json,uint territory,ulong player,out Snapshot? snapshot)
    {
        snapshot=null;
        if(territory!=Territory||player==0||string.IsNullOrWhiteSpace(json)||json.Length>MaxJsonChars)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});
            var root=doc.RootElement;
            if(!Fields(root,"Version","Territory","Player","Shapes"))return false;
            var shapes=root.GetProperty("Shapes");
            if(shapes.ValueKind!=JsonValueKind.Array||shapes.GetArrayLength()>MaxShapes)return false;
            foreach(var row in shapes.EnumerateArray())
                if(!Fields(row,"Kind","X","Z","Rotation","Radius","Inner","Front","Back","HalfWidth","HalfAngle"))return false;
            var decoded=root.Deserialize<Snapshot>();
            if(decoded is null||decoded.Version!=1||decoded.Territory!=territory||decoded.Player!=player||
                decoded.Shapes is null||decoded.Shapes.Any(s=>s is null||!Valid(s))||
                decoded.Shapes.Distinct().Count()!=decoded.Shapes.Length)return false;
            snapshot=decoded;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }

    public static bool Valid(ShapeRow s)
    {
        if(!In(s.X,-10000,10000)||!In(s.Z,-10000,10000)||!In(s.Rotation,-MathF.Tau*2,MathF.Tau*2)||
            !In(s.Radius,0,100)||!In(s.Inner,0,100)||!In(s.Front,0,100)||!In(s.Back,0,100)||
            !In(s.HalfWidth,0,50)||!In(s.HalfAngle,0,MathF.PI))return false;
        return s.Kind switch
        {
            0=>s.Radius>=.5f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            1=>s.Radius>=.5f&&s.Inner>=.5f&&s.Inner<s.Radius&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            2=>s.Radius>=.5f&&s.HalfAngle>=.01f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0,
            3=>s.Front+s.Back>=.5f&&s.Front+s.Back<=100&&s.HalfWidth>=.25f&&s.Radius==0&&s.Inner==0&&s.HalfAngle==0,
            _=>false
        };
    }

    public static IReadOnlyList<StyledSegment> Lines(Snapshot? snapshot,float y)
        => Lines(snapshot,y,DrawEngine.MaxSegments,out _);

    // Use a whole-shape prefix of the current frame. A clipped outline can look
    // like a different mechanic, particularly a ring with a missing inner edge.
    public static IReadOnlyList<StyledSegment> Lines(Snapshot? snapshot,float y,int segmentBudget,out int renderedShapes)
    {
        renderedShapes=0;
        if(segmentBudget<0||segmentBudget>DrawEngine.MaxSegments||snapshot is null||snapshot.Territory!=Territory||snapshot.Version!=1||snapshot.Player==0||
            !In(y,-10000,10000)||snapshot.Shapes is null||snapshot.Shapes.Length>MaxShapes||
            snapshot.Shapes.Any(s=>s is null||!Valid(s)))return [];
        var result=new List<StyledSegment>();
        foreach(var s in snapshot.Shapes)
        {
            var center=new Vector3(s.X,y,s.Z);
            if(s.Kind==3)
                center-=new Vector3(MathF.Sin(s.Rotation)*s.Back,0,MathF.Cos(s.Rotation)*s.Back);
            var rule=s.Kind switch
            {
                0=>new Rule(Territory,1,Shape.Circle,Radius:s.Radius),
                1=>new Rule(Territory,1,Shape.Ring,Radius:s.Radius,Inner:s.Inner),
                2=>new Rule(Territory,1,Shape.Cone,Radius:s.Radius,Angle:Math.Clamp(s.HalfAngle*360/MathF.PI,1,360)),
                _=>new Rule(Territory,1,Shape.Rectangle,Width:s.HalfWidth*2,Length:s.Front+s.Back)
            };
            var lines=DrawEngine.Geometry(rule,center,s.Rotation);
            if(lines.Count==0 || result.Count+lines.Count>segmentBudget)break;
            result.AddRange(lines.Select(line=>new StyledSegment(line,ReferenceColor)));
            renderedShapes++;
        }
        return result;
    }
}
