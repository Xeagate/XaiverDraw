namespace XaiverDraw.Core;

/// <summary>Non-interactive budget warning. Keep the chosen type size and wrap using measured
/// Unicode widths before giving the background a matching extent; never draw outside the viewport.</summary>
public readonly record struct WarningTextLayout(IReadOnlyList<string> Lines,float Width,float Height,float LineHeight)
{
    public static WarningTextLayout? Measure(string text,float viewportWidth,float viewportHeight,float lineHeight,Func<string,float> width)
    {
        if(string.IsNullOrEmpty(text)||!float.IsFinite(viewportWidth)||!float.IsFinite(viewportHeight)||
            !float.IsFinite(lineHeight)||viewportWidth<=24||viewportHeight<=34||lineHeight<=0)return null;
        var lines=HomeCardLayout.Wrap(text,viewportWidth-24,width);
        if(lines.Count==0)return null;
        float widest=0;
        foreach(var line in lines)
        {
            float w=width(line);
            if(!float.IsFinite(w)||w<0||w+24>viewportWidth+.01f)return null;
            widest=Math.Max(widest,w);
        }
        float height=lines.Count*lineHeight;
        return float.IsFinite(height)&&height+34<=viewportHeight?new(lines,widest,height,lineHeight):null;
    }
}
