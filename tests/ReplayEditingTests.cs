using System.Numerics;
using XaiverDraw.Core;
internal static class ReplayEditingTests
{
    public static void Run(Action<bool,string> check)
    {
        var self=new MapActor(7,ActorKind.Self,new(0,0,0),0,false,false,Alias:"自己");
        var foe=new Cast(733,100,99,true,true,true,new(3,0,4),0,1,3);
        var id=new MapIdentity(733,1);
        var frame=new MapFrame(id,10,[self],[foe],[]);
        var frames=new[] {frame,frame with{Seconds=10.2,Casts=[foe with{Current=1.2f}]},frame with{Seconds=10.4,Casts=[]}};
        var draft=new Rule(733,100,Shape.Circle,Radius:6,Enabled:false);
        check(ReplayEditing.Preview(frames,0,draft).Count==64,"Replay draft renders selected recorded read");
        check(ReplayEditing.Preview(frames,2,draft).Count==0,"No cast, no default draft output");
        check(ReplayEditing.Preview(frames,0,draft).SequenceEqual(ReplayEditing.Preview(frames,0,draft)),"Scrub preview deterministic");
        var timer=draft with{Delay=.1f,Duration=.5f};
        check(ReplayEditing.Preview(frames,0,timer).Count==0&&ReplayEditing.Preview(frames,1,timer).Count==64&&ReplayEditing.Preview(frames,2,timer).Count==64,"Observed delay/duration works across recorded frames");
        check(ReplayEditing.Preview([frame,frame with{Seconds=20,Casts=[]}],1,timer).Count==0,"Gap resets preview");
        check(ReplayEditing.Preview([frame,frame with{Identity=new(733,2),Seconds=10.2,Casts=[]}],1,timer).Count==0,"Map change resets preview");
        check(ReplayEditing.Preview(frames,0,draft with{Territory=1}).Count==0,"No wrong territory preview");
        check(ReplayEditing.Preview(frames,0,draft with{Radius=float.NaN}).Count==0,"Invalid geometry rejected");
        var shapeRef=new Rule(0,0,Shape.Cone,Radius:8,Angle:90,Enabled:false);
        var adopted=ReplayEditing.CopyGeometry(draft with{Heading=13,Delay=.5f,Duration=1},733,[100],shapeRef);
        check(adopted is{Shape:Shape.Cone,Radius:8,Angle:90,Heading:13,Delay:.5f,Duration:1,Enabled:false}, "Reference geometry exact ID keeps replay position and conditions");
        check(ReplayEditing.CopyGeometry(draft,734,[100],shapeRef) is null&&ReplayEditing.CopyGeometry(draft,733,[101],shapeRef) is null&&ReplayEditing.CopyGeometry(draft,733,[100,101],shapeRef) is null,"Reference wrong zone or multiple IDs rejected");
        check(ReplayEditing.CopyGeometry(draft with{Anchor=Anchor.NativeObservedTarget},733,[100],shapeRef) is null,"Reference mismatched native target shape blocked");
        var copy=ReplayEditing.CopyForSave(draft,[]);
        check(copy is{Module:"回放編輯",Enabled:false}&&draft.Module=="自訂"&&frame.Rules.Count==0,"Separate disabled copy; original and replay unchanged");
        check(ReplayEditing.CopyForSave(draft,[copy!]) is null,"Duplicate saved draft prevented");
        var names=new Dictionary<ulong,string>{{7,"Character Name"}};
        check(LiveActorLabels.Display(self,names,false)=="Character Name","Live player visible name");
        var nearby=self with{Kind=ActorKind.OtherPlayer,Alias="附近玩家 22"};
        check(LiveActorLabels.Display(nearby,names,false)=="Character Name","Nearby name has no duplicate category suffix");
        check(LiveActorLabels.Display(nearby,new Dictionary<ulong,string>(),false)==$"#{nearby.Id:X}","Missing live name falls back to unique short ID");
        check(LiveActorLabels.Display(self,names,true)=="自己","Replay never reads live name map");
        check(LiveActorLabels.Display(self with{Kind=ActorKind.Hostile},names,false)=="自己","NPC never gets player name");
        check(LiveActorLabels.Clean("   ") is null&&LiveActorLabels.Clean("a\nb")=="ab","Missing or control chars sanitized");
        var recording=new MapRecording();recording.Capture(true,id,10,[self],[foe],[]);
        check(recording.Frames[0].Actors[0].Alias=="自己"&&!System.Text.Json.JsonSerializer.Serialize(recording.Frames).Contains("Character Name"),"Ephemeral name not stored in recording");
    }
}
