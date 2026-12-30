using System.Numerics;
using XaiverDraw.Core;

internal static class OutlineBudgetTests
{
    internal static void Run(Action<bool,string> check)
    {
        const uint zone=733;
        var c=new Cast(zone,123,1,true,true,true,Vector3.Zero,0,1,3);
        var ring=new Rule(zone,123,Shape.Ring,Radius:10,Inner:5,Color:0xFF010203);
        var circle=new Rule(zone,124,Shape.Circle,Color:0xFF112233);
        var cone=new Rule(zone,124,Shape.Cone,Angle:343,Color:0xFF445566);
        var casters=Enumerable.Range(1,63).Select(i=>c with{ObjectId=(ulong)i,Center=new(i,0,0)}).Append(c with{ObjectId=64,Action=124}).ToArray();
        var expected=Enumerable.Range(1,63).SelectMany(i=>DrawEngine.Geometry(ring,new(i,0,0),0).Select(s=>new StyledSegment(s,ring.Color)))
            .Concat(DrawEngine.Geometry(circle,Vector3.Zero,0).Select(s=>new StyledSegment(s,circle.Color)))
            .Concat(DrawEngine.Geometry(cone,Vector3.Zero,0).Select(s=>new StyledSegment(s,cone.Color))).ToArray();
        var builtin=new Rule(zone,125,Shape.Circle,Color:0xFFAABBCC);
        var builtinCast=c with{Action=125,ObjectId=100,Center=new(10,0,10)};

        // Reproduce exact old live concatenation: 8191 complete native lines
        // followed by an independently valid circle -> exactly one stray line.
        var unbudgetedCustom=new RuleFrames().Draw(true,zone,[ring,circle,cone],casters,default,0,1);
        var unbudgetedBuiltin=new RuleFrames().Draw(true,zone,[builtin],[builtinCast],default,0,1);
        var old=unbudgetedCustom.Concat(unbudgetedBuiltin).Take(DrawEngine.MaxSegments).ToArray();
        check(unbudgetedCustom.Count==8191&&unbudgetedCustom.SequenceEqual(expected)&&unbudgetedBuiltin.Count==64&&
            old.Length==8192&&old[^1]==unbudgetedBuiltin[0],"reproduce 0.1.21 exact native cross-layer clipping of next circle to one line");
        var pressure=new OutlineBudget();
        var custom=new RuleFrames().Draw(true,zone,[ring,circle,cone],casters,default,0,1,pressure);
        var next=new RuleFrames().Draw(true,zone,[builtin],[builtinCast],default,0,1,pressure);
        check(custom.SequenceEqual(expected)&&next.Count==0&&pressure.Used==8191&&pressure.Shown==65&&pressure.Omitted==1&&
            pressure.Remaining==1&&pressure.BmrRemaining==0,"8192 actual live cap preserves native prefix, counts dropped shape and reserves priority");
        check(pressure.Warning!.Contains("省略 1 個")&&pressure.Warning.Contains("非安全判定"),"truthful Chinese omission notice");
        var low=new OutlineBudget();
        var lowCustom=new RuleFrames().Draw(true,zone,[ring],[c],default,0,1,low);
        var lowBuiltin=new RuleFrames().Draw(true,zone,[builtin],[builtinCast],default,0,1,low);
        check(lowCustom.SequenceEqual(new RuleFrames().Draw(true,zone,[ring],[c],default,0,1))&&lowBuiltin.SequenceEqual(unbudgetedBuiltin)&&
            low.Used==192&&low.Shown==2&&low.Omitted==0&&low.Warning is null&&low.BmrRemaining==DrawEngine.MaxSegments-192,
            "ordinary native layers byte-for-byte equivalent with accurate remaining BMR budget");
        var exact=new OutlineBudget(128);
        check(new RuleFrames().Draw(true,zone,[ring],[c],default,0,1,exact).Count==128&&exact.Remaining==0&&exact.Omitted==0,
            "ring fits exact limit with both boundaries, no false omission");
        var tiny=new OutlineBudget(127);
        check(new RuleFrames().Draw(true,zone,[ring],[c],default,0,1,tiny).Count==0&&tiny.Omitted==1&&tiny.Used==0,
            "one segment short rejects whole ring");
        check(new RuleFrames().Draw(true,zone,[builtin],[builtinCast],default,0,1,tiny).Count==0&&tiny.Omitted==2,
            "lower priority cannot leapfrog a missing earlier shape");

        var delayed=ring with{Duration=2,Delay=1};
        var timed=new RuleFrames();
        var full=new OutlineBudget(0);
        check(timed.Draw(true,zone,[delayed],[c],default,0,1,full).Count==0&&full.Omitted==0,
            "record delayed observation even with no budget; not yet due not counted as dropped");
        check(timed.Draw(true,zone,[delayed],[],default,0,2,full).Count==0&&full.Omitted==1,
            "due observed delayed rule omitted as complete outline only");
        check(timed.Draw(true,zone,[delayed],[],default,0,2.5,new OutlineBudget()).Count==128,
            "fresh frame restores still-valid observed timed outline after pressure");
        check(timed.Draw(true,zone,[delayed],[],default,0,4,new OutlineBudget()).Count==0,
            "expired timer not revived by new budget");
        check(timed.Draw(false,zone,[delayed],[c],default,0,5,new OutlineBudget()).Count==0,
            "inactive frame clears original timer scope");
        check(!new OutlineBudget(2).TryReserve(0),"empty geometry never a shown/dropped shape");

        UcobEventSample Object(uint oid,ulong id) => new(zone,id,oid,true,new Vector3(1,0,2),id,oid,true,0,id,oid,true,new Vector3(1,0,2),0,true);
        var hazard=UcobHazards.Catalog[0];
        var objective=UcobObjectives.Catalog[0];
        var position=UcobPositionMarks.Catalog[0];
        var eventSamples=new[]{Object(hazard.Oid,200),Object(objective.Oid,201),Object(position.Oid,202)};
        var eventBudget=new OutlineBudget(129);
        var h=UcobHazards.Frame(true,zone,[hazard],eventSamples,budget:eventBudget);
        var o=UcobObjectives.Frame(true,zone,[objective],eventSamples,budget:eventBudget);
        var p=UcobPositionMarks.Frame(true,zone,[position],eventSamples,budget:eventBudget);
        check(h.Count==64&&o.Count==64&&p.Count==0&&eventBudget.Used==128&&eventBudget.Shown==2&&eventBudget.Omitted==1,
            "actual generated hazard, neutral objective and two-segment Twister center cross share the budget without half-symbol");
        check(h.SequenceEqual(UcobHazards.Frame(true,zone,[hazard],eventSamples))&&o.SequenceEqual(UcobObjectives.Frame(true,zone,[objective],eventSamples)),
            "normal validated event geometry/colors unchanged");
        var fresh=new OutlineBudget(130);
        check(UcobHazards.Frame(true,zone,[hazard],eventSamples,budget:fresh).Count==64&&
            UcobObjectives.Frame(true,zone,[objective],eventSamples,budget:fresh).Count==64&&
            UcobPositionMarks.Frame(true,zone,[position],eventSamples,budget:fresh).Count==2&&fresh.Omitted==0&&fresh.Used==130,
            "all native event layers exact fit, no false warning");
        var invalid=new OutlineBudget(0);
        check(UcobHazards.Frame(true,zone,[hazard],[eventSamples[0] with{EventState=7}],budget:invalid).Count==0&&
            UcobObjectives.Frame(true,zone,[objective],[eventSamples[1] with{NativeStable=false}],budget:invalid).Count==0&&
            UcobPositionMarks.Frame(true,zone,[position],[eventSamples[2],eventSamples[2]],budget:invalid).Count==0&&invalid.Omitted==0,
            "invalid or duplicate event evidence is not a budget drop");
        var missingHazard=new OutlineBudget(63);
        check(UcobHazards.Frame(true,zone,[hazard],eventSamples,budget:missingHazard).Count==0&&
            UcobPositionMarks.Frame(true,zone,[position],eventSamples,budget:missingHazard).Count==0&&missingHazard.Omitted==2,
            "read-only hazard keeps priority over lower-priority center symbol");

        var status=UcobPartyShared.Catalog.Single(r=>r.Trigger==UcobTrigger.Status);
        var spread=UcobPartyShared.Catalog.Single(r=>r.Trigger==UcobTrigger.PartySpread);
        var roster=Enumerable.Range(1,8).Select(i=>new UcobPartyActor((ulong)i,(uint)i,new(i,1,i*2),true,true,[])).ToArray();
        var currentStatus=new UcobStatus(466,0,0,4.5f,466,0,0,4.49f);
        roster[0]=roster[0] with{Statuses=[currentStatus]};roster[1]=roster[1] with{Statuses=[currentStatus]};
        var twoStatus=new OutlineBudget(127);
        check(UcobPartyShared.Frame(true,zone,[status],[],roster,1,budget:twoStatus).Count==64&&twoStatus.Shown==1&&twoStatus.Omitted==1,
            "observed separate status circles each atomic, accurate omitted count");
        var en=new Cast(zone,spread.Id,100,true,true,true,new(100,1,110),1.5f,.05f,10,roster[0].Position,null,roster[0].Id);
        var tracker=new NativeCastTracker();tracker.BeginFrame(true,zone,1);
        var proof=tracker.Observe(new(en,1,en.TargetId,10,true,true,1,spread.Id,en.TargetId,en.Current,10,0,en.TargetId,true));tracker.EndFrame();
        check(proof is not null,"party set uses real source-linked native geometry proof");
        var observed=new UcobCastObservation(en with{NativeGeometry=proof},spread.CasterOid,true);
        var groupBudget=new OutlineBudget(511);
        check(UcobPartyShared.Frame(true,zone,[spread],[observed],roster,1,budget:groupBudget).Count==0&&
            groupBudget.Omitted==8&&groupBudget.Shown==0&&groupBudget.Used==0,
            "verified eight-party spread is one atomic display set; 511/512 capacity omits all eight circles");
        var exactGroup=new OutlineBudget(512);
        var entire=UcobPartyShared.Frame(true,zone,[spread],[observed],roster,1,budget:exactGroup);
        check(entire.Count==512&&entire.SequenceEqual(UcobPartyShared.Frame(true,zone,[spread],[observed],roster,1))&&
            exactGroup.Shown==8&&exactGroup.Omitted==0,"exact full-party set unchanged and counts all eight outlines");
        var missingRoster=new OutlineBudget(0);
        check(UcobPartyShared.Frame(true,zone,[spread],[observed],roster.Take(7).ToArray(),1,budget:missingRoster).Count==0&&
            missingRoster.Omitted==0,"unverified roster is never counted as dropped proven geometry");
        var noProof=new OutlineBudget(0);
        check(UcobPartyShared.Frame(true,zone,[spread],[observed with{Cast=en}],roster,1,budget:noProof).Count==0&&
            noProof.Omitted==0,"native proof not bypassed by budget");
        var allBudget=new OutlineBudget(64+512+64+2);
        var first=UcobHazards.Frame(true,zone,[hazard],eventSamples,budget:allBudget);
        var partyLines=UcobPartyShared.Frame(true,zone,[spread],[observed],roster,1,budget:allBudget);
        var neutral=UcobObjectives.Frame(true,zone,[objective],eventSamples,budget:allBudget);
        var cross=UcobPositionMarks.Frame(true,zone,[position],eventSamples,budget:allBudget);
        check(first.Count+partyLines.Count+neutral.Count+cross.Count==allBudget.Limit&&allBudget.Used==allBudget.Limit&&
            allBudget.Shown==11&&allBudget.Omitted==0,"original actual hazard/party/neutral/mark source order shares exact global cap");
    }
}
