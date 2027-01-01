namespace XaiverDraw.Core;

public enum TargetSignState { Empty, Unknown, Observed }
public readonly record struct TargetSignSlot(int Slot,ulong TargetId,TargetSignState State,string Alias,ActorKind? Kind)
{
    public string Label=>MapTargetSigns.Label(Slot);
}
public readonly record struct MapTargetSign(int Slot,ulong TargetId)
{
    public string Label=>MapTargetSigns.Label(Slot);
    public bool Valid=>Slot is >=0 and <MapTargetSigns.Count&&MapTargetSigns.UsableId(TargetId);
}
public static class MapTargetSigns
{
    public const int Count=17;
    static readonly string[] Labels=["攻擊1","攻擊2","攻擊3","攻擊4","攻擊5","束縛1","束縛2","束縛3","禁止1","禁止2","方形","圓形","十字","三角","攻擊6","攻擊7","攻擊8"];
    public static string Label(int slot)=>slot is >=0 and <Count?Labels[slot]:"";
    public static bool Empty(ulong id)=>id is 0 or 0xE0000000;
    // Do not use low 32-bit entity ID matching; the native typed ID contains additional identity bits.
    public static bool UsableId(ulong id)=>!Empty(id)&&(uint)id is not (0 or 0xE0000000);
    static bool SafeAlias(string? value)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=80&&!value.Any(char.IsControl);
    static string LogAlias(MapActor actor)
    {
        if(actor.Kind==ActorKind.Self)return "自己";
        if(actor.Kind!=ActorKind.Party)return actor.Alias;
        const string prefix="隊友 ";
        if(actor.Alias.StartsWith(prefix,StringComparison.Ordinal) && actor.Alias.Length>prefix.Length)
        {
            var c=actor.Alias[prefix.Length];
            if(c is >= '1' and <= '8' && (actor.Alias.Length==prefix.Length+1||actor.Alias[prefix.Length+1]=='（'))
                return prefix+c;
        }
        return "隊友（已觀察）";
    }
    public static IReadOnlyList<TargetSignSlot>? Bind(IReadOnlyList<ulong>? native,IEnumerable<MapActor> actors,bool logActorsOnly=false)
    {
        if(native is null||native.Count!=Count)return null;
        var observed=actors.Where(a=>a.Valid&&UsableId(a.Id)).GroupBy(a=>a.Id)
            .Where(g=>g.Count()==1).Select(g=>g.Single()).ToDictionary(a=>a.Id);
        var slots=new TargetSignSlot[Count];
        for(int i=0;i<Count;i++)
        {
            var id=native[i];
            if(Empty(id))slots[i]=new(i,0,TargetSignState.Empty,"",null);
            else if(UsableId(id)&&observed.TryGetValue(id,out var a)&&SafeAlias(a.Alias)&&
                (!logActorsOnly||a.Kind is ActorKind.Self or ActorKind.Party or ActorKind.Hostile))
                slots[i]=new(i,id,TargetSignState.Observed,logActorsOnly?LogAlias(a):a.Alias,a.Kind);
            else slots[i]=new(i,id,TargetSignState.Unknown,"",null);
        }
        return slots;
    }
    public static IReadOnlyList<TargetSignSlot>? CompleteSnapshot(IReadOnlyList<TargetSignSlot>? slots)
    {
        if(slots is null||slots.Count!=Count)return null;
        var ordered=slots.OrderBy(s=>s.Slot).ToArray();
        for(int i=0;i<Count;i++)
        {
            var s=ordered[i];
            if(s.Slot!=i||!Enum.IsDefined(s.State))return null;
            if(s.State==TargetSignState.Empty&&(!Empty(s.TargetId)||s.Kind is not null||s.Alias!=""))return null;
            if(s.State==TargetSignState.Unknown&&(Empty(s.TargetId)||s.Kind is not null||s.Alias!=""))return null;
            if(s.State==TargetSignState.Observed&&(!UsableId(s.TargetId)||!SafeAlias(s.Alias)||s.Kind is null||!Enum.IsDefined(s.Kind.Value)))return null;
        }
        return ordered;
    }
    public static IReadOnlyList<MapTargetSign> Visible(IReadOnlyList<TargetSignSlot>? slots)=>
        CompleteSnapshot(slots)?.Where(s=>s.State==TargetSignState.Observed).Select(s=>new MapTargetSign(s.Slot,s.TargetId)).ToArray()??[];
    public static IReadOnlyList<MapTargetSign> NormalizeVisible(IEnumerable<MapTargetSign>? signs,IEnumerable<MapActor> actors)
    {
        if(signs is null)return [];
        var ids=actors.Where(a=>a.Valid&&UsableId(a.Id)).GroupBy(a=>a.Id).Where(g=>g.Count()==1).Select(g=>g.Key).ToHashSet();
        return signs.Where(s=>s.Valid&&ids.Contains(s.TargetId)).GroupBy(s=>s.Slot).Where(g=>g.Count()==1)
            .Select(g=>g.Single()).OrderBy(s=>s.Slot).Take(Count).ToArray();
    }
}
