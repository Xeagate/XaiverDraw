using System.Numerics;
using System.Text.Json;

namespace XaiverDraw.Core;

// The V2 reference is independent of all native rule data and the legacy UCoB
// switch. It represents only the provider's current flat risky primitive sample.
public static class BmrReferenceV2
{
    public const int MaxShapes=BmrReference.MaxShapes,MaxJsonChars=BmrReference.MaxJsonChars;
    public const uint ReferenceColor=BmrReference.ReferenceColor;
    public sealed record Snapshot(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,BmrReference.ShapeRow[] Shapes);
    private static bool In(float v,float lo,float hi)=>float.IsFinite(v)&&v>=lo&&v<=hi;
    private static bool Fields(JsonElement e,params string[] names)
    {
        if(e.ValueKind!=JsonValueKind.Object)return false;
        var keys=e.EnumerateObject().Select(p=>p.Name).ToArray();
        return keys.Length==names.Length&&keys.Distinct(StringComparer.Ordinal).Count()==keys.Length&&keys.All(k=>names.Contains(k,StringComparer.Ordinal));
    }
    public static bool Supported(uint territory)=>territory is 733 or 777 or 887 or 968 or 1122 or 1238 or 1363;
    public static bool Scope(uint territory,string? module,int phase)
    {
        var phases=(territory,module) switch
        {
            (733,"UCOB")=>6,(777,"UWU")=>5,(887,"TEA")=>4,
            (968,"DSW1")=>2,(968,"DSW2")=>7,(1122,"TOP")=>6,(1238,"FRU")=>4,(1363,"DMU")=>5,
            _=>0
        };
        return phase>=0&&phase<phases;
    }
    public static List<uint> Normalize(IEnumerable<uint>? duties)=>(duties??[]).Where(t=>t!=BmrReference.Territory&&Supported(t)).Distinct().ToList();
    public static bool EnabledFor(uint territory,bool ucob,IEnumerable<uint>? duties)=>
        Supported(territory)&&(territory==BmrReference.Territory?ucob:(duties?.Contains(territory)??false));
    public static bool Eligible(bool active,bool enabled,bool inDuty,bool inCombat,uint territory,ulong player)
        =>active&&enabled&&inDuty&&inCombat&&Supported(territory)&&player is not (0 or 0xE0000000);

