using System.Numerics;
namespace XaiverDraw.Core;

public enum UcobTrigger { Status, PartySpread, SharedSelfCast }
public sealed record UcobExtra(uint Id,UcobTrigger Trigger,string Phase,string Name,uint CasterOid,Shape Shape,float Radius,float Angle,float Width,float Length)
{
    public string Key=>$"733:{Trigger}:{Id}";
    public Rule Geometry=>new(733,Id,Shape,Radius:Radius,Angle:Angle,Width:Width,Length:Length,Color:0xFF67A4FF,
        Anchor:Trigger==UcobTrigger.SharedSelfCast?Anchor.NativeSelfCast:Anchor.NativeObservedTarget);
}
public sealed record UcobPartyActor(ulong Id,uint EntityId,Vector3 Position,bool Alive,bool Stable,
    IReadOnlyList<UcobStatus> Statuses);
public sealed record UcobStatus(uint Id,uint Source,uint Param,float Remaining,uint ReId,uint ReSource,uint ReParam,float ReRemaining)
{
    public bool Thunderstruck=>Id==466&&ReId==Id&&Source==ReSource&&Source is 0 or 0xE0000000&&Param==0&&ReParam==Param&&
        float.IsFinite(Remaining)&&float.IsFinite(ReRemaining)&&Remaining>0&&ReRemaining>0&&Remaining<=60&&ReRemaining<=60&&Math.Abs(Remaining-ReRemaining)<=.10f;
}
public sealed record UcobCastObservation(Cast Cast,uint Oid,bool Stable);
public static class UcobPartyShared
{
    public const uint Territory=733;
    public static IReadOnlyList<UcobExtra> Catalog {get;}=Array.AsReadOnly(new UcobExtra[]{
        new(466,UcobTrigger.Status,"P2","雷擊狀態（當前帶電散開）",0,Shape.Circle,5,90,6,15),
        new(9965,UcobTrigger.PartySpread,"P5","Morn Afah 終局散開（僅首段讀條）",0x1FE8,Shape.Circle,4,90,6,15),
        new(9913,UcobTrigger.SharedSelfCast,"P2／P3 共用","Thermionic Burst（當前讀條扇形）",0x18D6,Shape.Cone,24.5f,22.5f,6,15),
        new(9931,UcobTrigger.SharedSelfCast,"P2／P3 共用","Cauterize 火龍（當前讀條）",0x1FE3,Shape.Rectangle,15,90,20,52),
        new(9932,UcobTrigger.SharedSelfCast,"P2／P3 共用","Cauterize 冰龍（當前讀條）",0x1FE4,Shape.Rectangle,15,90,20,52),
        new(9933,UcobTrigger.SharedSelfCast,"P2／P3 共用","Cauterize 雷龍（當前讀條）",0x1FE5,Shape.Rectangle,15,90,20,52),
        new(9934,UcobTrigger.SharedSelfCast,"P2／P3 共用","Cauterize 闇龍（當前讀條）",0x1FE6,Shape.Rectangle,15,90,20,52),
        new(9935,UcobTrigger.SharedSelfCast,"P2／P3 共用","Cauterize 光龍（當前讀條）",0x1FE7,Shape.Rectangle,15,90,20,52)
    });
    public static IEnumerable<UcobExtra> ForPhase(string phase)=>Catalog.Where(h=>h.Phase.Split('／').Any(p=>StringComparer.Ordinal.Equals(p.Split(' ')[0],phase)));
    public static IEnumerable<UcobExtra> Active(bool enabled,uint zone,bool duty,bool combat,IEnumerable<uint> duties,IEnumerable<string> keys)
    {
        if(!enabled||zone!=Territory||!duty||!combat||!duties.Contains(Territory))return [];
        var set=keys.ToHashSet(StringComparer.Ordinal);return Catalog.Where(x=>set.Contains(x.Key));
    }
    public static IReadOnlyList<StyledSegment> Frame(bool enabled,uint zone,IEnumerable<UcobExtra> selection,
        IReadOnlyList<UcobCastObservation> casts,IReadOnlyList<UcobPartyActor> party,ulong localId,IReadOnlyDictionary<string,uint>? colors=null,OutlineBudget? budget=null)
    {
        if(!enabled||zone!=Territory)return [];
        var rules=selection.Where(Catalog.Contains).Distinct().ToArray();
        budget??=new OutlineBudget();
        var result=new List<StyledSegment>();
        void Shape(UcobExtra r,Vector3 center,float direction=0)
        {
            var geometry=DrawEngine.Geometry(r.Geometry,center,direction);
            if(budget.TryReserve(geometry.Count))
                result.AddRange(geometry.Select(s=>new StyledSegment(s,UltimateVisualStyle.Color(r.Key,r.Geometry.Color,colors))));
        }
        void PartySet(UcobExtra r)
        {
            // The existing proof describes all eight spread circles as one set.
            // Do not make a partially displayed roster look like an assignment.
            var parts=party.Select(p=>DrawEngine.Geometry(r.Geometry,p.Position,0)).ToArray();
            if(parts.Any(g=>g.Count==0))return;
            if(budget.TryReserve(parts.Sum(g=>g.Count),parts.Length))
                foreach(var geometry in parts)
                    result.AddRange(geometry.Select(s=>new StyledSegment(s,UltimateVisualStyle.Color(r.Key,r.Geometry.Color,colors))));
        }
        // Full 8-slot roster and identity required before any party overlay; no guessed/already missing actor.
        bool complete=party.Count==8&&localId!=0&&party.Any(p=>p.Id==localId)&&
            party.Select(p=>p.Id).Distinct().Count()==8&&party.Select(p=>p.EntityId).Distinct().Count()==8&&
            party.All(p=>p.Id!=0&&p.EntityId is not (0 or 0xE0000000)&&p.Stable&&DrawEngine.IsFinite(p.Position));
        var observed=casts.Take(DrawEngine.MaxActors).ToArray();
        var unique=observed.GroupBy(c=>c.Cast.ObjectId).Where(g=>g.Count()==1).Select(g=>g.Single()).ToArray();
        foreach(var r in rules)
        {
            if(r.Trigger==UcobTrigger.Status)
            {
                if(!complete)continue;
                foreach(var p in party.Where(a=>a.Alive&&a.Statuses.Count==1&&a.Statuses[0].Thunderstruck))Shape(r,p.Position);
                continue;
            }
            var matches=unique.Where(o=>o.Oid==r.CasterOid&&o.Cast.Action==r.Id&&o.Cast.Territory==zone).ToArray();
            foreach(var o in matches)
            {
                var c=o.Cast;
                if(!o.Stable)continue;
                if(c.NativeGeometry?.TryAnchor(r.Geometry,c,out var center,out var direction)!=true)continue;
                if(r.Trigger==UcobTrigger.SharedSelfCast)
                {
                    if(c.TargetId!=c.ObjectId)continue;
                    Shape(r,center,direction);
                }
                else if(complete&&party.All(p=>p.Alive)&&matches.Length==1&&c.NativeGeometry.Target==c.TargetId&&
                    party.Any(p=>p.Id==c.TargetId&&p.Position==c.TargetCenter))
                    PartySet(r);
            }
        }
        return result;
    }
}
