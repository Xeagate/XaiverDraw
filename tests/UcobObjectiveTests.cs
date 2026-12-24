using System.Numerics;
using XaiverDraw.Core;
internal static class UcobObjectiveTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint z=733;
        var catalog=UcobObjectives.Catalog;
        var keys=catalog.Select(r=>r.Key).ToArray();
        check(catalog.Count==2&&keys.Distinct().Count()==2,"two neutral objective rules");
        check(UcobObjectives.ForPhase("P1").Count()==1&&UcobObjectives.ForPhase("P2").Count()==1&&
            UcobObjectives.ForPhase("P3").Count()==1&&UcobObjectives.ForPhase("P4").Count()==1&&
            UcobObjectives.ForPhase("P5").Count()==0,"shared source phase references only");
        check(UcobObjectives.Active(true,z,true,true,[z],[]).Count()==0,"neutral default off");
        check(UcobObjectives.Active(false,z,true,true,[z],keys).Count()==0,"global off");
        check(UcobObjectives.Active(true,z,true,true,[],keys).Count()==0,"master off");
        check(UcobObjectives.Active(true,z,false,true,[z],keys).Count()==0,"not in duty");
        check(UcobObjectives.Active(true,z,true,false,[z],keys).Count()==0,"not combat");
        check(UcobObjectives.Active(true,z+1,true,true,[z],keys).Count()==0,"wrong territory");
        check(UcobObjectives.Active(true,z,true,true,[z],keys).SequenceEqual(catalog),"explicit objectives both");
        var position=new Vector3(11,1,12);
        UcobEventSample Sample(uint oid,ulong id=10)=>new(z,id,oid,true,position,id,oid,true,0,id,oid,true,position,0,true);
        foreach(var r in catalog)
        {
            var selected=UcobObjectives.Active(true,z,true,true,[z],[r.Key]).ToArray();
            check(selected.SequenceEqual([r]),"one independently enabled");
            var sample=Sample(r.Oid);
            IReadOnlyList<StyledSegment> Draw(params UcobEventSample[] s)=>UcobObjectives.Frame(true,z,selected,s);
            var lines=Draw(sample);
            check(lines.Count==64&&lines.All(l=>l.Color==UcobObjectives.NeutralColor&&l.Color!=0xFF67A4FF),"distinct neutral cyan never danger color");
            check(lines.All(l=>Math.Abs(Vector2.Distance(new(l.Segment.A.X,l.Segment.A.Z),new(position.X,position.Z))-r.Radius)<.001f),"source outline radius");
            check(Draw(sample with{EventState=7,ReEventState=7}).Count==0,"state7 suppresses");
            check(Draw(sample with{ReEventState=7}).Count==0,"state disagreement");
            check(Draw(sample with{NativeStable=false}).Count==0,"unstable typed snapshot");
            check(Draw(sample with{NativeId=11}).Count==0,"native id mismatch");
            check(Draw(sample with{ReId=11}).Count==0,"reread id mismatch");
            check(Draw(sample with{NativeOid=0x1E88FE}).Count==0,"native oid mismatch");
            check(Draw(sample with{ReOid=0x1E88FE}).Count==0,"reread oid mismatch");
            check(Draw(sample with{EventObject=false}).Count==0,"wrong public kind");
            check(Draw(sample with{NativeEventObject=false}).Count==0,"wrong native kind");
            check(Draw(sample with{ReEventObject=false}).Count==0,"wrong reread kind");
            check(Draw(sample with{Center=new(float.NaN,0,0)}).Count==0,"nonfinite center");
            check(Draw(sample with{ReCenter=position+Vector3.One}).Count==0,"changed position");
            check(Draw(sample with{Territory=734}).Count==0,"wrong territory");
            check(Draw(sample with{Id=0}).Count==0,"empty identity");
            check(Draw(sample,sample).Count==0,"duplicate identity suppressed");
            check(Draw().Count==0,"disappeared no linger");
            check(Draw(Sample(0x1E88FE)).Count==0,"danger object not neutral");
            check(Draw(Sample(0x1E8910)).Count==0,"unproved Twister not drawn");
            check(UcobObjectives.Frame(true,z,[r with{Radius=r.Radius+1}],[sample]).Count==0,"forged geometry rejected");
            check(UcobObjectives.Frame(false,z,selected,[sample]).Count==0,"disabled context");
            check(UcobObjectives.Frame(true,z+1,selected,[sample]).Count==0,"territory switch");
            check(Draw(sample,Sample(r.Oid,11)).Count==128,"multiple exact live objects separate");
        }
        var mixed=new[]{Sample(catalog[0].Oid),Sample(0x1E88FE,11)};
        var neutral=UcobObjectives.Frame(true,z,catalog,mixed);
        var hazards=UcobHazards.Frame(true,z,UcobHazards.Catalog,mixed);
        check(neutral.Count==64&&hazards.Count==64&&neutral.All(x=>x.Color==UcobObjectives.NeutralColor)&&hazards.All(x=>x.Color==0xFF67A4FF),"neutral/hazard disjoint categories");
        check(UcobHazards.Frame(true,z,UcobHazards.Catalog,[Sample(catalog[0].Oid),Sample(catalog[1].Oid,11)]).Count==0,"neutral never danger");
        Console.WriteLine("PASS UCoB actual neutral object footprints, exact radius and snapshot, no safety/assignment or persistence");
    }
}
