using System.Numerics;
using XaiverDraw.Core;
internal static class UcobHazardTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint z=733;
        var hazards=UcobHazards.Catalog;
        var keys=hazards.Select(x=>x.Key).ToArray();
        check(hazards.Count==4&&keys.Distinct().Count()==4,"four distinct event hazards");
        UcobHazard[] Active(bool global,uint zone,bool duty,bool combat,uint[] duties,string[] enabled)=>
            UcobHazards.Active(global,zone,duty,combat,duties,enabled).ToArray();
        check(Active(true,z,true,true,[z],[]).Length==0,"default off");
        check(Active(false,z,true,true,[z],keys).Length==0,"global gate");
        check(Active(true,z,true,true,[],keys).Length==0,"duty master gate");
        check(Active(true,z,false,true,[z],keys).Length==0,"not duty");
        check(Active(true,z,true,false,[z],keys).Length==0,"not combat");
        check(Active(true,734,true,true,[z],keys).Length==0,"wrong duty");
        check(Active(true,z,true,true,[z],keys).Length==4,"all explicit");
        foreach(var rule in hazards)
        {
            var center=new Vector3(2,1,3);
            var sample=new UcobEventSample(z,123,rule.Oid,true,center,123,rule.Oid,true,0,123,rule.Oid,true,center,0,true);
            var selected=Active(true,z,true,true,[z],[rule.Key]);
            check(selected.SequenceEqual([rule]),"individual only");
            IReadOnlyList<StyledSegment> Draw(params UcobEventSample[] input)=>UcobHazards.Frame(true,z,selected,input);
            var lines=Draw(sample);
            check(lines.Count==64&&lines.SelectMany(l=>new[]{l.Segment.A,l.Segment.B}).All(p=>Math.Abs(Vector2.Distance(new(p.X,p.Z),new(center.X,center.Z))-rule.Radius)<.001f),"literal circle");
            check(Draw(sample with{EventState=7,ReEventState=7}).Count==0,"inactive object state seven");
            check(Draw(sample with{Territory=734}).Count==0,"wrong zone");
            check(Draw(sample with{Oid=0x1E8910}).Count==0,"unknown OID");
            check(Draw(sample with{Id=0}).Count==0,"invalid identity");
            check(Draw(sample with{Id=0xE0000000,NativeId=0xE0000000,ReId=0xE0000000}).Count==0,"sentinel identity");
            check(Draw(sample with{NativeId=124}).Count==0,"native ID mismatch");
            check(Draw(sample with{ReId=124}).Count==0,"re-read ID mismatch");
            check(Draw(sample with{NativeOid=0x1E8910}).Count==0,"native OID mismatch");
            check(Draw(sample with{ReOid=0x1E8910}).Count==0,"re-read OID mismatch");
            check(Draw(sample with{EventObject=false}).Count==0,"public wrong kind");
            check(Draw(sample with{NativeEventObject=false}).Count==0,"native wrong kind");
            check(Draw(sample with{ReEventObject=false}).Count==0,"changed kind");
            check(Draw(sample with{NativeStable=false}).Count==0,"native changed");
            check(Draw(sample with{Center=new(float.NaN,0,0)}).Count==0,"nonfinite position");
            check(Draw(sample with{ReCenter=center+Vector3.One}).Count==0,"changed position");
            check(Draw(sample with{ReEventState=7}).Count==0,"changed state");
            check(Draw().Count==0,"missing object no linger");
            check(UcobHazards.Frame(false,z,selected,[sample]).Count==0,"disabled frame");
            check(UcobHazards.Frame(true,734,selected,[sample]).Count==0,"changed territory");
            check(Draw(sample,sample with{ReEventState=7}).Count==0,"duplicate ID is ambiguous");
            check(Draw(sample,sample with{Id=124,NativeId=124,ReId=124}).Count==128,"two exact independent live objects");
        }
        check(hazards[0].Phases=="P1／P3／P4 共用"&&hazards[1].Phases=="P2／P3 共用"&&hazards[2].Phases=="P3"&&hazards[3] is {Oid:0x1EA7E5,Radius:8,Phases:"P3"},"honest shared phase grouping and literal Bahamut Moon");
        check(Enumerable.Range(1,5).Select(i=>UcobHazards.ForPhase($"P{i}").Count()).SequenceEqual([1,1,4,1,0]),"phase UI counts shared rules once per associated phase, without changing runtime gates");
        Console.WriteLine("PASS UCoB actual event hazards, source radius, identity, state, duty and no persistence");
    }
}
