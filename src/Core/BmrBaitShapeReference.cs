using System.Numerics;
using System.Text.Json;

namespace XaiverDraw.Core;

public static class BmrBaitShapeReference
{
    public const int MaxRows=64;
    public const uint Color=0xFF657CF8;
    public sealed record Row(int Kind,float X,float Z,float Rotation);
    public sealed record Snapshot(int Version,uint Territory,ulong Player,string Module,int Phase,uint State,int PlaneSource,float PlaneY,float PlayerY,Row[] Baits);
    private static bool In(float f,float lo,float hi)=>float.IsFinite(f)&&f>=lo&&f<=hi;
    private static bool Fields(JsonElement e,params string[] names)
    {
        if(e.ValueKind!=JsonValueKind.Object)return false;
        var keys=e.EnumerateObject().Select(p=>p.Name).ToArray();
        return keys.Length==names.Length&&keys.Distinct(StringComparer.Ordinal).Count()==keys.Length&&keys.All(k=>names.Contains(k,StringComparer.Ordinal));
    }
    public static bool Supported(uint t)=>t is 968 or 1122 or 1363;
    public static List<uint> Normalize(IEnumerable<uint>? duties)=>(duties??[]).Where(Supported).Distinct().ToList();
    private static bool Valid(Row? r,string key)=>r is not null&&In(r.X,-10000,10000)&&In(r.Z,-10000,10000)&&In(r.Rotation,-MathF.Tau*2,MathF.Tau*2)&&
        (key,r.Kind) is ("DSW1",0 or 1) or ("TOP",2) or ("DMU",3);
    private static bool ValidFrame(Snapshot s,float localY)=>s.Version==1&&s.Player is not (0 or 0xE0000000)&&Supported(s.Territory)&&s.Module is "DSW1" or "TOP" or "DMU"&&BmrReferenceV2.Scope(s.Territory,s.Module,s.Phase)&&
        s.PlaneSource is 0 or 1&&In(s.PlaneY,-10000,10000)&&In(s.PlayerY,-10000,10000)&&In(localY,-10000,10000)&&
        (s.PlaneSource!=0||s.PlaneY==s.PlayerY)&&MathF.Abs(s.PlayerY-localY)<=.5f&&s.Baits is not null&&s.Baits.Length<=MaxRows&&
        s.Baits.All(r=>Valid(r,s.Module))&&s.Baits.Distinct().Count()==s.Baits.Length;
    public static bool TryRead(string? json,uint zone,ulong player,float localY,out Snapshot? snapshot)
    {
        snapshot=null;
        if(!Supported(zone)||player is 0 or 0xE0000000||!In(localY,-10000,10000)||string.IsNullOrWhiteSpace(json)||json.Length>BmrReferenceV2.MaxJsonChars)return false;
        try
        {
            using var doc=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=4});var root=doc.RootElement;
            if(!Fields(root,"Version","Territory","Player","Module","Phase","State","PlaneSource","PlaneY","PlayerY","Baits"))return false;
            var rows=root.GetProperty("Baits");
            if(rows.ValueKind!=JsonValueKind.Array||rows.GetArrayLength()>MaxRows)return false;
            foreach(var row in rows.EnumerateArray())if(!Fields(row,"Kind","X","Z","Rotation"))return false;
            var decoded=root.Deserialize<Snapshot>();
            if(decoded is null||decoded.Territory!=zone||decoded.Player!=player||!ValidFrame(decoded,localY))return false;
            snapshot=decoded;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }
    public static IReadOnlyList<StyledSegment> Lines(Snapshot? s,float localY,int budget,out int rendered)
    {
        rendered=0;
        if(s is null||!ValidFrame(s,localY)||budget<0||budget>DrawEngine.MaxSegments)return [];
        var result=new List<StyledSegment>();
        foreach(var r in s.Baits)
        {
            var center=new Vector3(r.X,s.PlaneY,r.Z);
            IReadOnlyList<Segment> lines;
            if(r.Kind is 0 or 3)
            {
                // Dedicated exact whitelist, so DMU's native 125 range can be
                // represented without raising limits on any existing rule.
                float length=r.Kind==0?80:125,w=r.Kind==0?4:3;
                Vector3 P(float side,float forward)=>center+new Vector3(
                    MathF.Cos(r.Rotation)*side+MathF.Sin(r.Rotation)*forward,.04f,
                    -MathF.Sin(r.Rotation)*side+MathF.Cos(r.Rotation)*forward);
                Vector3[] corners=[P(-w,0),P(w,0),P(w,length),P(-w,length)];
                lines=Enumerable.Range(0,4).Select(i=>new Segment(corners[i],corners[(i+1)%4])).ToArray();
            }
            else lines=DrawEngine.Geometry(new Rule(s.Territory,1,Shape.Cone,Radius:r.Kind==1?16:100,Angle:90),center,r.Rotation);
            if(lines.Count!=(r.Kind is 0 or 3?4:18)||result.Count+lines.Count>budget)return [];
            result.AddRange(lines.Select(line=>new StyledSegment(line,Color)));
        }
        rendered=s.Baits.Length;return result;
    }
}
