namespace XaiverDraw.Core;

/// <summary>Geometry for a full-card hit target with an icon/title square and a description panel.</summary>
public readonly record struct HomeCardLayout(float Width,float Height,float Square,float Gap,float Padding,float DetailWidth,bool Stacked)
{
    public static float TitleFont(float baseFont)=>Em(baseFont)*1.32f;
    public static float DetailFont(float baseFont)=>Em(baseFont)*1.22f;
    public static int Columns(float width,float font)=>float.IsFinite(width)&&width>=40*Em(font)?2:1;
    static float Em(float font)=>float.IsFinite(font)&&font>0?Math.Clamp(font,10,48):16;
    public static HomeCardLayout Measure(float width,float font,int lines=1,float lineHeight=0)
    {
        float em=Em(font),w=Math.Max(1,float.IsFinite(width)?width:1);
        float pad=.7f*em,gap=.5f*em,square=6.6f*em;
        // An exceptionally narrow window stacks the icon square above the details.
        // Do not scale its font or force text into a sliver.
        bool stacked=w<14*em;
        float detail=Math.Max(1,stacked?w-2*pad:w-square-gap-2*pad);
        float textHeight=Math.Max(1,lines)*Math.Max(em,lineHeight);
        float h=stacked?square+gap+textHeight+2*pad:Math.Max(square,textHeight+2*pad);
        return new(w,h,square,gap,pad,detail,stacked);
    }

    /// <summary>Measure native glyph widths; use grapheme boundaries for both Chinese and Latin labels.</summary>
    public static IReadOnlyList<string> Wrap(string text,float width,Func<string,float> measure)
    {
        if(string.IsNullOrEmpty(text))return [""];
        var lines=new List<string>();string line="";
        var elements=System.Globalization.StringInfo.GetTextElementEnumerator(text);
        while(elements.MoveNext())
        {
            string element=elements.GetTextElement();
            if(element=="\n"){lines.Add(line.TrimEnd());line="";continue;}
            if(line.Length>0&&measure(line+element)>width)
            {
                lines.Add(line.TrimEnd());line="";
            }
            if(line.Length==0&&string.IsNullOrWhiteSpace(element))continue;
            line+=element;
        }
        if(line.Length>0||lines.Count==0)lines.Add(line.TrimEnd());
        return lines;
    }
}
