using System.Text.Json;
using System.Text;

namespace XaiverDraw.Core;

public enum FightKind { CastStart, CastVisible, CastStop, StatusGain, StatusLoss, Death, Revive, WaymarkPlaced, WaymarkMoved, WaymarkRemoved, TargetSignPlaced, TargetSignChanged, TargetSignRemoved }
public enum FightCategory { Cast, Status, Life, FieldWaymark, TargetSign }
public sealed record SeenStatus(uint Id,ulong Source=0);
public sealed record SeenActor(ulong Id,string Alias,ActorKind Kind,bool Dead,uint CastAction,bool Casting,ulong CastTarget,float CastProgress, IReadOnlyList<SeenStatus> Statuses);
public sealed record FightEvent(int Pull,MapIdentity Zone,double Time,string Source,FightKind Kind,string Target,uint Id,string Detail,ActorKind? ActorKind);
public sealed record FightPull(int Number,MapIdentity Zone,double Start,bool Combat);
public sealed class FightRecorder
{
    public const int Limit=2000,MaxPulls=32,MaxStatus=60;
    readonly List<FightEvent> events=[];
    readonly List<FightPull> pulls=[];
    readonly Dictionary<ulong,SeenActor> previous=[];
    IReadOnlyList<MapWaymark>? previousWaymarks;
    double previousWaymarkTime;
    IReadOnlyList<TargetSignSlot>? previousTargetSigns;
    double previousTargetSignTime;
    const double MaxWaymarkGap=.65;
    MapIdentity? zone;
    bool wasCombat, active;
    int sequence;
    double priorTime;
    public IReadOnlyList<FightEvent> Events=>events;
    public IReadOnlyList<FightPull> Pulls=>pulls;
    void ResetWaymarks(){previousWaymarks=null;previousWaymarkTime=0;}
    void ResetTargetSigns(){previousTargetSigns=null;previousTargetSignTime=0;}
    public void Clear(){ResetWaymarks();ResetTargetSigns();events.Clear();pulls.Clear();previous.Clear();zone=null;wasCombat=false;active=false;sequence=0;priorTime=0;}
    public void Update(bool enabled,bool paused,bool dutyOnly,bool inDuty,bool combat,MapIdentity identity,double now,IEnumerable<SeenActor> actors,IReadOnlyList<MapWaymark>? waymarks=null,IReadOnlyList<TargetSignSlot>? targetSigns=null)
    {
        if(!enabled||paused||dutyOnly&&!inDuty||identity.Territory==0||identity.MapId==0||!double.IsFinite(now)||now<0)
        {ResetWaymarks();ResetTargetSigns();previous.Clear();active=false;zone=null;return;}
        if(!active||zone!=identity||now<priorTime||combat!=wasCombat)
        {
            ResetWaymarks();ResetTargetSigns();previous.Clear();zone=identity;active=true;wasCombat=combat;
            pulls.Add(new(++sequence,identity,now,combat));
            if(pulls.Count>MaxPulls){int oldest=pulls[0].Number;pulls.RemoveAt(0);events.RemoveAll(e=>e.Pull==oldest);}
        }
        priorTime=now;
        var observed=actors.Where(a=>a.Id!=0&&!string.IsNullOrWhiteSpace(a.Alias)&&a.Alias.Length<=80)
            .DistinctBy(a=>a.Id).Take(MapRecording.MaxActors).ToDictionary(a=>a.Id,a=>a with{Statuses=a.Statuses.Where(s=>s.Id>0).DistinctBy(s=>s.Id).Take(MaxStatus).ToArray()});
        string Alias(ulong id)=>observed.TryGetValue(id,out var a)?a.Alias:previous.TryGetValue(id,out a)?a.Alias:"未確認";
        void Add(SeenActor a,FightKind k,string t,uint id,string detail,string? source=null)
        {
            events.Add(new(sequence,identity,now,source??a.Alias,k,t,id,detail,a.Kind));
            if(events.Count>Limit)events.RemoveAt(0);
        }
        foreach(var actor in observed.Values)
        {
            var seen=previous.TryGetValue(actor.Id,out var old);
            bool cast=actor.Casting&&actor.CastAction>0&&float.IsFinite(actor.CastProgress)&&actor.CastProgress>=0;
            bool oldCast=seen&&old!.Casting&&old.CastAction>0&&float.IsFinite(old.CastProgress)&&old.CastProgress>=0;
            bool newCast=cast&&(!oldCast||actor.CastAction!=old!.CastAction||actor.CastProgress+.15f<old.CastProgress);
            if(oldCast&&(!cast||newCast))Add(actor,FightKind.CastStop,Alias(old!.CastTarget),old.CastAction,"上一個讀條已不再可見；未判定命中或中斷");
            if(newCast)Add(actor,seen?FightKind.CastStart:FightKind.CastVisible,Alias(actor.CastTarget),actor.CastAction,
                seen?"觀察到讀條變更，非實際封包時刻":"加入觀察時已在讀條");
            if(!seen)continue;
            if(actor.Dead!=old!.Dead)Add(actor,actor.Dead?FightKind.Death:FightKind.Revive,actor.Alias,0,actor.Dead?"死亡狀態已出現":"死亡狀態已解除");
            foreach(var status in actor.Statuses.Where(s=>!old.Statuses.Any(o=>o.Id==s.Id)))Add(actor,FightKind.StatusGain,actor.Alias,status.Id,"觀察到狀態新增",Alias(status.Source));
            foreach(var status in old.Statuses.Where(s=>!actor.Statuses.Any(o=>o.Id==s.Id)))Add(actor,FightKind.StatusLoss,actor.Alias,status.Id,"觀察到狀態消失",Alias(status.Source));
        }
        previous.Clear();foreach(var x in observed)previous[x.Key]=x.Value;
        ObserveWaymarks(inDuty?waymarks:null,identity,now);
        ObserveTargetSigns(inDuty?targetSigns:null,identity,now);
    }
    static string PositionText(MapWaymark mark)=>FormattableString.Invariant($"X {mark.Position.X:F3} Y {mark.Position.Y:F3} Z {mark.Position.Z:F3}");
    void ObserveWaymarks(IReadOnlyList<MapWaymark>? observed,MapIdentity identity,double now)
    {
        var snapshot=MapFieldWaymarks.CompleteSnapshot(observed);
        if(snapshot is null){ResetWaymarks();return;}
        var before=previousWaymarks;
        bool contiguous=before is not null&&now>=previousWaymarkTime&&now-previousWaymarkTime<=MaxWaymarkGap;
        previousWaymarks=snapshot;previousWaymarkTime=now;
        if(!contiguous)return; // Baseline, never invent placement/removal from a first or resumed sample.
        var old=before!.ToDictionary(m=>m.Slot);var current=snapshot.ToDictionary(m=>m.Slot);
        void Add(MapWaymark mark,FightKind kind,string detail)
        {
            // Field marks are world observations: no NPC, player identity, fabricated action id or actor attribution.
            events.Add(new(sequence,identity,now,"場地標點",kind,mark.Label,0,detail,null));
            if(events.Count>Limit)events.RemoveAt(0);
        }
        for(int slot=0;slot<MapFieldWaymarks.Count;slot++)
        {
            bool had=old.TryGetValue(slot,out var prev), has=current.TryGetValue(slot,out var next);
            if(!had&&has)Add(next,FightKind.WaymarkPlaced,"觀察到場標新增："+PositionText(next));
            else if(had&&!has)Add(prev,FightKind.WaymarkRemoved,"觀察到場標消失；原位置："+PositionText(prev));
            else if(had&&has&&prev.Position!=next.Position)Add(next,FightKind.WaymarkMoved,"觀察到場標位置改變："+PositionText(prev)+" → "+PositionText(next));
        }
    }
    void ObserveTargetSigns(IReadOnlyList<TargetSignSlot>? observed,MapIdentity identity,double now)
    {
        var snapshot=MapTargetSigns.CompleteSnapshot(observed);
        if(snapshot is null){ResetTargetSigns();return;}
        var before=previousTargetSigns;
        bool contiguous=before is not null&&now>=previousTargetSignTime&&now-previousTargetSignTime<=MaxWaymarkGap;
        previousTargetSigns=snapshot;previousTargetSignTime=now;
        if(!contiguous)return;
        void Add(TargetSignSlot sign,FightKind kind,string detail)
        {
            // Alias is the existing anonymous map alias; no player name, native ID, actor attribution, or action number is exported.
            events.Add(new(sequence,identity,now,"目標標記 "+sign.Label,kind,sign.Alias,0,detail,sign.Kind));
            if(events.Count>Limit)events.RemoveAt(0);
        }
        for(int i=0;i<MapTargetSigns.Count;i++)
        {
            var prev=before![i];var next=snapshot[i];
            if(prev.State==TargetSignState.Unknown||next.State==TargetSignState.Unknown)continue;
            if(prev.State==TargetSignState.Empty&&next.State==TargetSignState.Observed)
                Add(next,FightKind.TargetSignPlaced,"觀察到目標標記新增");
            else if(prev.State==TargetSignState.Observed&&next.State==TargetSignState.Empty)
                Add(prev,FightKind.TargetSignRemoved,"觀察到原生標記槽清空");
            else if(prev.State==TargetSignState.Observed&&next.State==TargetSignState.Observed&&prev.TargetId!=next.TargetId)
                Add(next,FightKind.TargetSignChanged,"觀察到目標改變："+prev.Alias+" → "+next.Alias);
        }
    }
    public static FightCategory Category(FightKind kind)=>kind switch
    {
        FightKind.CastStart or FightKind.CastVisible or FightKind.CastStop=>FightCategory.Cast,
        FightKind.StatusGain or FightKind.StatusLoss=>FightCategory.Status,
        FightKind.Death or FightKind.Revive=>FightCategory.Life,
        FightKind.TargetSignPlaced or FightKind.TargetSignChanged or FightKind.TargetSignRemoved=>FightCategory.TargetSign,
        _=>FightCategory.FieldWaymark,
    };
    public static bool MatchesCategory(FightEvent evt,int category)
        => category<0||Enum.IsDefined((FightCategory)category)&&Category(evt.Kind)==(FightCategory)category;
    // Kept separate from action/status catalog lookup.
    public static bool IsCatalogEvidence(FightEvent evt)
        => evt.Id>0&&(evt.Kind is FightKind.StatusGain or FightKind.StatusLoss||
            (evt.ActorKind==ActorKind.Hostile&&Category(evt.Kind)==FightCategory.Cast));
    public static string ExportJson(IEnumerable<FightEvent> selected)=>JsonSerializer.Serialize(selected.Take(Limit),new JsonSerializerOptions{WriteIndented=true,Converters={new System.Text.Json.Serialization.JsonStringEnumConverter()}});
    public static string ExportText(IEnumerable<FightEvent> selected)
    {
        var b=new StringBuilder("戰鬥段落\t區域\t地圖\t時間\t來源\t事件\t目標\tID\t細節\n");
        foreach(var e in selected.Take(Limit))b.AppendLine($"{e.Pull}\t{e.Zone.Territory}\t{e.Zone.MapId}\t{e.Time:F3}\t{e.Source}\t{e.Kind}\t{e.Target}\t{e.Id}\t{e.Detail}");
        return b.ToString();
    }
}
