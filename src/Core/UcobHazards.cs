using System.Numerics;
namespace XaiverDraw.Core;

// Built-in immutable catalog, separate from cast IDs and custom import rules.
public sealed record UcobHazard(uint Oid,string Phases,string Name,float Radius)
{
    public string Key=>$"733:event:{Oid:X}";
}
public sealed record UcobEventSample(uint Territory,ulong Id,uint Oid,bool EventObject,Vector3 Center,
    ulong NativeId,uint NativeOid,bool NativeEventObject,byte EventState,
    ulong ReId,uint ReOid,bool ReEventObject,Vector3 ReCenter,byte ReEventState,bool NativeStable)
{
    public bool ValidFor(uint zone)=>Territory==zone&&Id is not (0 or 0xE0000000)&&EventObject&&NativeEventObject&&ReEventObject&&NativeStable&&
        NativeId==Id&&ReId==Id&&NativeOid==Oid&&ReOid==Oid&&DrawEngine.IsFinite(Center)&&Center==ReCenter&&
        EventState!=7&&ReEventState==EventState;
}
public static class UcobHazards
{
    public const uint Territory=733;
    public const int MaxObjects=64;
    public static IReadOnlyList<UcobHazard> Catalog {get;}=Array.AsReadOnly(new UcobHazard[]{
        new(0x1E88FE,"P1／P3／P4 共用","液體地獄（已生成地面危害）",6),
        new(0x1E91C1,"P2／P3 共用","超新星（已生成地面危害）",5),
        new(0x1E9663,"P3","大地搖撼（已生成地面危害）",4),
        new(0x1EA7E5,"P3","第七靈災・巴哈姆特之月（已生成地面危害）",8)
    });
    public static IEnumerable<UcobHazard> ForPhase(string phase)=>Catalog.Where(h=>h.Phases.Split('／').Any(p=>StringComparer.Ordinal.Equals(p.Split(' ')[0],phase)));
    public static IEnumerable<UcobHazard> Active(bool enabled,uint zone,bool inDuty,bool inCombat,IEnumerable<uint> duties,IEnumerable<string> keys)
    {
        if(!enabled||zone!=Territory||!inDuty||!inCombat||!duties.Contains(Territory))return [];
        var set=keys.ToHashSet(StringComparer.Ordinal);
        return Catalog.Where(h=>set.Contains(h.Key));
    }
    public static IReadOnlyList<StyledSegment> Frame(bool enabled,uint zone,IEnumerable<UcobHazard> rules,IEnumerable<UcobEventSample> samples,IReadOnlyDictionary<string,uint>? colors=null,OutlineBudget? budget=null)
    {
        if(!enabled||zone!=Territory)return [];
        var selected=rules.Where(Catalog.Contains).Distinct().ToDictionary(h=>h.Oid);
        var observed=samples.Take(MaxObjects).ToArray();
        var unique=observed.GroupBy(s=>s.Id).Where(g=>g.Count()==1).Select(g=>g.Single());
        budget??=new OutlineBudget();
        var result=new List<StyledSegment>();
        foreach(var s in unique)
        {
            if(!s.ValidFor(zone)||!selected.TryGetValue(s.Oid,out var rule))continue;
            // A fresh snapshot every draw, no retained actors, no predictive spawns or paths.
            var shape=new Rule(Territory,1,Shape.Circle,Radius:rule.Radius,Color:UltimateVisualStyle.Color(rule.Key,0xFF67A4FF,colors));
            var geometry=DrawEngine.Geometry(shape,s.Center,0);
            if(budget.TryReserve(geometry.Count))result.AddRange(geometry.Select(x=>new StyledSegment(x,shape.Color)));
        }
        return result;
    }
}
