using XaiverDraw.Core;
internal static class HomeCardTests
{
    public static void Run(Action<bool,string> check)
    {
        string[] titles=["模組","快速繪圖","戰鬥記錄","即時戰場","資料庫","設定"];
        string[] details=["依絕本與階段查看機制，管理自訂繪圖規則。","新增讀條觸發規則，或繪製並預覽自訂圖形。","查看本機戰鬥事件、搜尋篩選及匯出記錄。","查看場地、角色與讀條，並回放微調繪圖。","查閱觀察技能、機制圖形範本及分享碼。","選擇主題配色、玻璃質感與閱讀顯示設定。"];
        foreach(float font in new[]{14,16,18,22,28})
        foreach(float width in new[]{300,400,600,820,1050,1360})
        {
            float titleFont=HomeCardLayout.TitleFont(font),detailFont=HomeCardLayout.DetailFont(font);
            check(titleFont>font*1.3f&&detailFont>font*1.2f,"larger independent card typography");
            int cols=HomeCardLayout.Columns(width,detailFont);
            float rowWidth=(width-8*cols)/cols;
            var p=HomeCardLayout.Measure(rowWidth,detailFont);
            check(cols==1||p.DetailWidth>=9*detailFont,$"home card {width}/{font} grid has readable detail area");
            for(int i=0;i<titles.Length;i++)
            {
                // Conservative full em per Unicode glyph; real UI measures exact native glyph widths.
                float Measure(string text)=>text.Length*detailFont;
                var lines=HomeCardLayout.Wrap(details[i],p.DetailWidth,Measure);
                var measured=HomeCardLayout.Measure(rowWidth,detailFont,lines.Count,detailFont*1.2f);
                check(string.Concat(lines)==details[i]&&lines.All(line=>Measure(line)<=measured.DetailWidth),$"home card {width}/{font} {i} complete details");
                check(titles[i].Length*titleFont<=Math.Min(measured.Square,measured.Width)-.32f*detailFont,$"home card {width}/{font} {i} complete normal size title");
                check(measured.Height>=measured.Square&&measured.Height>=lines.Count*detailFont*1.2f+2*measured.Padding,$"home card {width}/{font} {i} height accommodates text");
            }
        }
        check(HomeCardLayout.Columns(820,HomeCardLayout.DetailFont(16))==2&&HomeCardLayout.Columns(400,16)==1,"default card grid is two columns and narrow is single column");
        check(HomeCardLayout.Measure(240,20).Stacked&&!HomeCardLayout.Measure(400,20).Stacked,"very narrow card stacks square and details without font changes");
        check(HomeCardLayout.Wrap("測試文字",20,s=>s.Length*10).SequenceEqual(["測試","文字"]),"native-width style wrap");
        foreach(var family in GlassCatalog.Families)
        foreach(bool light in new[]{false,true})
        foreach(int density in new[]{0,65,100})
        {
            var g=GlassCatalog.Resolve(family.Id,light,density);var p=g.Palette;
            check(ThemePalette.Contrast(p.Accent,p.Selected)>=4.5&&ThemePalette.Contrast(p.Text,p.Selected)>=4.5,$"{g.Name} card icon and title contrast {density}");
            foreach(uint scene in new[]{0u,0xffffffu})
                check(new[]{p.Raised,p.Hover,p.Selected}.All(bg=>ThemePalette.Contrast(p.Text,GlassCatalog.Composite(bg,scene,g.ControlOpacity))>=4.5),$"{g.Name} card detail contrast {density}/{scene}");
        }
    }
}
