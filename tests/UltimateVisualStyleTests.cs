using System.Numerics;
using System.Text.Json;
using XaiverDraw.Core;
public static class UltimateVisualStyleTests
{
    public static void Run(UltimateCatalog catalog,Action<bool,string> check)
    {
        const uint tint=0x427FAD2B;
        var all=catalog.Fights.SelectMany(f=>UltimatePhaseSelection.Options(f).Select(o=>(fight:f,option:o))).ToArray();
        check(UltimateVisualStyle.Normalize(catalog,null).Count==0,"old config missing colors stays default");
        var overrides=all.ToDictionary(x=>x.option.Key,_=>tint);overrides["unsupported-fake-key"]=0;
        var normalized=UltimateVisualStyle.Normalize(catalog,overrides);
        check(normalized.Count==62&&!normalized.ContainsKey("unsupported-fake-key"),"exact valid keys only");
        var round=JsonSerializer.Deserialize<Dictionary<string,uint>>(JsonSerializer.Serialize(normalized))!;
        check(normalized.All(kv=>round[kv.Key]==kv.Value),"RGBA uint persisted exactly");
        foreach(var (fight,option) in all)
        {
            var initial=UltimateVisualStyle.Preview(catalog,fight.Territory,option.Key,null)!;
            var changed=UltimateVisualStyle.Preview(catalog,fight.Territory,option.Key,normalized)!;
            check(initial is not null&&changed is not null&&initial.Lines.Count>0&&initial.Lines.Select(l=>l.Segment).SequenceEqual(changed.Lines.Select(l=>l.Segment)),"verified preview exact geometry "+option.Key);
            check(initial.Lines.All(l=>l.Color==initial.DefaultColor)&&changed.Lines.All(l=>l.Color==tint),"default and custom preview color "+option.Key);
            var fitted=UltimateVisualStyle.Fit(changed.Lines,new(180,110));
            check(fitted.Count==changed.Lines.Count&&fitted.All(l=>l.Color==tint&&new[]{l.Segment.A,l.Segment.B}.All(p=>p.X>=9.9f&&p.X<=170.1f&&p.Z>=9.9f&&p.Z<=100.1f)),"bounded local preview "+option.Key);
        }
        check(UltimateVisualStyle.Preview(catalog,733,"unknown",normalized)==null&&UltimateVisualStyle.Preview(catalog,1,all[0].option.Key,normalized)==null,"no unknown or wrong-area preview");
        check(UltimateVisualStyle.Fit([],new(180,110)).Count==0&&UltimateVisualStyle.Fit([new(new(Vector3.Zero,Vector3.One),0)],new(float.NaN,110)).Count==0,"invalid preview viewport fails closed");
        var ucob=catalog.Fights.Single(f=>f.Code=="UCOB");
        var mark=UcobPositionMarks.Catalog.Single();
        var hazard=UcobHazards.Catalog.First();
        var objective=UcobObjectives.Catalog.First();
        var colors=new Dictionary<string,uint>{{mark.Key,tint},{hazard.Key,0},{objective.Key,0x88441299}};
        check(UltimateVisualStyle.Preview(catalog,733,mark.Key,colors)!.Lines.Count==2&&UltimateVisualStyle.Preview(catalog,733,mark.Key,null)!.DefaultColor==UcobObjectives.NeutralColor,"Twister symbol only and neutral default");
        check(UltimateVisualStyle.Preview(catalog,733,hazard.Key,colors)!.Lines.All(l=>l.Color==0),"zero alpha equals fully invisible style, not new rule");
        Vector3 pos=new(4,0,8);
        UcobEventSample Sample(uint oid,ulong id)=>new(733,id,oid,true,pos,id,oid,true,0,id,oid,true,pos,0,true);
        var h=Sample(hazard.Oid,1);var o=Sample(objective.Oid,2);var m=Sample(mark.Oid,3);
        void SameGeometry(IReadOnlyList<StyledSegment> original,IReadOnlyList<StyledSegment> changed,uint expected,string name)
            =>check(original.Count>0&&original.Select(x=>x.Segment).SequenceEqual(changed.Select(x=>x.Segment))&&changed.All(x=>x.Color==expected),name);
        SameGeometry(UcobHazards.Frame(true,733,[hazard],[h]),UcobHazards.Frame(true,733,[hazard],[h],colors),0,"actual hazard style only");
        SameGeometry(UcobObjectives.Frame(true,733,[objective],[o]),UcobObjectives.Frame(true,733,[objective],[o],colors),colors[objective.Key],"actual neutral style only");
        SameGeometry(UcobPositionMarks.Frame(true,733,[mark],[m]),UcobPositionMarks.Frame(true,733,[mark],[m],colors),tint,"actual position mark style only");
        check(UcobHazards.Frame(true,733,[hazard],[],colors).Count==0&&UcobObjectives.Frame(true,733,[objective],[o with{NativeStable=false}],colors).Count==0&&UcobPositionMarks.Frame(false,733,[mark],[m],colors).Count==0,"styles cannot bypass native gates");
        colors.Remove(mark.Key);
        check(UcobPositionMarks.Frame(true,733,[mark],[m],colors).All(l=>l.Color==UcobPositionMarks.SymbolColor),"reset exact original position color");
        var r=catalog.Fights.SelectMany(f=>f.Rules).First(x=>x.Anchor==Anchor.Caster);
        var c=new Cast(r.Territory,r.Action,99,true,true,true,new(4,0,8),0,1,3);
        var orig=r with{Enabled=true};
        var recolored=UltimateVisualStyle.Tint(orig,normalized);
        check(recolored with{Color=orig.Color}==orig,"cast recolor changes only color property");
        SameGeometry(new RuleFrames().Draw(true,r.Territory,[orig],[c],Vector3.Zero,0,1),new RuleFrames().Draw(true,r.Territory,[recolored],[c],Vector3.Zero,0,1),tint,"actual built-in cast color path");
        check(new RuleFrames().Draw(true,r.Territory,[recolored],[c with{Casting=false}],Vector3.Zero,0,1).Count==0,"color does not enable no cast");
        check(catalog.Active(733,true,[733u],[]).Count()==0&&UcobPositionMarks.Active(true,733,true,true,[733u],[]).Count()==0,"saved colors do not select rule");
    }
}
