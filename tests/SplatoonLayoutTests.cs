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
        using var tooLarge=new MemoryStream(new byte[SplatoonLayoutInventory.MaxBytes+1]);
        check(!SplatoonLayoutInventory.TryRead(tooLarge,out _,out _),"Splatoon file size cap");
    }
}
