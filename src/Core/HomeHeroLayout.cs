namespace XaiverDraw.Core;

/// <summary>Responsive home hero: the full original square logo on the left, measured text on the
/// right; stack instead of shrinking type, cropping the logo, or forcing a tiny right column.</summary>
public readonly record struct HomeHeroLayout(float Width,float Left,float Height,float LogoSize,
    float LogoX,float LogoY,float TextX,float TextY,float TextWidth,float Gap,bool SideBySide)
{
    public static IReadOnlyList<string> Attribution(string version,float width,Func<string,float> measure)
    {
        string lead=$"v{version}｜Xaiver",credit="Maintained by Xiaoye";
        string both=$"{lead}｜{credit}";
        // Keep the existing author credit intact as a whole line when possible.
        return measure(both)<=width?[both]:[lead,credit];
    }
    static float Available(float width)=>Math.Max(0,float.IsFinite(width)?width:0);
    public static HomeHeroLayout Measure(float available,float font,bool hasImage,float textHeight=0)
    {
        float em=float.IsFinite(font)&&font>0?Math.Clamp(font,10,64):16;
        float width=Math.Min(Available(available),42*em),gap=.8f*em;
        float logo=hasImage?Math.Min(width,Math.Clamp(em*12,200,256)):0;
        float textH=float.IsFinite(textHeight)?Math.Max(0,textHeight):0;
        bool side=hasImage&&width>=logo+gap+17*em;
        float textWidth=side?width-logo-gap:width;
        float h=side?Math.Max(logo,textH):logo+(logo>0&&textH>0?gap:0)+textH;
        return new(width,HomeOverviewLayout.Center(available,width),h,logo,
            side?0:HomeOverviewLayout.Center(width,logo),side?Math.Max(0,(h-logo)/2):0,
            side?logo+gap:0,side?Math.Max(0,(h-textH)/2):logo+(logo>0&&textH>0?gap:0),
            Math.Max(1,textWidth),gap,side);
    }
}
