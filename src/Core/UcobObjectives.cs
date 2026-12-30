namespace XaiverDraw.Core;

// Observation-only outlines of existing map objects, never danger/safe/assignment claims.
public sealed record UcobObjective(uint Oid,string Phases,string Name,float Radius)
{
    public string Key=>$"733:objective:{Oid:X}";
}
public static class UcobObjectives
{
    public const uint Territory=733;
    // ABGR neutral cyan: intentionally different from orange hazard lines.
    public const uint NeutralColor=0xFFE5CC80;
    public static IReadOnlyList<UcobObjective> Catalog {get;}=Array.AsReadOnly(new UcobObjective[]{
        new(0x1E88FF,"P1／P3／P4 共用","拘束裝置（Neurolink）實體輪廓",2),
        new(0x1E91D4,"P2","救贖之翼（Salvation）池實體輪廓",1)
    });
    public static IEnumerable<UcobObjective> ForPhase(string phase)=>Catalog.Where(h=>h.Phases.Split('／').Any(p=>StringComparer.Ordinal.Equals(p.Split(' ')[0],phase)));
    public static IEnumerable<UcobObjective> Active(bool enabled,uint zone,bool duty,bool combat,IEnumerable<uint> duties,IEnumerable<string> keys)
    {
        if(!enabled||zone!=Territory||!duty||!combat||!duties.Contains(Territory))return [];
        var set=keys.ToHashSet(StringComparer.Ordinal);
        return Catalog.Where(h=>set.Contains(h.Key));
    }
    public static IReadOnlyList<StyledSegment> Frame(bool enabled,uint zone,IEnumerable<UcobObjective> rules,IEnumerable<UcobEventSample> samples,IReadOnlyDictionary<string,uint>? colors=null,OutlineBudget? budget=null)
    {
        if(!enabled||zone!=Territory)return [];
        var selected=rules.Where(Catalog.Contains).Distinct().ToDictionary(h=>h.Oid);
        var unique=samples.Take(UcobHazards.MaxObjects).GroupBy(s=>s.Id).Where(g=>g.Count()==1).Select(g=>g.Single());
        budget??=new OutlineBudget();
        var result=new List<StyledSegment>();
        foreach(var s in unique)
        {
            if(!s.ValidFor(zone)||!selected.TryGetValue(s.Oid,out var rule))continue;
            var circle=new Rule(Territory,1,Shape.Circle,Radius:rule.Radius,Color:UltimateVisualStyle.Color(rule.Key,NeutralColor,colors));
            var geometry=DrawEngine.Geometry(circle,s.Center,0);
            if(budget.TryReserve(geometry.Count))result.AddRange(geometry.Select(x=>new StyledSegment(x,circle.Color)));
        }
        return result;
    }
}
