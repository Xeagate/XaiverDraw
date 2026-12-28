namespace XaiverDraw.Core;

// Source groups are presentation and selection only, not inferred current encounter phases.
public enum UltimateOptionKind { Cast, Hazard, Party, Objective, Position }
public sealed record UltimateOption(string Key,UltimateOptionKind Kind,string PhaseLabel,string Label,string Detail)
{
    public IReadOnlyList<string> Phases=>PhaseLabel.Split('／').Select(p=>p.Split(' ')[0]).ToArray();
    public bool Shared=>Phases.Count>1;
}
public static class UltimatePhaseSelection
{
    static readonly string[] ShapeLabels=["圓形","圓環","扇形","長方形","線段","塔形標記","雷射示意","擊退方向示意"];
    static string CastDetail(Rule r)=>string.Join(" ",new[]{
        UltimateCatalog.Partial.Contains((r.Territory,r.Action))?"僅初始／首段讀條範圍，不含後續連擊、移動、地雷或地板效果。":"",
        r.Anchor is Anchor.NativeSelfCast or Anchor.NativeObservedTarget?"需取得原生有效讀條證明；讀條起始或方向／目標不符即不畫。":"僅在當前相符讀條繪製。",
        r.Territory==777&&r.Action==11078?"只在棘羽仍可被觀察為活著且敵對、正在原生讀條時繪製。":""
    }.Where(x=>x.Length>0));
    public static IReadOnlyList<UltimateOption> Options(UltimateFight fight)
    {
        var options=fight.Phases.SelectMany(p=>p.Rules.Select(r=>new UltimateOption(UltimateCatalog.Key(r),UltimateOptionKind.Cast,p.Name,
            $"{r.Label}　技能 {r.Action}　{ShapeLabels[(int)r.Shape]}",CastDetail(r)))).ToList();
        if(fight.Territory!=733)return options;
        options.AddRange(UcobHazards.Catalog.Select(h=>new UltimateOption(h.Key,UltimateOptionKind.Hazard,h.Phases,
            $"{h.Name}　半徑 {h.Radius} yalms","僅目前存在且狀態一致的地面物件，不預測生成動作、路徑或下一次攻擊。")));
        options.AddRange(UcobPartyShared.Catalog.Select(h=>new UltimateOption(h.Key,UltimateOptionKind.Party,h.Phase,h.Name,
            h.Trigger==UcobTrigger.Status?"需完整隊伍及仍有效的無來源狀態；不推測後續爆炸。":h.Trigger==UcobTrigger.PartySpread?"僅首段原生讀條且八人均存活、身份位置完整一致；不續畫後續傷害。":"只畫已證明的原生自體讀條，不辨識階段、不預測引導。")));
        options.AddRange(UcobObjectives.Catalog.Select(h=>new UltimateOption(h.Key,UltimateOptionKind.Objective,h.Phases,
            $"{h.Name}　半徑 {h.Radius} yalms（淺青輪廓）","只標示已存在且狀態一致的物件輪廓；不表示安全、危險、目前可淨化或分配給任何隊友。")));
        options.AddRange(UcobPositionMarks.Catalog.Select(h=>new UltimateOption(h.Key,UltimateOptionKind.Position,h.Phases,h.Name,
            "淺青十字只標示目前存在且狀態一致的旋風中心；不是半徑、危險區、安全點或移動指示，不預測旋風生成。")));
        return options;
    }
    public static IReadOnlyList<UltimateOption> Independent(IReadOnlyList<UltimateOption> options,string phase)=>
        options.Where(o=>!o.Shared&&o.Phases.Contains(phase,StringComparer.Ordinal)).ToArray();
    public static IReadOnlyList<UltimateOption> Shared(IReadOnlyList<UltimateOption> options)=>
        options.Where(o=>o.Shared).ToArray();
    public static IReadOnlyList<UltimateOption> SharedFor(IReadOnlyList<UltimateOption> options,string phase)=>
        options.Where(o=>o.Shared&&o.Phases.Contains(phase,StringComparer.Ordinal)).ToArray();
    // Reuse exact prior configuration keys and lists. No phase-master persistence,
    // so a newly added rule remains off even when all old rules were selected.
    public static void Set(IEnumerable<UltimateOption> options,bool enabled,Func<UltimateOptionKind,List<string>> selection)
    {
        foreach(var option in options)
        {
            var list=selection(option.Kind);
            if(enabled){if(!list.Contains(option.Key,StringComparer.Ordinal))list.Add(option.Key);}
            else list.RemoveAll(k=>StringComparer.Ordinal.Equals(k,option.Key));
        }
    }
    public static int Count(IEnumerable<UltimateOption> options,Func<UltimateOptionKind,List<string>> selection)=>
        options.Count(o=>selection(o.Kind).Contains(o.Key,StringComparer.Ordinal));
}
