using System.Numerics;
using XaiverDraw.Core;
internal static class UcobPartySharedTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint z=733;
        var rules=UcobPartyShared.Catalog;
        var status=rules.Single(r=>r.Trigger==UcobTrigger.Status);
        var enrage=rules.Single(r=>r.Trigger==UcobTrigger.PartySpread);
        var shared=rules.Where(r=>r.Trigger==UcobTrigger.SharedSelfCast).ToArray();
        var party=Enumerable.Range(1,8).Select(i=>new UcobPartyActor((ulong)i,(uint)i,new(i,1,i*2),true,true,[])).ToArray();
        var valid=new UcobStatus(466,0,0,4.5f,466,0,0,4.49f);
        party[0]=party[0] with{Statuses=[valid]};
        var keys=rules.Select(r=>r.Key).ToArray();
        UcobExtra[] Active(bool global=true,uint zone=z,bool duty=true,bool combat=true,uint[]? duties=null,string[]? enabled=null)
            =>UcobPartyShared.Active(global,zone,duty,combat,duties??[z],enabled??keys).ToArray();
        check(rules.Count==8&&keys.Distinct().Count()==8,"eight immutable observed UCoB additions");
        check(Active(enabled:[]).Length==0,"extra default off");
        check(Active(global:false).Length==0&&Active(zone:734).Length==0&&Active(duty:false).Length==0&&Active(combat:false).Length==0&&Active(duties:[]).Length==0,"extra global/duty/combat/master gates");
        check(Active(enabled:[status.Key]).SequenceEqual([status]),"individual switch");
        IReadOnlyList<StyledSegment> Frame(UcobExtra r,IReadOnlyList<UcobPartyActor> roster,IReadOnlyList<UcobCastObservation>? casts=null,uint zone=z,bool active=true,ulong local=1)
            =>UcobPartyShared.Frame(active,zone,[r],casts??[],roster,local);
        UcobPartyActor[] Change(int i,UcobPartyActor value)=>party.Select((p,j)=>i==j?value:p).ToArray();
        void Radius(IReadOnlyList<StyledSegment> lines,Vector3 center,float radius,string message)=>check(lines.Count==64&&lines.All(l=>Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(center.X,center.Z))-radius)<.001f),message);
        Radius(Frame(status,party),party[0].Position,5,"status real radius");
        const uint tint=0x40224488;
        var styled=UcobPartyShared.Frame(true,z,[status],[],party,1,new Dictionary<string,uint>{{status.Key,tint}});
        check(styled.All(l=>l.Color==tint)&&styled.Select(l=>l.Segment).SequenceEqual(Frame(status,party).Select(l=>l.Segment)),"status exact custom RGBA path");
        check(UcobPartyShared.Frame(true,z,[status],[],party.Take(7).ToArray(),1,new Dictionary<string,uint>{{status.Key,tint}}).Count==0,"style cannot bypass full roster proof");
        Radius(Frame(status,Change(0,party[0] with{Statuses=[valid with{Source=0xE0000000,ReSource=0xE0000000}]})),party[0].Position,5,"known absent-source sentinel");
        foreach(var bad in new[]{
            valid with{Id=467},valid with{ReId=0},valid with{Source=123,ReSource=123},valid with{ReSource=123},
            valid with{Param=1,ReParam=1},valid with{ReParam=1},valid with{Remaining=float.NaN},
            valid with{Remaining=0},valid with{ReRemaining=0},valid with{Remaining=-1},
            valid with{Remaining=80,ReRemaining=80},valid with{ReRemaining=1}})
            check(Frame(status,Change(0,party[0] with{Statuses=[bad]})).Count==0,"status wrong/source/expiry/mismatch fail closed");
        check(Frame(status,Change(0,party[0] with{Statuses=[]})).Count==0,"status removed no linger");
        check(Frame(status,Change(0,party[0] with{Statuses=[valid,valid]})).Count==0,"duplicate status");
        check(Frame(status,Change(0,party[0] with{Alive=false})).Count==0,"dead status actor");
        check(Frame(status,party.Take(7).ToArray()).Count==0,"incomplete roster");
        check(Frame(status,Change(1,party[1] with{Id=1})).Count==0,"duplicate party identity");
        check(Frame(status,Change(1,party[1] with{EntityId=1})).Count==0,"duplicate entity");
        check(Frame(status,Change(1,party[1] with{Stable=false})).Count==0,"unstable actor");
        check(Frame(status,Change(1,party[1] with{Position=new(float.NaN,0,0)})).Count==0,"nonfinite party");
        check(Frame(status,party,zone:734).Count==0&&Frame(status,party,active:false).Count==0&&Frame(status,party,local:99).Count==0,"context gates");

        UcobCastObservation Prove(UcobExtra r,uint oid,ulong actor=100,ulong target=100,Vector3? targetCenter=null)
        {
            float total=r.Id==9913?3:r.Id==9965?10:4;
            var c=new Cast(z,r.Id,actor,true,true,true,new(100,1,110),1.5f,.05f,total,targetCenter,null,target);
            var tracker=new NativeCastTracker();tracker.BeginFrame(true,z,1);
            var proof=tracker.Observe(new(c,1,target,total,true,true,1,r.Id,target,c.Current,total,0,target,target!=actor));tracker.EndFrame();
            check(proof!=null,"actual native onset accepted");
            return new(c with{NativeGeometry=proof},oid,true);
        }
        var en=Prove(enrage,enrage.CasterOid,target:1,targetCenter:party[0].Position);
        var spread=Frame(enrage,party,[en]);
        check(spread.Count==512,"full eight living 4-yalm first cast spreads");
        var spreadColored=UcobPartyShared.Frame(true,z,[enrage],[en],party,1,new Dictionary<string,uint>{{enrage.Key,tint}});
        check(spreadColored.All(l=>l.Color==tint)&&spreadColored.Select(l=>l.Segment).SequenceEqual(spread.Select(l=>l.Segment)),"all actual eight spread shapes recolor only");
        for(int i=0;i<8;i++)Radius(spread.Skip(i*64).Take(64).ToArray(),party[i].Position,4,"exact party-member circle");
        check(Frame(enrage,Change(1,party[1] with{Alive=false}),[en]).Count==0,"dead slot suppresses all");
        check(Frame(enrage,party.Take(7).ToArray(),[en]).Count==0,"missing slot suppresses all");
        check(Frame(enrage,Change(0,party[0] with{Position=party[0].Position+Vector3.One}),[en]).Count==0,"target position mismatch");
        check(Frame(enrage,party,[en with{Oid=0x1FDF}]).Count==0,"wrong boss");
        check(Frame(enrage,party,[en with{Stable=false}]).Count==0,"unstable caster");
        check(Frame(enrage,party,[en with{Cast=en.Cast with{Casting=false}}]).Count==0,"interrupted");
        check(Frame(enrage,party,[en with{Cast=en.Cast with{Current=en.Cast.Total}}]).Count==0,"finished no repeats");
        check(Frame(enrage,party,[en with{Cast=en.Cast with{NativeGeometry=null}}]).Count==0,"missing proof");
        check(Frame(enrage,party,[en,en]).Count==0,"duplicate cast");
        check(Frame(enrage,party,[en,Prove(enrage,enrage.CasterOid,actor:101,target:1,targetCenter:party[0].Position)]).Count==0,"multiple boss casts not guessed");
        check(Frame(enrage,party,[]).Count==0,"absent cast no linger");
        foreach(var r in shared)
        {
            var c=Prove(r,r.CasterOid);
            var lines=Frame(r,[],[c]);
            check(lines.Count==(r.Shape==Shape.Rectangle?4:6),"shared shape actual segments");
            var custom=UcobPartyShared.Frame(true,z,[r],[c],[],1,new Dictionary<string,uint>{{r.Key,tint}});
            check(custom.All(l=>l.Color==tint)&&custom.Select(l=>l.Segment).SequenceEqual(lines.Select(l=>l.Segment)),"shared exact native shapes recolor only");
            var vertices=lines.SelectMany(l=>new[]{l.Segment.A,l.Segment.B}).ToArray();
            if(r.Shape==Shape.Rectangle)check(Math.Abs(vertices.Max(v=>v.X)-vertices.Min(v=>v.X)-20)<.001f&&Math.Abs(vertices.Max(v=>v.Z)-110-52)<.001f,"shared actual width and length");
            else check(Math.Abs(vertices.Max(v=>Vector2.Distance(new(v.X,v.Z),new(100,110)))-24.5f)<.001f,"shared actual radius");
            check(Frame(r,[],[c with{Oid=r.CasterOid+100}]).Count==0,"wrong exact caster OID");
            check(Frame(r,[],[c with{Stable=false}]).Count==0,"unstable source");
            check(Frame(r,[],[c with{Cast=c.Cast with{NativeGeometry=null}}]).Count==0,"no native proof");
            check(Frame(r,[],[c with{Cast=c.Cast with{TargetId=1}}]).Count==0,"not exact self");
            check(Frame(r,[],[c with{Cast=c.Cast with{Action=r.Id+100000}}]).Count==0,"wrong AID");
            check(Frame(r,[],[c with{Cast=c.Cast with{Casting=false}}]).Count==0,"cast stopped");
            check(Frame(r,[],[]).Count==0,"no persistence");
        }
        check(UcobPartyShared.ForPhase("P2").Count()==7&&UcobPartyShared.ForPhase("P3").Count()==6&&UcobPartyShared.ForPhase("P5").Count()==1,"shared phase grouping");
        Console.WriteLine("PASS UCoB exact public statuses, full living party first-cast spreads, shared six proven native shapes and fail closed");
    }
}
