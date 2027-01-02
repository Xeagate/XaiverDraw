using XaiverDraw.Core;
public static class HomeOverviewTests
{
    public static void Run(Action<bool,string> check)
    {
        foreach(float font in new[]{14f,16f,20f,28f})
        foreach(float available in new[]{120f,200f,300f,465f,600f,830f,1050f,1360f})
        {
            var hero=HomeHeroLayout.Measure(available,font,true);
            check(hero.LogoSize<=available&&hero.LogoSize<=256&&hero.LogoSize<=hero.Width,"hero complete logo "+available+"/"+font);
            float HeroMeasure(string t,float em)=>t.EnumerateRunes().Sum(r=>r.Value>=0x2e80?em:em*.56f);
            var credit=HomeHeroLayout.Attribution("0.1.35.0",hero.TextWidth,t=>HeroMeasure(t,font));
            check(credit.Count==1?credit[0]=="v0.1.35.0｜Xaiver｜Maintained by Xiaoye":credit.SequenceEqual(["v0.1.35.0｜Xaiver","Maintained by Xiaoye"]),"credit is intact, deliberately breaks only between blocks");
            var blocks=new List<(string,float)>{("Xaiver Draw",font*1.45f),("本機機制視覺化與自訂繪圖",font)};
            blocks.AddRange(credit.Select(t=>(t,font)));
            var all=new List<(string Text,float Font)>();
            foreach(var (text,size) in blocks)
            {
                var wrapped=HomeCardLayout.Wrap(text,hero.TextWidth,t=>HeroMeasure(t,size));
                check(string.Concat(wrapped).Replace(" ","")==text.Replace(" ","")&&wrapped.All(t=>HeroMeasure(t,size)<=hero.TextWidth+.01f),"hero all text retained and wrapped");
                all.AddRange(wrapped.Select(t=>(t,size)));
            }
            float total=all.Sum(l=>l.Font*1.15f);
            hero=HomeHeroLayout.Measure(available,font,true,total);
            check(hero.LogoX>=0&&hero.LogoY>=0&&hero.LogoX+hero.LogoSize<=hero.Width+.01f&&hero.LogoY+hero.LogoSize<=hero.Height+.01f,"image unclipped");
            check(hero.TextX>=0&&hero.TextY>=0&&hero.TextX+hero.TextWidth<=hero.Width+.01f&&hero.TextY+total<=hero.Height+.01f,"hero text unclipped");
            if(hero.SideBySide)check(hero.TextX>=hero.LogoX+hero.LogoSize+hero.Gap-.01f,"logo left, text right and disjoint");
            else check(hero.TextY>=hero.LogoY+hero.LogoSize+hero.Gap-.01f,"narrow stacks logo above text");
            var unavailable=HomeHeroLayout.Measure(available,font,false,total);
            check(!unavailable.SideBySide&&unavailable.LogoSize==0&&unavailable.TextX==0&&unavailable.TextY==0&&Math.Abs(unavailable.Height-total)<.01f,"missing texture leaves no phantom gap");
            var first=HomeOverviewLayout.Measure(available,font);
            check(first.Width<=available&&first.Width<=32*font&&Math.Abs(first.Left*2+first.Width-available)<.001f,"one centered card column "+available+"/"+font);
            check(first.TitleFont>=font&&first.DetailFont>=font,"actual text never shrunk "+available+"/"+font);
            if(first.ShowGlyphs)
                check(first.Padding+first.IconSize<first.TextX&&first.TextX+first.TextWidth<first.ChevronX&&first.ChevronX<first.Width-first.Padding,"icon title chevron independent bounds");
            else check(first.IconSize==0&&first.ChevronX==0&&first.TextX==first.Padding,"extreme narrow omits ornament not content");
            float Measure(string text,float em)=>text.EnumerateRunes().Sum(r=>r.Value>=0x2e80?em:em*.56f);
            foreach(var item in WorkspaceDashboard.Shortcuts)
            {
                var titles=HomeCardLayout.Wrap(item.Title,first.TextWidth,t=>Measure(t,first.TitleFont));
                var details=HomeCardLayout.Wrap(item.Detail,first.TextWidth,t=>Measure(t,first.DetailFont));
                var l=HomeOverviewLayout.Measure(available,font,titles.Count,details.Count);
                check(string.Join("",titles).Replace(" ","")==item.Title.Replace(" ","")&&string.Join("",details).Replace(" ","")==item.Detail.Replace(" ",""),"all title/detail graphemes retained "+item.Destination);
                check(titles.All(t=>Measure(t,l.TitleFont)<=l.TextWidth+.01f)&&details.All(t=>Measure(t,l.DetailFont)<=l.TextWidth+.01f),"wrapped rows within text area");
                check(l.TextTop>=0&&l.TextTop+titles.Count*l.TitleLine+details.Count*l.DetailLine<=l.Height+.01f,"text inside native hit row");
                if(l.ShowGlyphs)check(l.IconSize+2*font*.30f<=l.Height+.01f,"small icon within row");
            }
        }
        var normal=HomeOverviewLayout.Measure(830,16);
        check(normal.Width==512&&normal.Height<50&&HomeHeroLayout.Measure(830,16,true).SideBySide&&HomeHeroLayout.Measure(830,16,true).LogoSize==200,"normal workspace keeps compact cards; enlarged 200px hero left/right");
        check(HomeHeroLayout.Measure(830,20,true).SideBySide&&HomeHeroLayout.Measure(830,20,true).LogoSize==240&&!HomeHeroLayout.Measure(380,20,true).SideBySide,"Chinese 20px profile enlarges image to 240px and narrow fallback stacks");
        check(WorkspaceDashboard.Shortcuts.Select(x=>x.Destination).SequenceEqual([1,2,4,3,5,6]),"single ordered column routes all six tabs");
    }
}
