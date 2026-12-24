namespace XaiverDraw.Core;
/// <summary>Stable, user-chosen window-local font zoom. Width changes choose layouts, never font sizes.</summary>
public static class ReadingLayout
{
    public const float MinScale=1f,DefaultScale=1.1f,MaxScale=1.4f;
    public static float Scale(float value)=>float.IsFinite(value)?Math.Clamp(value,MinScale,MaxScale):DefaultScale;
    public static float ChildScale(float desired,float unscaledChild)=>float.IsFinite(desired)&&float.IsFinite(unscaledChild)&&unscaledChild>0?Scale(desired/unscaledChild):MinScale;
    static float Em(float font)=>float.IsFinite(font)&&font>0?Math.Clamp(font,10,48):16;
    public static bool Split(float width,float font)=>float.IsFinite(width)&&width>=48*Em(font);
    public static int CardColumns(float width,float font)=>float.IsFinite(width)&&width>=34*Em(font)?2:1;
    public static float HeroHeight(float font,float width)=>Math.Max(110,(width>=26*Em(font)?8:14)*Em(font));
    public static float CardHeight(float font)=>Math.Max(92,6.5f*Em(font));
    public static float MapHeight(float available,float font)=>Math.Clamp(float.IsFinite(available)?available:320,14*Em(font),40*Em(font));
    public static float PanelHeight(float available,float font,bool split)=>Math.Clamp(float.IsFinite(available)?available:320,12*Em(font),(split?38:20)*Em(font));
    public static float LogTableWidth(float font)=>57*Em(font);
}
