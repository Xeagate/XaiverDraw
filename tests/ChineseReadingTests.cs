using XaiverDraw.Core;
using System.Text;

internal static class ChineseReadingTests
{
    public static void Run(Action<bool,string> check)
    {
        // Saved slider values remain exactly the same. A single CJK baseline
        // determines the explicit font size for both UI and warning text.
        foreach(float value in new[]{1f,1.1f,1.2f,1.4f})
        foreach(float px in new[]{14f,16f,18f,20f,24f})
        {
            check(ReadingLayout.Scale(value)==value,"existing manual reading value remains unchanged");
            check(Math.Abs(ReadingLayout.FontPixels(px,value)-px*value*1.15f)<.001f,"CJK relative pixel size");
            check(Math.Abs(ReadingLayout.ChildScale(px*ReadingLayout.EffectiveScale(value),px)-ReadingLayout.EffectiveScale(value))<.001f,"child inherits enlarged fallback once");
            check(ReadingLayout.ChildScale(ReadingLayout.FontPixels(px,value),ReadingLayout.FontPixels(px,value))==1,"exact-size child does not double scale");
        }
        check(Math.Abs(ReadingLayout.FontPixels(16,ReadingLayout.DefaultScale)-20.24f)<.001f,"default Chinese 16px host becomes 20.24px");
        var ranges=ReadingLayout.ChineseRanges();
        foreach(char c in "繁體中文設定與說明畫布讀條機制範圍警告輪廓已省略圖形記錄即時戰場複製※✓→・／｜あアΑ—測試字")
            check(ranges.Any(r=>c>=r.FirstCodePoint&&c<r.FirstCodePoint+r.Length),"font range includes "+c);
        const string notice="已達本機輪廓上限：省略 36 個完整輪廓（仍保留已觀察的實際輪廓）。";
        foreach(float font in new[]{16f,20.24f,25.76f})
        foreach(float width in new[]{110f,260f,380f,640f,1920f})
        {
            float Width(string t)=>t.EnumerateRunes().Sum(r=>r.Value>=0x2e80?font:font*.56f);
            var result=WarningTextLayout.Measure(notice,width,700,font*1.18f,Width);
            check(result is not null,"warning wraps at current CJK size instead of disappearing on narrow viewport");
            if(result is {} l)
            {
                check(l.Width+24<=width+.01f&&l.Height+34<=700&&l.LineHeight>=font,"warning padding and readable lines fit viewport");
                check(string.Concat(l.Lines).Replace(" ","")==notice.Replace(" ","")&&l.Lines.All(x=>Width(x)<=width-24+.01f),"warning retains every grapheme");
            }
        }
        check(WarningTextLayout.Measure(notice,24,200,20,x=>20*x.Length)==null,"impossible viewport fails safely");
        check(WarningTextLayout.Measure(notice,200,30,20,x=>20*x.Length)==null,"impossible height fails safely");
        check(WarningTextLayout.Measure(notice,float.NaN,200,20,x=>20*x.Length)==null,"invalid viewport fails safely");
        check(WarningTextLayout.Measure(notice,200,200,20,x=>float.NaN)==null,"invalid glyph extent fails safely");
    }
}
