using System.Numerics;
using XaiverDraw.Core;
internal static class UcobPositionMarkTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint z=733;
        var r=UcobPositionMarks.Catalog.Single();
        string[] keys=[r.Key];
        check(r.Oid==0x1E8910&&UcobPositionMarks.ForPhase("P1").Single()==r&&
            UcobPositionMarks.ForPhase("P3").Single()==r&&UcobPositionMarks.ForPhase("P4").Single()==r&&
            !UcobPositionMarks.ForPhase("P2").Any()&&!UcobPositionMarks.ForPhase("P5").Any(),
            "Twister source association not live phase detection");
        check(!UcobPositionMarks.Active(true,z,true,true,[z],[]).Any(),"default off");
        check(!UcobPositionMarks.Active(false,z,true,true,[z],keys).Any(),"global off");
        check(!UcobPositionMarks.Active(true,z,true,true,[],keys).Any(),"master off");
        check(!UcobPositionMarks.Active(true,z,false,true,[z],keys).Any(),"not duty");
        check(!UcobPositionMarks.Active(true,z,true,false,[z],keys).Any(),"not combat");
        check(!UcobPositionMarks.Active(true,z+1,true,true,[z],keys).Any(),"wrong territory");
        var enabled=UcobPositionMarks.Active(true,z,true,true,[z],keys).ToArray();
        check(enabled.SequenceEqual([r]),"exact enabled mark");
        var c=new Vector3(10,2,20);
        UcobEventSample Sample(uint oid=0x1E8910,ulong id=10)=>new(z,id,oid,true,c,id,oid,true,0,id,oid,true,c,0,true);
        var sample=Sample();
        IReadOnlyList<StyledSegment> Draw(params UcobEventSample[] s)=>UcobPositionMarks.Frame(true,z,enabled,s);
        var lines=Draw(sample);
        check(lines.Count==2&&lines.All(l=>l.Color==UcobPositionMarks.SymbolColor&&l.Color!=0xFF67A4FF&&
            (l.Segment.A+l.Segment.B)/2==c),"two neutral crossed segments centered on actual object; no radius geometry");
        check(lines[0].Segment.A.Z==lines[0].Segment.B.Z&&lines[1].Segment.A.X==lines[1].Segment.B.X,
            "cross symbol, not a danger circle or direction");
        foreach(var bad in new[]{
            sample with{EventState=7,ReEventState=7},sample with{ReEventState=7},sample with{NativeStable=false},
            sample with{NativeId=11},sample with{ReId=11},sample with{NativeOid=0x1EA7E5},sample with{ReOid=0x1EA7E5},
            sample with{EventObject=false},sample with{NativeEventObject=false},sample with{ReEventObject=false},
            sample with{Center=new(float.NaN,0,0)},sample with{ReCenter=c+Vector3.One},sample with{Territory=734},
            sample with{Id=0},sample with{Id=0xE0000000,NativeId=0xE0000000,ReId=0xE0000000},
            Sample(0x1EA7E5),Sample(0x1E88FE)})
            check(Draw(bad).Count==0,"reject unknown/mismatched/inactive source");
        check(Draw(sample,sample).Count==0,"duplicate identity");
        check(Draw().Count==0,"no predicted spawn and no linger");
        check(Draw(sample,Sample(id:11)).Count==4,"two actual objects separate");
        check(UcobPositionMarks.Frame(true,z,[r with{Name="forged"}],[sample]).Count==0,"forged catalog entry");
        check(UcobPositionMarks.Frame(false,z,enabled,[sample]).Count==0,"disabled frame");
        check(UcobPositionMarks.Frame(true,z+1,enabled,[sample]).Count==0,"territory change");
        check(UcobHazards.Frame(true,z,UcobHazards.Catalog,[sample]).Count==0&&
            UcobObjectives.Frame(true,z,UcobObjectives.Catalog,[sample]).Count==0,"Twister never hazard or objective radius");
        var moon=Sample(0x1EA7E5,11);
        var hazard=UcobHazards.Frame(true,z,UcobHazards.Catalog,[moon,sample]);
        check(hazard.Count==64&&hazard.All(l=>l.Color==0xFF67A4FF&&Math.Abs(Vector2.Distance(
            new(l.Segment.A.X,l.Segment.A.Z),new(c.X,c.Z))-8)<.001f)&&Draw(moon,sample).Count==2,
            "actual Bahamut Moon 8y geometry separate from Twister location");
        Console.WriteLine("PASS UCoB exact observed Twister center mark, not radius; independent Bahamut Moon literal 8y hazard, source/state/identity/no linger");
    }
}
