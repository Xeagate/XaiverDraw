using System.Text.Json;
using System.Text;

namespace XaiverDraw.Core;

public enum FightKind { CastStart, CastVisible, CastStop, StatusGain, StatusLoss, Death, Revive }
public sealed record SeenStatus(uint Id,ulong Source=0);
public sealed record SeenActor(ulong Id,string Alias,ActorKind Kind,bool Dead,uint CastAction,bool Casting,ulong CastTarget,float CastProgress, IReadOnlyList<SeenStatus> Statuses);
public sealed record FightEvent(int Pull,MapIdentity Zone,double Time,string Source,FightKind Kind,string Target,uint Id,string Detail,ActorKind ActorKind);
public sealed record FightPull(int Number,MapIdentity Zone,double Start,bool Combat);
public sealed class FightRecorder
{
    public const int Limit=2000,MaxPulls=32,MaxStatus=60;
    readonly List<FightEvent> events=[];
    readonly List<FightPull> pulls=[];
    readonly Dictionary<ulong,SeenActor> previous=[];
    MapIdentity? zone;
    bool wasCombat, active;
    int sequence;
    double priorTime;
    public IReadOnlyList<FightEvent> Events=>events;
    public IReadOnlyList<FightPull> Pulls=>pulls;
    public void Clear(){events.Clear();pulls.Clear();previous.Clear();zone=null;wasCombat=false;active=false;sequence=0;priorTime=0;}
    public void Update(bool enabled,bool paused,bool dutyOnly,bool inDuty,bool combat,MapIdentity identity,double now,IEnumerable<SeenActor> actors)
    {
        if(!enabled||paused||dutyOnly&&!inDuty||identity.Territory==0||identity.MapId==0||!double.IsFinite(now)||now<0)
        {previous.Clear();active=false;zone=null;return;}
        if(!active||zone!=identity||now<priorTime||combat!=wasCombat)
        {
            previous.Clear();zone=identity;active=true;wasCombat=combat;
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
    }
    public static string ExportJson(IEnumerable<FightEvent> selected)=>JsonSerializer.Serialize(selected.Take(Limit),new JsonSerializerOptions{WriteIndented=true,Converters={new System.Text.Json.Serialization.JsonStringEnumConverter()}});
    public static string ExportText(IEnumerable<FightEvent> selected)
    {
        var b=new StringBuilder("戰鬥段落\t區域\t地圖\t時間\t來源\t事件\t目標\tID\t細節\n");
        foreach(var e in selected.Take(Limit))b.AppendLine($"{e.Pull}\t{e.Zone.Territory}\t{e.Zone.MapId}\t{e.Time:F3}\t{e.Source}\t{e.Kind}\t{e.Target}\t{e.Id}\t{e.Detail}");
        return b.ToString();
    }
}
