using System.Numerics;
using System.Text.Json;

namespace XaiverDraw.Core;

public static class BmrCircleReference
{
    public const int MaxRows=64;
    public const uint TowerColor=0xFF59D1E3,BaitColor=0xFF657CF8; // mint-yellow and coral, non-safe
    public sealed record Row(int Kind,float X,float Z,float Radius);
    public sealed record Snapshot(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Circles);
    private static bool In(float v,float lo,float hi)=>float.IsFinite(v)&&v>=lo&&v<=hi;
    private static bool Fields(JsonElement e,params string[] names)
    {
        if(e.ValueKind!=JsonValueKind.Object)return false;
        var keys=e.EnumerateObject().Select(p=>p.Name).ToArray();
        return keys.Length==names.Length&&keys.Distinct(StringComparer.Ordinal).Count()==keys.Length&&keys.All(k=>names.Contains(k,StringComparer.Ordinal));
    }
    public static bool TowerDuty(uint t)=>t is 733 or 887 or 968 or 1122 or 1238 or 1363;
    public static List<uint> NormalizeTowers(IEnumerable<uint>? duties)=>(duties??[]).Where(TowerDuty).Distinct().ToList();
    public static List<uint> NormalizeBaits(IEnumerable<uint>? duties)=>(duties??[]).Where(BmrReferenceV2.Supported).Distinct().ToList();
    private static bool Valid(Row? r)=>r is {Kind:0 or 1}&&In(r.X,-10000,10000)&&In(r.Z,-10000,10000)&&In(r.Radius,.5f,100);
    private static bool ValidFrame(Snapshot s,float localY)=>s.Version==1&&s.Player is not (0 or 0xE0000000)&&BmrReferenceV2.Scope(s.Territory,s.Module,s.Phase)&&
        s.PlaneSource is 0 or 1&&In(s.PlaneY,-10000,10000)&&In(s.PlayerY,-10000,10000)&&In(localY,-10000,10000)&&
        (s.PlaneSource!=0||s.PlaneY==s.PlayerY)&&MathF.Abs(s.PlayerY-localY)<=.5f&&s.Circles is not null&&s.Circles.Length<=MaxRows&&
        s.Circles.All(Valid)&&s.Circles.Distinct().Count()==s.Circles.Length&&
        s.Circles.All(r=>s.Module!="DSW1"&&(r.Kind!=0||TowerDuty(s.Territory)));
    public static bool TryRead(string? json,uint zone,ulong player,float localY,out Snapshot? snapshot)
    {
        snapshot=null;
        if(!BmrReferenceV2.Supported(zone)||player is 0 or 0xE0000000||!In(localY,-10000,10000)||string.IsNullOrWhiteSpace(json)||json.Length>BmrReferenceV2.MaxJsonChars)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});var root=doc.RootElement;
            if(!Fields(root,"Version","Territory","Player","Module","Phase","State","PlaneSource","PlaneY","PlayerY","Circles"))return false;
            var rows=root.GetProperty("Circles");
            if(rows.ValueKind!=JsonValueKind.Array||rows.GetArrayLength()>MaxRows)return false;
            foreach(var row in rows.EnumerateArray())if(!Fields(row,"Kind","X","Z","Radius"))return false;
            var decoded=root.Deserialize<Snapshot>();
            if(decoded is null||decoded.Territory!=zone||decoded.Player!=player||!ValidFrame(decoded,localY))return false;
            snapshot=decoded;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }
    public static IReadOnlyList<StyledSegment> Lines(Snapshot? s,float localY,int budget,bool towers,bool baits,out int rendered)
    {
        rendered=0;
        if(s is null||!ValidFrame(s,localY)||budget<0||budget>DrawEngine.MaxSegments)return [];
        var selected=s.Circles.Where(r=>r.Kind==0?towers:baits).ToArray();
        if(selected.Length*64>budget)return [];
        var result=new List<StyledSegment>();
        foreach(var row in selected)
        {
            var lines=DrawEngine.Geometry(new Rule(s.Territory,1,Shape.Circle,Radius:row.Radius),new Vector3(row.X,s.PlaneY,row.Z),0);
            if(lines.Count!=64)return [];
            result.AddRange(lines.Select(line=>new StyledSegment(line,row.Kind==0?TowerColor:BaitColor)));
        }
        rendered=selected.Length;return result;
    }
}
