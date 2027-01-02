using System.Text.Json;
using XaiverDraw.Core;
// Offline preview renderer consumes the same layout and shortcut source as Plugin.cs.
// The measuring callback is approximate, not the native game font.
float TextWidth(string s,float em)=>s.EnumerateRunes().Sum(r=>r.Value>=0x2e80?em:em*.56f);
var models=new List<object>();
foreach(var (width,height,font) in new[]{(850,700,20.24f),(465,700,20.24f),(380,700,25.76f)})
{
    float content=width-36;
    var first=HomeOverviewLayout.Measure(content,font);
    var cards=WorkspaceDashboard.Shortcuts.Select(item=>{
        var title=HomeCardLayout.Wrap(item.Title,first.TextWidth,s=>TextWidth(s,first.TitleFont));
        var detail=HomeCardLayout.Wrap(item.Detail,first.TextWidth,s=>TextWidth(s,first.DetailFont));
        var geometry=HomeOverviewLayout.Measure(content,font,title.Count,detail.Count);
        return new{item.Destination,Title=title,Detail=detail,Geometry=geometry};
    });
    var heroInitial=HomeHeroLayout.Measure(content,font,true);
    var blocks=new List<(string Text,float Font,string Ink)>{("Xaiver Draw",font*1.45f,"Accent"),("本機機制視覺化與自訂繪圖",font,"Text")};
    blocks.AddRange(HomeHeroLayout.Attribution("0.1.35.0",heroInitial.TextWidth,t=>TextWidth(t,font)).Select(t=>(t,font,"Muted")));
    var heroLines=blocks.SelectMany(b=>HomeCardLayout.Wrap(b.Text,heroInitial.TextWidth,t=>TextWidth(t,b.Font)).Select(t=>new{Text=t,b.Font,b.Ink,Height=b.Font*1.15f})).ToArray();
    var hero=HomeHeroLayout.Measure(content,font,true,heroLines.Sum(l=>l.Height));
    models.Add(new{Width=width,Height=height,Font=font,Content=content,Hero=hero,HeroLines=heroLines,
        Palette=GlassCatalog.Resolve("Neutral",false,65).Palette,Cards=cards});
}
Console.WriteLine(JsonSerializer.Serialize(models,new JsonSerializerOptions{WriteIndented=true}));
