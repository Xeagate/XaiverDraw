using XaiverDraw.Core;
public static class HomeOverviewTests
{
    public static void Run(Action<bool,string> check)
    {
        foreach(float font in new[]{14f,16f,20f,28f})
        foreach(float available in new[]{120f,200f,300f,465f,600f,830f,1050f,1360f})
        {
            var logo=HomeOverviewLayout.Logo(available,font);
            check(logo<=available&&logo<=180&&Math.Abs(HomeOverviewLayout.Center(available,logo)*2+logo-available)<.001f,"hero center "+available+"/"+font);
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
        check(normal.Width==512&&normal.Height<50&&HomeOverviewLayout.Logo(830,16)==160,"normal 512px column / 160px logo / compact <50px card");
        check(WorkspaceDashboard.Shortcuts.Select(x=>x.Destination).SequenceEqual([1,2,4,3,5,6]),"single ordered column routes all six tabs");
    }
}
