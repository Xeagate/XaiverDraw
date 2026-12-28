using System.Text.Json;
using XaiverDraw.Core;
// Offline preview renderer consumes the same layout and shortcut source as Plugin.cs.
// The measuring callback is approximate, not the native game font.
float TextWidth(string s,float em)=>s.EnumerateRunes().Sum(r=>r.Value>=0x2e80?em:em*.56f);
var models=new List<object>();
foreach(var (width,height,font) in new[]{(850,700,16f),(465,700,16f),(380,700,22f)})
{
    float content=width-36;
    var first=HomeOverviewLayout.Measure(content,font);
    var cards=WorkspaceDashboard.Shortcuts.Select(item=>{
        var title=HomeCardLayout.Wrap(item.Title,first.TextWidth,s=>TextWidth(s,first.TitleFont));
        var detail=HomeCardLayout.Wrap(item.Detail,first.TextWidth,s=>TextWidth(s,first.DetailFont));
        var geometry=HomeOverviewLayout.Measure(content,font,title.Count,detail.Count);
        return new{item.Destination,Title=title,Detail=detail,Geometry=geometry};
    });
    models.Add(new{Width=width,Height=height,Font=font,Content=content,Logo=HomeOverviewLayout.Logo(content,font),
        Palette=GlassCatalog.Resolve("Neutral",false,65).Palette,Cards=cards});
}
Console.WriteLine(JsonSerializer.Serialize(models,new JsonSerializerOptions{WriteIndented=true}));