    public static bool TryRead(string? json,uint territory,ulong player,float localY,out Snapshot? snapshot)
    {
        snapshot=null;
        if(!Supported(territory)||player is 0 or 0xE0000000||!In(localY,-10000,10000)||string.IsNullOrWhiteSpace(json)||json.Length>MaxJsonChars)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});
            var root=doc.RootElement;
            if(!Fields(root,"Version","Territory","Player","Module","Phase","State","PlaneSource","PlaneY","PlayerY","Shapes"))return false;
            var shapes=root.GetProperty("Shapes");
            if(shapes.ValueKind!=JsonValueKind.Array||shapes.GetArrayLength()>MaxShapes)return false;
            foreach(var row in shapes.EnumerateArray())
                if(!Fields(row,"Kind","X","Z","Rotation","Radius","Inner","Front","Back","HalfWidth","HalfAngle"))return false;
            var decoded=root.Deserialize<Snapshot>();
            if(decoded is null||decoded.Territory!=territory||decoded.Player!=player||!ValidFrame(decoded,localY))return false;
            snapshot=decoded;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }

    // 0.5y is only a conservative cross-plugin sample mismatch guard, not a
    // floor-selection algorithm. The authored single-floor Y is never guessed.
    private static bool ValidFrame(Snapshot snapshot,float localY)=>snapshot.Version==2&&
        snapshot.Player is not (0 or 0xE0000000)&&Scope(snapshot.Territory,snapshot.Module,snapshot.Phase)&&
        snapshot.PlaneSource is 0 or 1&&In(snapshot.PlaneY,-10000,10000)&&In(snapshot.PlayerY,-10000,10000)&&In(localY,-10000,10000)&&
        (snapshot.PlaneSource!=0||snapshot.PlaneY==snapshot.PlayerY)&&MathF.Abs(snapshot.PlayerY-localY)<=.5f&&
        snapshot.Shapes is not null&&snapshot.Shapes.Length<=MaxShapes&&snapshot.Shapes.All(s=>s is not null&&Valid(s))&&
        snapshot.Shapes.Distinct().Count()==snapshot.Shapes.Length;

    public static bool Valid(BmrReference.ShapeRow s)
    {
        if(!In(s.X,-10000,10000)||!In(s.Z,-10000,10000)||!In(s.Rotation,-MathF.Tau*2,MathF.Tau*2)||
            !In(s.Radius,0,100)||!In(s.Inner,0,100)||!In(s.Front,-100,100)||!In(s.Back,-100,100)||
            !In(s.HalfWidth,0,50)||!In(s.HalfAngle,0,MathF.PI))return false;
        return s.Kind switch
        {
            0=>s.Radius>=.5f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            1=>s.Radius>=.5f&&s.Inner>=.5f&&s.Inner<s.Radius&&s.Front==0&&s.Back==0&&s.HalfWidth==0&&s.HalfAngle==0,
            2=>s.Radius>=.5f&&s.HalfAngle>=.01f&&s.Inner==0&&s.Front==0&&s.Back==0&&s.HalfWidth==0,
            3=>s.Front+s.Back>=.5f&&s.Front+s.Back<=100&&s.HalfWidth>=.25f&&s.Radius==0&&s.Inner==0&&s.HalfAngle==0,
            4=>s.Front>=.5f&&s.Front<=100&&s.Back==0&&s.HalfWidth>=.25f&&s.HalfWidth<s.Front&&s.Radius==0&&s.Inner==0&&s.HalfAngle==0,
            _=>false
        };
    }

    // Cross is the twelve-vertex exterior of the two native rectangular arms,
    // not two overlapping rectangles with misleading internal boundaries.
    private static IReadOnlyList<Segment> Cross(Vector3 center,float facing,float range,float w)
    {
        Vector3 P(float side,float forward)=>center+new Vector3(
            MathF.Cos(facing)*side+MathF.Sin(facing)*forward,.04f,
            -MathF.Sin(facing)*side+MathF.Cos(facing)*forward);
        Vector3[] corners=[P(-w,range),P(w,range),P(w,w),P(range,w),P(range,-w),P(w,-w),
            P(w,-range),P(-w,-range),P(-w,-w),P(-range,-w),P(-range,w),P(-w,w)];
        return Enumerable.Range(0,12).Select(i=>new Segment(corners[i],corners[(i+1)%12])).ToArray();
    }
    public static IReadOnlyList<StyledSegment> Lines(Snapshot? snapshot,float localY,int segmentBudget,out int renderedShapes)
    {
        renderedShapes=0;
        if(segmentBudget<0||segmentBudget>DrawEngine.MaxSegments||snapshot is null||!ValidFrame(snapshot,localY))return [];
        var result=new List<StyledSegment>();
        foreach(var s in snapshot.Shapes)
        {
            var center=new Vector3(s.X,snapshot.PlaneY,s.Z);
            IReadOnlyList<Segment> lines;
            if(s.Kind==4)lines=Cross(center,s.Rotation,s.Front,s.HalfWidth);
            else
            {
                // Native rectangle can begin in front of origin (negative back).
                if(s.Kind==3)center-=new Vector3(MathF.Sin(s.Rotation)*s.Back,0,MathF.Cos(s.Rotation)*s.Back);
                var rule=s.Kind switch
                {
                    0=>new Rule(snapshot.Territory,1,Shape.Circle,Radius:s.Radius),
                    1=>new Rule(snapshot.Territory,1,Shape.Ring,Radius:s.Radius,Inner:s.Inner),
                    2=>new Rule(snapshot.Territory,1,Shape.Cone,Radius:s.Radius,Angle:Math.Clamp(s.HalfAngle*360/MathF.PI,1,360)),
                    _=>new Rule(snapshot.Territory,1,Shape.Rectangle,Width:s.HalfWidth*2,Length:s.Front+s.Back)
                };
                lines=DrawEngine.Geometry(rule,center,s.Rotation);
            }
            if(lines.Count==0||result.Count+lines.Count>segmentBudget)break;
            result.AddRange(lines.Select(line=>new StyledSegment(line,ReferenceColor)));
            renderedShapes++;
        }
        return result;
    }
}
