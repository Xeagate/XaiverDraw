using System.Numerics;
namespace XaiverDraw.Core;

/// <summary>Symbolic center marks, not hitboxes, hazard radii, paths or safety guides.</summary>
public sealed record UcobPositionMark(uint Oid,string Phases,string Name)
{
    public string Key=>$"733:position:{Oid:X}";
}
public static class UcobPositionMarks
{
    public const uint Territory=733;
    public const uint SymbolColor=UcobObjectives.NeutralColor;
    // This is a fixed drawing-symbol size (crosshair), NOT a game mechanic radius.
    public const float SymbolHalfLength=.5f;
    public static IReadOnlyList<UcobPositionMark> Catalog {get;}=Array.AsReadOnly(
        new UcobPositionMark[]{new(0x1E8910,"P1／P3／P4 共用","旋風 Twister（已生成中心定位標記）")});
    public static IEnumerable<UcobPositionMark> ForPhase(string phase)=>Catalog.Where(h=>h.Phases.Split('／').Any(p=>StringComparer.Ordinal.Equals(p.Split(' ')[0],phase)));
    public static IEnumerable<UcobPositionMark> Active(bool enabled,uint zone,bool duty,bool combat,IEnumerable<uint> duties,IEnumerable<string> keys)
    {
        if(!enabled||zone!=Territory||!duty||!combat||!duties.Contains(Territory))return [];
        var set=keys.ToHashSet(StringComparer.Ordinal);
        return Catalog.Where(h=>set.Contains(h.Key));
    }
    public static IReadOnlyList<StyledSegment> Frame(bool enabled,uint zone,IEnumerable<UcobPositionMark> rules,IEnumerable<UcobEventSample> samples)
    {
        if(!enabled||zone!=Territory)return [];
        var selected=rules.Where(Catalog.Contains).Distinct().ToDictionary(h=>h.Oid);
        var unique=samples.Take(UcobHazards.MaxObjects).GroupBy(s=>s.Id).Where(g=>g.Count()==1).Select(g=>g.Single());
        var result=new List<StyledSegment>();
        foreach(var s in unique)
        {
            if(!s.ValidFor(zone)||!selected.ContainsKey(s.Oid))continue;
            // Reuse the existing current, exact event-object proof. Never retain a
            // predicted drop, cast offset, guessed hit radius or vanished object.
            var x=new Vector3(SymbolHalfLength,0,0);
            var z=new Vector3(0,0,SymbolHalfLength);
            result.Add(new(new Segment(s.Center-x,s.Center+x),SymbolColor));
            result.Add(new(new Segment(s.Center-z,s.Center+z),SymbolColor));
        }
        return result;
    }
}
