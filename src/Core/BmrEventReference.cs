using System.Numerics;
using System.Text.Json;

namespace XaiverDraw.Core;
public static class BmrEventReference
{
    public const int MaxRows=64,MeasureSegments=11;
    public const uint KnockbackColor=0xFFDFBC6A,TetherColor=0xFFE5E5E5;
    public sealed record Row(int Kind,float X,float Z,float ToX,float ToZ,float Distance);
    public sealed record Snapshot(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Events);
    private static bool In(float v,float lo,float hi)=>float.IsFinite(v)&&v>=lo&&v<=hi;
    private static bool Fields(JsonElement e,params string[] names)
    {
        if(e.ValueKind!=JsonValueKind.Object)return false;
        var keys=e.EnumerateObject().Select(p=>p.Name).ToArray();
        return keys.Length==names.Length&&keys.Distinct(StringComparer.Ordinal).Count()==keys.Length&&keys.All(k=>names.Contains(k,StringComparer.Ordinal));
    }
    public static bool KnockbackDuty(uint t)=>t is 777 or 968 or 1238 or 1363;
    public static List<uint> NormalizeKnockbacks(IEnumerable<uint>? duties)=>(duties??[]).Where(KnockbackDuty).Distinct().ToList();
    public static List<uint> NormalizeTethers(IEnumerable<uint>? duties)=>(duties??[]).Where(BmrReferenceV2.Supported).Distinct().ToList();
    private static bool Distance(string module,float distance)=>(module,distance) switch
    {
        ("UWU",24f) or ("UWU",10f) or ("DSW1",16f) or ("DSW2",16f) or ("DMU",15f) or ("FRU",15f)=>true,_=>false
    };
    private static bool Valid(Row? r,string module)=>r is not null&&In(r.X,-10000,10000)&&In(r.Z,-10000,10000)&&r.Kind switch
    {
        0=>Distance(module,r.Distance)&&r.ToX==0&&r.ToZ==0,
        1=>r.Distance==0&&In(r.ToX,-10000,10000)&&In(r.ToZ,-10000,10000)&&(r.ToX!=r.X||r.ToZ!=r.Z),
        _=>false
    };
    private static bool ValidFrame(Snapshot s,float localY)=>s.Version==1&&s.Player is not (0 or 0xE0000000)&&BmrReferenceV2.Scope(s.Territory,s.Module,s.Phase)&&
        s.PlaneSource is 0 or 1&&In(s.PlaneY,-10000,10000)&&In(s.PlayerY,-10000,10000)&&In(localY,-10000,10000)&&
        (s.PlaneSource!=0||s.PlaneY==s.PlayerY)&&MathF.Abs(s.PlayerY-localY)<=.5f&&s.Events is not null&&s.Events.Length<=MaxRows&&
        s.Events.All(r=>Valid(r,s.Module))&&s.Events.Distinct().Count()==s.Events.Length;
    public static bool TryRead(string? json,uint zone,ulong player,float localY,out Snapshot? snapshot)
    {
        snapshot=null;
        if(!BmrReferenceV2.Supported(zone)||player is 0 or 0xE0000000||!In(localY,-10000,10000)||string.IsNullOrWhiteSpace(json)||json.Length>BmrReferenceV2.MaxJsonChars)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});var root=doc.RootElement;
            if(!Fields(root,"Version","Territory","Player","Module","Phase","State","PlaneSource","PlaneY","PlayerY","Events"))return false;
            var rows=root.GetProperty("Events");
            if(rows.ValueKind!=JsonValueKind.Array||rows.GetArrayLength()>MaxRows)return false;
            foreach(var row in rows.EnumerateArray())if(!Fields(row,"Kind","X","Z","ToX","ToZ","Distance"))return false;
            var decoded=root.Deserialize<Snapshot>();
            if(decoded is null||decoded.Territory!=zone||decoded.Player!=player||!ValidFrame(decoded,localY))return false;
            snapshot=decoded;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }
    // A fixed horizontal ruler, NOT an attack range, player direction, safe
    // position or projected endpoint. Native tether endpoints are exact.
    private static IEnumerable<Segment> Ruler(Row row,float plane)
    {
        Vector3 P(float x,float z)=>new(row.X+x,plane+.04f,row.Z+z);
        yield return new(P(-.4f,0),P(.4f,0));
        yield return new(P(0,-.4f),P(0,.4f));
        for(int i=0;i<8;i++)yield return new(P(row.Distance*i/8,0),P(row.Distance*(i+.5f)/8,0));
        yield return new(P(row.Distance,-.4f),P(row.Distance,.4f));
    }
    public static IReadOnlyList<StyledSegment> Lines(Snapshot? s,float localY,int budget,bool knockbacks,bool tethers,out int rendered)
    {
        rendered=0;
        if(s is null||!ValidFrame(s,localY)||budget<0||budget>DrawEngine.MaxSegments)return [];
        var selected=s.Events.Where(r=>r.Kind==0?knockbacks:tethers).ToArray();
        if(selected.Sum(r=>r.Kind==0?MeasureSegments:1)>budget)return [];
        var result=new List<StyledSegment>();
        foreach(var row in selected)
        {
            if(row.Kind==0)result.AddRange(Ruler(row,s.PlaneY).Select(line=>new StyledSegment(line,KnockbackColor)));
            else result.Add(new StyledSegment(new Segment(new(row.X,s.PlaneY+.04f,row.Z),new(row.ToX,s.PlaneY+.04f,row.ToZ)),TetherColor));
        }
        rendered=selected.Length;return result;
    }
}
