using System.Numerics;

namespace XaiverDraw.Core;
public sealed record ThemePalette(string Name,uint Window,uint Surface,uint Raised,uint Hover,uint Selected,uint Border,uint Accent,uint Secondary,uint Text,uint Muted,uint Warning,uint Grid)
{
    public Vector4 Color(uint rgb,float alpha=1)=>new(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,alpha);
    public uint Packed(uint rgb,byte alpha=255)=>((uint)alpha<<24)|((rgb&255)<<16)|(rgb&0xff00)|((rgb>>16)&255);
    public static readonly IReadOnlyList<ThemePalette> All=Array.AsReadOnly(new[]
    {
        new ThemePalette("夜月曜紫",0x141221,0x211D32,0x2B2542,0x393154,0x493B68,0x51456D,0x98D8FF,0xBAA6FA,0xF2F0FA,0xBCB7D1,0xFFD89C,0x383148),
        new ThemePalette("深海鈷藍",0x0E1727,0x17253A,0x20324B,0x2B4260,0x345174,0x436383,0x8ADBFF,0xA6B9FF,0xF0F6FF,0xB6C9DD,0xFFD89C,0x2B3D54),
        new ThemePalette("極光靛青",0x0E1B22,0x172B35,0x203A45,0x2B4B57,0x355C68,0x42717A,0x8CECD8,0xA4B8FF,0xF0F9F8,0xBDD8D8,0xFFD89C,0x2B4850)
    });
    public static int SafeIndex(int index)=>index>=0&&index<All.Count?index:0;
    static double Linear(double x)=>x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);
    public static double Luminance(uint c)=>.2126*Linear(((c>>16)&255)/255d)+.7152*Linear(((c>>8)&255)/255d)+.0722*Linear((c&255)/255d);
    public static double Contrast(uint a,uint b)
    {double x=Luminance(a),y=Luminance(b);return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);}
}
