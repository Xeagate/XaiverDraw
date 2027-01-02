using System.Text.Unicode;

namespace XaiverDraw.Core;
/// <summary>Stable, user-chosen window-local font zoom. Width changes choose layouts, never font sizes.</summary>
public static class ReadingLayout
{
    public const float MinScale=1f,DefaultScale=1.1f,MaxScale=1.4f;
    // Draw is a Traditional Chinese workspace. Preserve the persisted user multiplier;
    // give its dense glyphs a 15% legibility baseline before the user multiplier.
    public const float ChineseFactor=1.15f;
    public static float EffectiveScale(float userScale)=>Scale(userScale)*ChineseFactor;
    public static float FontPixels(float hostPx,float userScale)=>
        (float.IsFinite(hostPx)&&hostPx>0?hostPx:16)*EffectiveScale(userScale);
    public static UnicodeRange[] ChineseRanges()=>[
        new(0x20,0xe0),new(0x100,0x80),new(0x300,0x10),new(0x370,0x100),
        new(0x2000,0x70),new(0x2190,0x70),new(0x2212,1),new(0x2264,2),
        new(0x2500,0x80),new(0x25a0,0x60),new(0x2713,1),
        new(0x3000,0x130),new(0x31a0,0x50),new(0x31f0,0x10),
        new(0x3400,0x19c0),new(0x4e00,0x5200),new(0xf900,0x200),
        new(0xfe30,0x20),new(0xff00,0xf0)];
    public static float Scale(float value)=>float.IsFinite(value)?Math.Clamp(value,MinScale,MaxScale):DefaultScale;
    public static float ChildScale(float desired,float unscaledChild)=>float.IsFinite(desired)&&float.IsFinite(unscaledChild)&&unscaledChild>0?Math.Clamp(desired/unscaledChild,MinScale,MaxScale*ChineseFactor):MinScale;
    static float Em(float font)=>float.IsFinite(font)&&font>0?Math.Clamp(font,10,48):16;
    public static bool Split(float width,float font)=>float.IsFinite(width)&&width>=48*Em(font);
    public static int CardColumns(float width,float font)=>float.IsFinite(width)&&width>=34*Em(font)?2:1;
    public static float HeroHeight(float font,float width)=>Math.Max(110,(width>=26*Em(font)?8:14)*Em(font));
    public static float CardHeight(float font)=>Math.Max(92,6.5f*Em(font));
    public static float MapHeight(float available,float font)=>Math.Clamp(float.IsFinite(available)?available:320,14*Em(font),40*Em(font));
    public static float PanelHeight(float available,float font,bool split)=>Math.Clamp(float.IsFinite(available)?available:320,12*Em(font),(split?38:20)*Em(font));
    public static float LogTableWidth(float font)=>57*Em(font);
}
