using System.Text.Json;
using XaiverDraw.Core;

public static class UltimatePhaseSelectionTests
{
    public static void Run(UltimateCatalog catalog,Action<bool,string> check)
    {
        var selections=Enum.GetValues<UltimateOptionKind>().ToDictionary(k=>k,k=>new List<string>());
        List<string> Select(UltimateOptionKind k)=>selections[k];
        var all=catalog.Fights.SelectMany(UltimatePhaseSelection.Options).ToArray();
        check(all.Length==62&&all.Select(o=>o.Key).Distinct().Count()==62,"exact unique visual selection keys");
        check(UltimatePhaseSelection.Count(all,Select)==0,"phase selection defaults off");
        foreach(var fight in catalog.Fights)
        {
            var options=UltimatePhaseSelection.Options(fight);
            var shared=UltimatePhaseSelection.Shared(options);
            var independent=fight.Phases.SelectMany(p=>UltimatePhaseSelection.Independent(options,p.Name)).ToArray();
            check(independent.Concat(shared).OrderBy(o=>o.Key).SequenceEqual(options.OrderBy(o=>o.Key)),"complete unique phase partition "+fight.Code);
            check(shared.All(o=>o.Phases.All(p=>fight.Phases.Any(f=>f.Name==p))),"shared groups mapped exactly "+fight.Code);
            foreach(var phase in fight.Phases)
            {
                var group=UltimatePhaseSelection.Independent(options,phase.Name);
                var related=UltimatePhaseSelection.SharedFor(options,phase.Name);
                check(group.All(o=>o.Phases.SequenceEqual([phase.Name]))&&related.All(o=>o.Shared&&o.Phases.Contains(phase.Name)),fight.Code+" "+phase.Name+" shared exclusion");
                UltimatePhaseSelection.Set(group,true,Select);
                UltimatePhaseSelection.Set(group,true,Select);
                check(UltimatePhaseSelection.Count(group,Select)==group.Count&&selections.Values.All(v=>v.Count==v.Distinct().Count()),"idempotent group "+fight.Code+phase.Name);
                check(UltimatePhaseSelection.Count(all,Select)==group.Count&&UltimatePhaseSelection.Count(shared,Select)==0,"other groups unchanged "+fight.Code+phase.Name);
                if(group.Count>0)
                {
                    UltimatePhaseSelection.Set([group[0]],false,Select);
                    check(UltimatePhaseSelection.Count(group,Select)==group.Count-1,"individual after batch "+fight.Code+phase.Name);
                }
                UltimatePhaseSelection.Set(group,false,Select);
                check(UltimatePhaseSelection.Count(all,Select)==0,"phase off scoped "+fight.Code+phase.Name);
            }
        }
        // Every configuration tab retains the same persisted selection keys.
        // Turning one option or master off must never affect an adjacent duty.
        var dutyMasters=catalog.Fights.Select(f=>f.Territory).ToList();
        foreach(var selectedFight in catalog.Fights)
        {
            var scope=UltimatePhaseSelection.Options(selectedFight);
            UltimatePhaseSelection.Set(scope,true,Select);
            check(UltimatePhaseSelection.Count(scope,Select)==scope.Count,"duty page enables only its own choices "+selectedFight.Code);
            foreach(var other in catalog.Fights.Where(f=>f.Territory!=selectedFight.Territory))
            {
                check(UltimatePhaseSelection.Count(UltimatePhaseSelection.Options(other),Select)==0,"other settings untouched "+selectedFight.Code+"/"+other.Code);
                check(!catalog.Active(other.Territory,true,dutyMasters,Select(UltimateOptionKind.Cast)).Any(),"other render gate untouched "+selectedFight.Code+"/"+other.Code);
            }
            check(catalog.Active(selectedFight.Territory,true,dutyMasters,Select(UltimateOptionKind.Cast)).Count()==selectedFight.Rules.Count(),"actual per-duty cast gate "+selectedFight.Code);
            check(!catalog.Active(selectedFight.Territory,false,dutyMasters,Select(UltimateOptionKind.Cast)).Any(),"global off "+selectedFight.Code);
            check(!catalog.Active(selectedFight.Territory,true,dutyMasters.Where(t=>t!=selectedFight.Territory),Select(UltimateOptionKind.Cast)).Any(),"duty master off "+selectedFight.Code);
            var legacyBmrV1=selectedFight.Territory==733;
            var legacyBmrV2=BmrReferenceV2.Normalize([selectedFight.Territory]);
            foreach(var duty in catalog.Fights)
                check(BmrReferenceV2.EnabledFor(duty.Territory,legacyBmrV1,legacyBmrV2)==(duty.Territory==selectedFight.Territory),"BMR existing independent scope "+selectedFight.Code+"/"+duty.Code);
            UltimatePhaseSelection.Set(scope,false,Select);
        }
        var ucob=catalog.Fights.Single(f=>f.Code=="UCOB");var ucobOptions=UltimatePhaseSelection.Options(ucob);
        var common=UltimatePhaseSelection.Shared(ucobOptions);
        check(ucobOptions.Count==19&&common.Count==10&&common.Count(o=>o.Kind==UltimateOptionKind.Position)==1,"UCoB 19, 10 shared including Twister");
        var p1=UltimatePhaseSelection.Independent(ucobOptions,"P1");var p2=UltimatePhaseSelection.Independent(ucobOptions,"P2");
        var p3=UltimatePhaseSelection.Independent(ucobOptions,"P3");var p4=UltimatePhaseSelection.Independent(ucobOptions,"P4");var p5=UltimatePhaseSelection.Independent(ucobOptions,"P5");
        check(p1.Count==0&&p2.Count==2&&p3.Count==4&&p4.Count==0&&p5.Count==3,"UCoB independent P1-5 counts");
        check(UltimatePhaseSelection.SharedFor(ucobOptions,"P1").Count==3&&UltimatePhaseSelection.SharedFor(ucobOptions,"P2").Count==7&&UltimatePhaseSelection.SharedFor(ucobOptions,"P3").Count==10&&UltimatePhaseSelection.SharedFor(ucobOptions,"P4").Count==3&&UltimatePhaseSelection.SharedFor(ucobOptions,"P5").Count==0,"UCoB exact shared phase associations");
        var twister=common.Single(o=>o.Kind==UltimateOptionKind.Position);
        check(twister.Phases.SequenceEqual(["P1","P3","P4"]),"Twister single shared key");
        UltimatePhaseSelection.Set([twister],true,Select);
        check(UltimatePhaseSelection.Count(UltimatePhaseSelection.SharedFor(ucobOptions,"P4").Where(o=>o.Key==twister.Key),Select)==1,"cross-phase checkbox reads same key");
        UltimatePhaseSelection.Set(p3,true,Select);
        check(UltimatePhaseSelection.Count(p3,Select)==4&&UltimatePhaseSelection.Count(common,Select)==1,"P3 batch preserves Twister");
        UltimatePhaseSelection.Set(p3,false,Select);
        check(UltimatePhaseSelection.Count(common,Select)==1&&UltimatePhaseSelection.Count(p3,Select)==0,"P3 off does not disable shared choices");
        UltimatePhaseSelection.Set(p2,true,Select);UltimatePhaseSelection.Set(p5,true,Select);UltimatePhaseSelection.Set(common,true,Select);UltimatePhaseSelection.Set(common,false,Select);
        check(UltimatePhaseSelection.Count(p2,Select)==2&&UltimatePhaseSelection.Count(p5,Select)==3&&UltimatePhaseSelection.Count(common,Select)==0,"shared batch preserves both independent groups");
        // Simulated persisted existing configuration: exact old selection fields, no automatic migration or phase flags.
        var legacy=new Dictionary<string,List<string>> {
            ["EnabledUltimateRules"]=Select(UltimateOptionKind.Cast),["EnabledUcobHazards"]=Select(UltimateOptionKind.Hazard),
            ["EnabledUcobPartyShared"]=Select(UltimateOptionKind.Party),["EnabledUcobObjectives"]=Select(UltimateOptionKind.Objective),
            ["EnabledUcobPositionMarks"]=Select(UltimateOptionKind.Position)};
        var restored=JsonSerializer.Deserialize<Dictionary<string,List<string>>>(JsonSerializer.Serialize(legacy))!;
        check(restored.All(kv=>kv.Value.SequenceEqual(legacy[kv.Key])),"prior saved keys roundtrip without new state");
        check(catalog.Active(733,true,[733u],restored["EnabledUltimateRules"]).Count()==2&&catalog.Active(733,false,[733u],restored["EnabledUltimateRules"]).Count()==0&&catalog.Active(733,true,[],restored["EnabledUltimateRules"]).Count()==0,"actual cast gates unchanged after selection");
        check(UcobPartyShared.Active(true,733,true,true,[733u],restored["EnabledUcobPartyShared"]).Count()==2&&UcobObjectives.Active(true,733,true,true,[733u],restored["EnabledUcobObjectives"]).Count()==1&&UcobPositionMarks.Active(true,733,true,true,[733u],restored["EnabledUcobPositionMarks"]).Count()==0,"actual other categories unchanged after selection roundtrip");
        var simulatedNew=twister with{Key="733:position:new-rule"};
        check(UltimatePhaseSelection.Count([simulatedNew],Select)==0,"new rule never automatically selected");
    }
}
