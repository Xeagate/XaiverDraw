using System.Text;
using XaiverDraw.Core;

internal static class SplatoonLayoutTests
{
    public static void Run(Action<bool,string> check)
    {
        const string row="""{"Enabled":true,"Name":"synthetic layout","Group":"synthetic group","ZoneLockH":[733],"IsZoneBlacklist":false,"UseTriggers":true,"ElementsL":[{"Name":"circle","Enabled":false,"type":1,"radius":5,"includeHitbox":false,"includeOwnHitbox":false,"refActorCastId":[123]},{"Name":"cone","Enabled":true,"type":4,"radius":10,"coneAngleMin":-30,"coneAngleMax":30},{"Name":"unsupported","Enabled":true,"type":3,"radius":5},{"Name":"hitbox","Enabled":true,"type":1,"radius":5,"includeHitbox":true},{"Name":"ring","Enabled":true,"type":1,"radius":5,"Donut":2}]}""";
        bool Read(string s,out SplatoonLayoutInventory? inventory){using var ms=new MemoryStream(Encoding.UTF8.GetBytes(s));return SplatoonLayoutInventory.TryRead(ms,out inventory,out _);}
        string File(params string[] rows)=>"""{"Unrelated":{"Private":"synthetic and ignored"},"LayoutsL":["""+string.Join(",",rows)+"]}";
        check(Read(File(row),out var inv)&&inv is not null,"Splatoon root local inventory parsing");
        var l=inv!.Layouts.Single();
        check(l.Territory==733&&l.SourceEnabled&&l.Group=="synthetic group"&&l.Note.Contains("觸發")&&l.Elements.Count==5,"Splatoon source group and source conditions retained as reference");
        check(inv.SketchCount==2&&inv.ElementCount==5,"Splatoon geometry subset does not claim full support");
        check(l.Elements[0].Sketch is {Enabled:false,Action:0,Territory:0,Radius:5,Shape:Shape.Circle}&&!l.Elements[0].SourceEnabled&&l.Elements[0].ObservedCastIds.SequenceEqual([123u]),"Splatoon disabled shape is manual sketch without live trigger");
        check(l.Elements[1].Sketch is {Angle:60,Shape:Shape.Cone}&&l.Elements.Skip(2).All(e=>e.Sketch is null),"Splatoon symmetric sectors only, no line/hitbox/donut inference");
        check(Read(File(row.Replace("[733]","[733,887]"),row.Replace("[733]","[777]"),row.Replace("false,\"UseTriggers\"","true,\"UseTriggers\"")),out inv)&&inv!.Layouts.Count==0&&inv.OtherOrUnsafeLayouts==3,"Splatoon cross-zone, non-target and blacklist excluded");
        check(!Read(File(row.Replace("\"Group\":","\"Name\":\"duplicate\",\"Group\":")),out _),"Splatoon duplicate properties rejected");
        check(!Read("{\"LayoutsL\":[],\"LayoutsL\":[]}",out _),"Splatoon duplicate root rejected");
        check(!Read(File(row.Replace("\"ElementsL\":[","\"ElementsL\":\"bad\",\"ignored\":[")),out _),"Splatoon malformed element array fails closed");
        check(!Read("~Lv2~{}",out _),"Splatoon unrelated script/string not interpreted");
        string source="""{"Enabled":true,"ZoneLockH":[733],"IsZoneBlacklist":false,"ElementsL":[{"Enabled":true,"type":1,"radius":5,"refActorComparisonType":6,"refActorNPCNameID":789,"refActorRequireCast":true,"refActorCastId":[123]}]}""";
        Rule? ReadNpc(string x)=>Read(File(x),out var ii)?ii!.Layouts.Single().Elements[0].NpcRule:null;
        var npcRule=ReadNpc(source);
        check(npcRule is {Territory:733,Action:123,RequiredNpcNameId:789,Enabled:false,Radius:5},"Splatoon NPC-only strict draft disabled");
        check(ReadNpc(source.Replace("\"refActorComparisonType\":6","\"refActorComparisonType\":4")) is null,"Splatoon never equates comparison type 4 to NPC NameId");
        check(ReadNpc(source.Replace("[123]","[123,123]")) is null&&ReadNpc(source.Replace("[123]","[123,124]")) is null,"Splatoon multiple source cast values rejected");
        check(ReadNpc(source.Replace("\"radius\":5","\"radius\":5,\"offY\":1")) is null&&ReadNpc(source.Replace("\"radius\":5","\"radius\":5,\"FutureUnknownField\":true")) is null,"Splatoon unsupported offset or unknown fields reject candidate");
        check(ReadNpc(source.Replace("\"ElementsL\":","\"UseTriggers\":true,\"ElementsL\":")) is null&&ReadNpc(source.Replace("\"radius\":5","\"radius\":5,\"Conditional\":true")) is null,"Splatoon layout and conditional gates reject candidate");
        var active=npcRule! with{Enabled=true};
        var snap=new Cast(733,123,99,true,true,true,System.Numerics.Vector3.Zero,0,1,2,NpcNameId:789);
        check(!DrawEngine.Matches(npcRule!,snap)&&DrawEngine.Matches(active,snap),"NPC rule must be independently enabled");
        check(!DrawEngine.Matches(active,snap with{NpcNameId=0})&&!DrawEngine.Matches(active,snap with{NpcNameId=790})&&!DrawEngine.Matches(active,snap with{Action=124})&&!DrawEngine.Matches(active,snap with{Territory=887}),"NPC rule requires exact zone and action and NPC id");
        check(!DrawEngine.Matches(active,snap with{Casting=false})&&!DrawEngine.Matches(active,snap with{NativeAction=false})&&!DrawEngine.Matches(active,snap with{Enemy=false}),"NPC rule excludes ended, non-native or friendly casts");
        var frames=new RuleFrames();
        check(frames.Draw(true,733,[active],[snap],System.Numerics.Vector3.Zero,0,1).Count>0&&frames.Draw(true,733,[active],[snap with{NpcNameId=790}],System.Numerics.Vector3.Zero,0,2).Count==0,"NPC rule renders only exact actor in frame and does not linger");
        check(SplatoonNpcRule.SaveCandidate(active,false,[])==null&&SplatoonNpcRule.SaveCandidate(active,true,[]) is {Enabled:false}&&SplatoonNpcRule.SaveCandidate(active,true,[npcRule!])==null,"NPC save requires local sheet checks, disabled storage and duplicate checks");
        check(!(active with{Duration=2}).Valid&&!(active with{Anchor=Anchor.Fixed}).Valid&&!(active with{Heading=1}).Valid,"NPC matcher cannot be broadened by timing, fixed anchor or rotation");
        check(!ModuleLibrary.Valid(new(1,733,active.Module,[active])),"NPC-local rule cannot be exported as older sharing schema");
        var legacy=new Rule(733,123,Shape.Circle,Module:"synthetic");
        var legacyJson=ModuleLibrary.Export(new(1,733,"synthetic",[legacy]));
        check(!legacyJson.Contains("RequiredNpcNameId")&&ModuleLibrary.TryImport(legacyJson,out var imported)&&imported!.Rules[0].RequiredNpcNameId==0,"Old sharing schema unchanged and legacy actions stay action-only");
        var savedJson=System.Text.Json.JsonSerializer.Serialize(active);var restored=System.Text.Json.JsonSerializer.Deserialize<Rule>(savedJson);
        check(restored==active&&restored!.RequiredNpcNameId==789,"Exact NPC restriction retained through local rule JSON roundtrip");
        using var tooLarge=new MemoryStream(new byte[SplatoonLayoutInventory.MaxBytes+1]);
        check(!SplatoonLayoutInventory.TryRead(tooLarge,out _,out _),"Splatoon file size cap");
    }
}
