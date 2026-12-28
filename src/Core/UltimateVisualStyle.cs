using System.Numerics;
namespace XaiverDraw.Core;

public sealed record UltimateVisualPreview(uint DefaultColor,IReadOnlyList<StyledSegment> Lines);
public static class UltimateVisualStyle
{
    public static Dictionary<string,uint> Normalize(UltimateCatalog catalog,IReadOnlyDictionary<string,uint>? saved)
    {
        var result=new Dictionary<string,uint>(StringComparer.Ordinal);
        if(saved is null||catalog.Error is not null)return result;
        foreach(var option in catalog.Fights.SelectMany(UltimatePhaseSelection.Options))
            if(saved.TryGetValue(option.Key,out uint color))result[option.Key]=color;
        return result;
    }
    public static uint Color(string key,uint defaultColor,IReadOnlyDictionary<string,uint>? overrides)=>
        overrides is not null&&overrides.TryGetValue(key,out uint color)?color:defaultColor;
    public static Rule Tint(Rule rule,IReadOnlyDictionary<string,uint>? overrides)=>
        rule with{Color=Color(UltimateCatalog.Key(rule),rule.Color,overrides)};

    // Pure, local preview of the existing catalog geometry at an abstract origin.
    // No actor/party position, trigger, phase, enabled state or runtime draw call is used.
    public static UltimateVisualPreview? Preview(UltimateCatalog catalog,uint territory,string key,IReadOnlyDictionary<string,uint>? overrides)
    {
        if(catalog.Error is not null)return null;
        var fight=catalog.Fights.SingleOrDefault(f=>f.Territory==territory);
        if(fight is null)return null;
        var cast=fight.Rules.SingleOrDefault(r=>UltimateCatalog.Key(r)==key);
        Rule? shape=cast;
        if(shape is null&&territory==733)
        {
            if(UcobHazards.Catalog.SingleOrDefault(h=>h.Key==key) is {} hazard)
                shape=new Rule(territory,1,Shape.Circle,Radius:hazard.Radius,Color:0xFF67A4FF);
            else if(UcobObjectives.Catalog.SingleOrDefault(h=>h.Key==key) is {} objective)
                shape=new Rule(territory,1,Shape.Circle,Radius:objective.Radius,Color:UcobObjectives.NeutralColor);
            else if(UcobPartyShared.Catalog.SingleOrDefault(h=>h.Key==key) is {} extra)
                shape=extra.Geometry;
            else if(UcobPositionMarks.Catalog.Any(m=>m.Key==key))
            {
                uint initial=UcobPositionMarks.SymbolColor;
                return new(initial,UcobPositionMarks.Symbol(Vector3.Zero,Color(key,initial,overrides)));
            }
        }
        if(shape is null)return null;
        uint tint=Color(key,shape.Color,overrides);
        return new(shape.Color,DrawEngine.Geometry(shape,Vector3.Zero,0).Select(s=>new StyledSegment(s,tint)).ToArray());
    }

    // Fit only the already known symbolic illustration to the local UI rectangle.
    public static IReadOnlyList<StyledSegment> Fit(IReadOnlyList<StyledSegment> source,Vector2 size)
    {
        if(source.Count==0||!float.IsFinite(size.X)||!float.IsFinite(size.Y)||size.X<=24||size.Y<=24||
            source.Any(s=>!DrawEngine.IsFinite(s.Segment.A)||!DrawEngine.IsFinite(s.Segment.B)))return [];
        var points=source.SelectMany(s=>new[]{s.Segment.A,s.Segment.B}).ToArray();
        var min=new Vector2(points.Min(p=>p.X),points.Min(p=>p.Z));var max=new Vector2(points.Max(p=>p.X),points.Max(p=>p.Z));
        var span=max-min;var center=(min+max)/2;
        float scale=Math.Min((size.X-20)/Math.Max(span.X,.01f),(size.Y-20)/Math.Max(span.Y,.01f));
        Vector3 Point(Vector3 p)=>new((p.X-center.X)*scale+size.X/2,0,(p.Z-center.Y)*scale+size.Y/2);
        return source.Select(l=>new StyledSegment(new Segment(Point(l.Segment.A),Point(l.Segment.B)),l.Color)).ToArray();
    }
}
