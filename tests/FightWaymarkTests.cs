using System.Numerics;
using XaiverDraw.Core;

static class FightWaymarkTests
{
    public static void Run(Action<bool,string> check)
    {
        var zone=new MapIdentity(733,1);var nextZone=new MapIdentity(733,2);
        var a=new MapWaymark(0,new(10,0,20));var moved=a with{Position=new(11,0,20)};var b=new MapWaymark(4,new(12,0,20));
        var fight=new FightRecorder();
        void Update(double now,IReadOnlyList<MapWaymark>? marks, bool enabled=true,bool paused=false,bool combat=true,MapIdentity? map=null,bool inDuty=true)
            =>fight.Update(enabled,paused,false,inDuty,combat,map??zone,now,[],marks);
        Update(0,[a]);check(fight.Events.Count==0,"no manufactured first-waymark event");
        Update(.1,[a]);check(fight.Events.Count==0,"identical marks do not repeat");
        Update(.2,[a,b]);check(fight.Events.Count==1&&fight.Events[^1].Kind==FightKind.WaymarkPlaced&&fight.Events[^1].Target=="1","new observed marker");
        Update(.3,[moved,b]);check(fight.Events.Count==2&&fight.Events[^1].Kind==FightKind.WaymarkMoved&&fight.Events[^1].Detail.Contains("X 10.000")&&fight.Events[^1].Detail.Contains("X 11.000"),"movement old and new positions");
        Update(.4,[moved]);check(fight.Events.Count==3&&fight.Events[^1].Kind==FightKind.WaymarkRemoved&&fight.Events[^1].Target=="1","complete snapshot confirms removal");
        check(fight.Events.All(e=>e.Id==0&&e.ActorKind is null&&FightRecorder.Category(e.Kind)==FightCategory.FieldWaymark),"no invented action or actor identity");
        check(fight.Events.All(e=>FightRecorder.MatchesCategory(e,(int)FightCategory.FieldWaymark)&&!FightRecorder.MatchesCategory(e,(int)FightCategory.Cast)&&!FightRecorder.IsCatalogEvidence(e)),"category filter and action catalog isolation");
        var json=FightRecorder.ExportJson(fight.Events);check(json.Contains("WaymarkMoved")&&json.Contains("\"ActorKind\": null")&&!json.Contains("ObjectId")&&!json.Contains("ContentId"),"existing anonymous JSON plus field types");
        check(FightRecorder.ExportText(fight.Events).Contains("WaymarkRemoved"),"text export includes marker changes");
        int n=fight.Events.Count;
        Update(.5,null);Update(.6,[]);check(fight.Events.Count==n,"unavailable sample is not proof of removal");
        Update(.7,[a]);check(fight.Events.Count==n+1,"valid empty baseline followed by placement");
        n=fight.Events.Count;Update(.8,[a],paused:true);Update(.9,[]);check(fight.Events.Count==n,"pause rebaseline");
        Update(1,[a]);n=fight.Events.Count;Update(1.1,[a],enabled:false);Update(1.2,[]);check(fight.Events.Count==n,"disable rebaseline");
        Update(1.3,[a]);n=fight.Events.Count;Update(1.4,[],map:nextZone);check(fight.Events.Count==n,"map change not removal");
        Update(1.5,[a],map:nextZone);n=fight.Events.Count;Update(1.6,[],combat:false,map:nextZone);check(fight.Events.Count==n,"combat segment boundary not removal");
        Update(1.7,[a],combat:false,map:nextZone);n=fight.Events.Count;Update(1.8,[],combat:false,inDuty:false,map:nextZone);Update(1.9,[],combat:false,map:nextZone);check(fight.Events.Count==n,"out of duty rebaseline");
        Update(2,[a],combat:false,map:nextZone);n=fight.Events.Count;Update(2.9,[],combat:false,map:nextZone);check(fight.Events.Count==n,"sampling gap not removal");
        Update(3,[a],combat:false,map:nextZone);n=fight.Events.Count;Update(3.1,[a,a],combat:false,map:nextZone);Update(3.2,[],combat:false,map:nextZone);check(fight.Events.Count==n,"ambiguous duplicate snapshot reset");
        Update(3.3,[a],combat:false,map:nextZone);n=fight.Events.Count;Update(3.4,[new MapWaymark(0,new(float.NaN,0,0))],combat:false,map:nextZone);Update(3.5,[],combat:false,map:nextZone);check(fight.Events.Count==n,"corrupt active marker cannot fake removal");
        var hostile=new FightEvent(1,zone,1,"敵方",FightKind.CastStart,"自己",123,"正常",ActorKind.Hostile);
        var status=hostile with{Kind=FightKind.StatusGain,ActorKind=ActorKind.Party};
        check(FightRecorder.IsCatalogEvidence(hostile)&&FightRecorder.IsCatalogEvidence(status)&&FightRecorder.MatchesCategory(hostile,(int)FightCategory.Cast)&&FightRecorder.MatchesCategory(status,(int)FightCategory.Status),"original cast and status catalogs intact");
        fight.Clear();Update(0,[a]);check(fight.Events.Count==0,"clear removes marker baseline");
        // All eight slots can change in sequence but storage remains bounded.
        for(int i=1;i<=2200;i++)Update(i*.1,i%2==0?[a]:[]);
        check(fight.Events.Count==FightRecorder.Limit,"field marker events share existing bounded log");
    }
}
