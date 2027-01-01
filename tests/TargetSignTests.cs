using System.Numerics;
using XaiverDraw.Core;

static class TargetSignTests
{
    public static void Run(Action<bool,string> check)
    {
        const ulong self=0x100000001,party=0x200000001,enemy=2,other=3;
        var me=new MapActor(self,ActorKind.Self,Vector3.Zero,0,false,false,Alias:"自己（PLD）");
        var ally=new MapActor(party,ActorKind.Party,new(3,0,4),0,false,false,Alias:"隊友 2（private name）");
        var foe=new MapActor(enemy,ActorKind.Hostile,new(5,0,6),0,false,false,Alias:"敵方 #123");
        var nearby=new MapActor(other,ActorKind.OtherPlayer,new(6,0,5),0,false,false,Alias:"附近玩家 1");
        MapActor[] actors=[me,ally,foe,nearby];
        ulong[] Slots(params (int Slot,ulong Id)[] ids){var values=new ulong[MapTargetSigns.Count];foreach(var v in ids)values[v.Slot]=v.Id;return values;}
        var labels=Enumerable.Range(0,17).Select(MapTargetSigns.Label).ToArray();
        check(labels.SequenceEqual(new[]{"攻擊1","攻擊2","攻擊3","攻擊4","攻擊5","束縛1","束縛2","束縛3","禁止1","禁止2","方形","圓形","十字","三角","攻擊6","攻擊7","攻擊8"}),"17 source-ordered target markers");
        var marks=MapTargetSigns.Bind(Slots((0,self),(5,party),(9,enemy),(16,other)),actors)!;
        check(MapTargetSigns.Visible(marks).Select(s=>s.TargetId).SequenceEqual(new[]{self,party,enemy,other}),"target mark binds exact full observed identity");
        check(MapTargetSigns.Bind(Slots((0,1)),actors)![0].State==TargetSignState.Unknown,"same low uint not treated as exact game object id");
        check(MapTargetSigns.Bind(Slots((0,0xE0000000),(1,0x1E0000000)),actors)![0].State==TargetSignState.Empty&&MapTargetSigns.Bind(Slots((1,0x1E0000000)),actors)![1].State==TargetSignState.Unknown,"native empty sentinel distinct from ambiguous typed id");
        check(MapTargetSigns.Bind(Slots((0,self)),[me,me])![0].State==TargetSignState.Unknown,"duplicate observed actor identity fails closed");
        check(MapTargetSigns.Bind(null,actors)==null&&MapTargetSigns.Bind(new ulong[16],actors)==null,"invalid native slot count not empty");
        var log=MapTargetSigns.Bind(Slots((0,self),(1,party),(2,enemy),(3,other)),actors,true)!;
        check(log[0].Alias=="自己"&&log[1].Alias=="隊友 2"&&log[2].Alias=="敵方 #123"&&log[3].State==TargetSignState.Unknown,"anonymous target log excludes nearby players and labels");
        check(MapTargetSigns.CompleteSnapshot(log) is not null&&MapTargetSigns.CompleteSnapshot(log.Take(16).ToArray()) is null,"strict valid full snapshot");
        var ambiguous=log.ToArray();ambiguous[0]=ambiguous[1];check(MapTargetSigns.CompleteSnapshot(ambiguous)==null,"duplicate marker slot rejected");
        var map=new MapIdentity(733,1);var nextMap=new MapIdentity(733,2);var rec=new MapRecording();
        var visible=MapTargetSigns.Visible(marks);
        check(rec.Capture(true,map,0,actors,[],[],[],visible)&&rec.At(0)!.TargetSigns!.Count==4,"capture target signs with same frame actors");
        check(rec.Capture(true,map,.2,[me,foe],[],[],[],visible)&&rec.At(1)!.TargetSigns!.Count==2&&rec.At(0)!.TargetSigns!.Count==4,"replay only exact historical identities");
        check(rec.Capture(true,nextMap,.3,[me],[],[],[])&&rec.At(2)!.TargetSigns!.Count==0,"new map no carry-over");
        rec.Clear();check(rec.Frames.Count==0,"clear drops target sign snapshots");
        var fight=new FightRecorder();
        void Update(double t,IReadOnlyList<ulong>? raw,MapActor[]? observed=null,bool enabled=true,bool paused=false,bool combat=true,MapIdentity? identity=null,bool inDuty=true)
            =>fight.Update(enabled,paused,false,inDuty,combat,identity??map,t,[],null,MapTargetSigns.Bind(raw,observed??actors,true));
        Update(0,Slots((0,self)));check(fight.Events.Count==0,"target first sample baseline");
        Update(.1,Slots((0,self)));check(fight.Events.Count==0,"unchanged target sign");
        Update(.2,Slots((0,self),(1,party)));check(fight.Events.Count==1&&fight.Events[^1].Kind==FightKind.TargetSignPlaced&&fight.Events[^1].Target=="隊友 2","known placed target sign");
        Update(.3,Slots((0,self),(1,enemy)));check(fight.Events.Count==2&&fight.Events[^1].Kind==FightKind.TargetSignChanged&&fight.Events[^1].Detail.Contains("隊友 2 → 敵方 #123"),"target sign reassign with both observed");
        Update(.4,Slots((0,self)));check(fight.Events.Count==3&&fight.Events[^1].Kind==FightKind.TargetSignRemoved,"confirmed empty slot removes marker");
        int n=fight.Events.Count;Update(.5,Slots((0,self)),[foe]);Update(.6,Slots((0,self)));check(fight.Events.Count==n,"actor visibility loss/return no false removal or placement");
        Update(.7,Slots((0,self)),[foe]);Update(.8,Slots());check(fight.Events.Count==n,"unknown prior actor and empty slot do not invent event");
        Update(.9,Slots((0,self)));check(fight.Events.Count==n+1,"valid empty to observed target");
        n=fight.Events.Count;Update(1,null);Update(1.1,Slots());check(fight.Events.Count==n,"native unavailable not removal");
        Update(1.2,Slots((0,self)));n=fight.Events.Count;Update(1.3,Slots(),paused:true);Update(1.4,Slots());check(fight.Events.Count==n,"pause baseline");
        Update(1.5,Slots((0,self)));n=fight.Events.Count;Update(1.6,Slots(),enabled:false);Update(1.7,Slots());check(fight.Events.Count==n,"disable baseline");
        Update(1.8,Slots((0,self)));n=fight.Events.Count;Update(1.9,Slots(),identity:nextMap);check(fight.Events.Count==n,"target map boundary");
        Update(2,Slots((0,self)),identity:nextMap);n=fight.Events.Count;Update(2.1,Slots(),identity:nextMap,combat:false);check(fight.Events.Count==n,"target combat segment boundary");
        Update(2.2,Slots((0,self)),identity:nextMap,combat:false);n=fight.Events.Count;Update(3,Slots(),identity:nextMap,combat:false);check(fight.Events.Count==n,"target sample gap resets");
        Update(3.1,Slots((0,other)),identity:nextMap,combat:false);Update(3.2,Slots(),identity:nextMap,combat:false);check(fight.Events.Count==n,"untracked nearby player no event");
        check(fight.Events.All(e=>e.Id==0&&!FightRecorder.IsCatalogEvidence(e)&&FightRecorder.MatchesCategory(e,(int)FightCategory.TargetSign)),"target signs cannot pollute skill catalog");
        string json=FightRecorder.ExportJson(fight.Events);check(!json.Contains("private name")&&!json.Contains("ObjectId")&&!json.Contains("TargetId")&&!json.Contains("4294967297")&&!json.Contains("8589934593"),"no native identity or name in export");
        fight.Clear();Update(0,Slots((0,self)));check(fight.Events.Count==0,"clear resets target sign baseline");
    }
}
