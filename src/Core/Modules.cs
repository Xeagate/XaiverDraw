using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace XaiverDraw.Core;
public record ModuleKey(uint Territory,string Name);
public record StyledSegment(Segment Segment,uint Color);
public record ModuleShare(int Schema,uint Territory,string Name,Rule[] Rules);
public static class ModuleLibrary
{
    public const int MaxShareBytes=65536, MaxModuleRules=64;
    static readonly JsonSerializerOptions Options=new() { UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow, MaxDepth=8, WriteIndented=true };
    public static readonly IReadOnlyList<Rule> Templates=Array.AsReadOnly(Enum.GetValues<Shape>().Select(s=>new Rule(0,0,s,Label:s.ToString())).ToArray());
    public static bool Valid(ModuleShare? m) => m is {Schema:1,Territory:>0 and <=int.MaxValue,Name:{Length:>0 and <=48},Rules:{Length:>0 and <=MaxModuleRules}} &&
        !string.IsNullOrWhiteSpace(m.Name) && !m.Name.Any(char.IsControl) && m.Rules.All(r=>r is not null && r.Valid && !r.HasNpcMatcher && !r.Label.Any(char.IsControl) && r.Territory==m.Territory && r.Module==m.Name) &&
        m.Rules.GroupBy(r=>r.Action).All(g=>g.Count()<=8) && m.Rules.Distinct().Count()==m.Rules.Length;
    public static string Export(ModuleShare m) => Valid(m)?JsonSerializer.Serialize(m,Options):throw new ArgumentException("規則資料無效");
    public static bool TryImport(string text,out ModuleShare? share)
    {
        share=null;
        if(text is null || text.Length>MaxShareBytes || Encoding.UTF8.GetByteCount(text)>MaxShareBytes) return false;
        try
        {
            using var doc=JsonDocument.Parse(text,new JsonDocumentOptions{MaxDepth=8});
            if(!Unique(doc.RootElement) || doc.RootElement.ValueKind!=JsonValueKind.Object ||
                !doc.RootElement.TryGetProperty("Schema",out _) || !doc.RootElement.TryGetProperty("Territory",out _) ||
                !doc.RootElement.TryGetProperty("Name",out _) || !doc.RootElement.TryGetProperty("Rules",out var rr) || rr.ValueKind!=JsonValueKind.Array) return false;
            string[] fields=["Territory","Action","Shape","Radius","Inner","Angle","Width","Length","Enabled","Label","Module","Color","Anchor","FixedX","FixedY","FixedZ","Heading","Delay","Duration"];
            if(rr.EnumerateArray().Any(x=>x.ValueKind!=JsonValueKind.Object || fields.Any(f=>!x.TryGetProperty(f,out _))))return false;
            var m=JsonSerializer.Deserialize<ModuleShare>(text,Options);
            if(!Valid(m))return false;
            share=m;return true;
        }
        catch(JsonException){return false;}
        catch(NotSupportedException){return false;}
    }
    static bool Unique(JsonElement e)
    {
        if(e.ValueKind==JsonValueKind.Object){var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var p in e.EnumerateObject())if(!names.Add(p.Name)||!Unique(p.Value))return false;}
        if(e.ValueKind==JsonValueKind.Array)foreach(var x in e.EnumerateArray())if(!Unique(x))return false;
        return true;
    }
}
public sealed class RuleFrames
{
    // Timing is relative to first *observed* active cast, not a prediction of damage or completion.
    readonly Dictionary<ulong,Cast> previous=[];
    readonly List<(Rule rule,Cast cast,double start)> timed=[];
    uint territory;
    double priorTime;
    public void Reset(){previous.Clear();timed.Clear();territory=0;priorTime=0;}
    public IReadOnlyList<StyledSegment> Draw(bool active,uint t,IEnumerable<Rule> rules,IEnumerable<Cast> actors,Vector3 local,float localYaw,double now,OutlineBudget? budget=null)
    {
        if(!active || t==0 || !double.IsFinite(now)){Reset();return [];}
        if(territory!=t || now<priorTime){Reset();territory=t;} priorTime=now;
        var enabled=rules.Take(DrawEngine.MaxRules).Where(r=>r.Valid&&r.Enabled&&r.Territory==t).Distinct().ToArray();
        var casts=actors.Take(DrawEngine.MaxActors).Where(c=>DrawEngine.Matches(new(t,c.Action,Shape.Circle),c)).DistinctBy(c=>c.ObjectId).ToArray();
        budget??=new OutlineBudget();
        var result=new List<StyledSegment>();
        void Add(Rule r,Cast c,Vector3 l,float yaw)
        {
            if(!TryAnchor(r,c,l,yaw,out var p,out var f))return;
            var geometry=DrawEngine.Geometry(r,p,f);
            if(budget.TryReserve(geometry.Count))
                result.AddRange(geometry.Select(x=>new StyledSegment(x,r.Color)));
        }
        timed.RemoveAll(x=>now>=x.start+x.rule.Delay+x.rule.Duration || !enabled.Contains(x.rule));
        foreach(var c in casts)
        {
            bool onset=!previous.TryGetValue(c.ObjectId,out var last)||last.Action!=c.Action||c.Current+.15f<last.Current;
            foreach(var r in enabled.Where(r=>DrawEngine.Matches(r,c)).Take(8))
            {
                if(r.Duration==0)Add(r,c,local,localYaw);
                else if(onset && timed.Count<256 && TryAnchor(r,c,local,localYaw,out var p,out var f))
                {
                    // Pin the observed location and heading. No following of an unobserved actor after cast ends.
                    // Keep original rule identity for disable/delete and store snapshot as caster fields.
                    timed.Add((r,c with{Center=p,Facing=f,TargetCenter=p,TargetFacing=f},now));
                }
            }
        }
        foreach(var x in timed) if(now>=x.start+x.rule.Delay && now<x.start+x.rule.Delay+x.rule.Duration)
        {
            var pinned=x.rule with{Anchor=Anchor.Caster,Heading=0};
            Add(pinned,x.cast,local,localYaw);
        }
        previous.Clear();foreach(var c in casts)previous[c.ObjectId]=c;
        return result;
    }
    public static bool TryAnchor(Rule r,Cast c,Vector3 local,float localYaw,out Vector3 position,out float direction)
    {
        position=c.Center;direction=c.Facing;
        switch(r.Anchor){
            case Anchor.Local:position=local;direction=localYaw;break;
            case Anchor.ObservedTarget:
                if(c.TargetCenter is not {} p || c.TargetFacing is not {} f)return false;
                position=p;direction=f;break;
            case Anchor.Fixed:position=new(r.FixedX,r.FixedY,r.FixedZ);direction=0;break;
            case Anchor.Caster:
                if(r.HasNpcMatcher&&!NpcLocalPose.TryApply(r,position,direction,out position,out direction))return false;
                break;
            case Anchor.NativeSelfCast:
            case Anchor.NativeObservedTarget:
                return c.NativeGeometry?.TryAnchor(r,c,out position,out direction)==true;
            default:return false;
        }
        direction+=r.Heading*MathF.PI/180;
        return DrawEngine.IsFinite(position)&&float.IsFinite(direction);
    }
}
