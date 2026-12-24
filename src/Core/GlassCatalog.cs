namespace XaiverDraw.Core;

// Same-owner Xaiver Rotation AppearanceCatalog swatches and names; source pin 8d457c9bd5a4ebab5c5b535c3e159963a99fcf65.
// Only the presentation data is shared, not the combat plugin or its configuration.
public sealed record GlassSwatch(uint Background,uint Panel,uint Hover,uint Accent,uint Edge,uint Text,uint Muted,bool Metallic);
public sealed record GlassFamily(string Id,string Name,GlassSwatch Night,GlassSwatch Day,int Trim);
public sealed record GlassLook(GlassFamily Family,bool Light,int Density,ThemePalette Palette,uint RawAccent,uint Wash,float BodyOpacity,float ControlOpacity)
{
    public string Name=>Family.Name+(Light?"・晝出":"・夜幕");
}
public static class GlassCatalog
{
    public const int DefaultDensity=65;
    public const float WashOpacity=.075f;
    public static readonly IReadOnlyList<GlassFamily> Families=Array.AsReadOnly(new GlassFamily[]
    {
        new("Amethyst Gold","黑金紫晶",new(0x21112A,0x352046,0x502B64,0xDDA5FB,0xD4AB62,0xF5F0F7,0xF5F0F7,false),new(0xF4E6F6,0xFEF5FD,0xE4C6EB,0x6C2B91,0x8E602D,0x182132,0x182132,false),0),
        new("Abyssal Sapphire","深海藍曜",new(0x101C30,0x1C2D46,0x1C2D46,0x70B8FF,0x829FBE,0xE8F3FF,0x9AADC5,true),new(0xCCDFF2,0xE0EDFA,0xE0EDFA,0x79B5ED,0x587FA7,0x142940,0x365875,true),0),
        new("Emerald Sanctuary","翡翠幻境",new(0x10241F,0x1B352D,0x1B352D,0x65D6AA,0xA5AD79,0xE7F5ED,0x9CB9AB,true),new(0xCDE4D6,0xE2F3E8,0xE2F3E8,0x7BCDAF,0x75834C,0x152F26,0x385D4B,true),0),
        new("Crimson Sovereign","緋紅王座",new(0x301018,0x491B29,0x491B29,0xEF8EAA,0xD98597,0xFFEAF0,0xC3A3AE,true),new(0xEBCFD6,0xF7E3E8,0xF7E3E8,0xE88FA4,0xA2736C,0x451C2B,0x694452,true),0),
        new("Lunar Frost","月白霜銀",new(0x202936,0x303D50,0x303D50,0x9DBDE2,0xA0B5CC,0xE8F1FE,0xBAC8DC,true),new(0xE5EBF4,0xF5F8FC,0xF5F8FC,0x789DC9,0x8DA5BE,0x24374D,0x60758F,true),0),
        new("Amber Eclipse","琥珀星燼",new(0x1C1915,0x302820,0x302820,0xE7B35C,0xB49865,0xFFF2D9,0xBDAE95,true),new(0xEDDDC4,0xF9EFDB,0xF9EFDB,0xE5B36A,0x947336,0x352619,0x665034,true),0),
        new("Aurora Terminal","極光終端",new(0x0B111A,0x202A35,0x202A35,0x4FDDFF,0x54C5E4,0xEAF7FC,0xA9BED1,true),new(0xE5E8ED,0xF1F6FC,0xF1F6FC,0x3FC4F1,0x216A82,0x152638,0x37556C,true),1),
        new("Carbon Pulse","碳纖脈衝",new(0x171A1C,0x292E30,0x292E30,0xB7D96A,0x626E65,0xEDF1E8,0xA5AFA5,true),new(0xBFC4C8,0xD5DADD,0xD5DADD,0xA6BF66,0x52616C,0x292E30,0x48564B,true),2),
        new("Quantum Violet","量子紫域",new(0x1B1634,0x302849,0x302849,0xB2A0FF,0x766BA9,0xF0EBFF,0xB0A8CE,true),new(0xDDD5F0,0xF1ECF9,0xF1ECF9,0xB5A3F2,0x7465A0,0x302849,0x564B72,true),3),
        new("Titanium Orbit","星艦鈦白",new(0x2C3230,0x3A423F,0x3A423F,0xD56B37,0x899591,0xF1F3EF,0xBDC9C1,true),new(0xDCE0DF,0xF1F3EF,0xF1F3EF,0xD56B37,0x899591,0x293532,0x54645D,true),4),
        new("Neutral","石墨極簡",new(0x292A2C,0x434447,0x56585C,0xD3D8DB,0xB9B9BC,0xF5F0F7,0xF5F0F7,false),new(0xF0F1F2,0xFFFFFF,0xD8DDE1,0x354D59,0x71808A,0x182132,0x182132,false),0),
        new("Aurora","極光深海",new(0x082731,0x0D3A45,0x145665,0x66E8D6,0x438EA0,0xF5F0F7,0xF5F0F7,false),new(0xD9F5F1,0xEDFFFB,0xB6E5DC,0x005E59,0x478B86,0x182132,0x182132,false),0),
        new("Eorzea","旅者羊皮紙",new(0x302114,0x432E1E,0x5C3B24,0xF2B882,0xB47749,0xF5F0F7,0xF5F0F7,false),new(0xF6E0B5,0xFFEFCA,0xE6BD87,0x884522,0xAC603C,0x182132,0x182132,false),0),
        new("High contrast","霓虹高對比",new(0x090D19,0x151B2D,0x25293E,0xFFF36A,0xE5C84A,0xF5F0F7,0xF5F0F7,false),new(0xF4F5FF,0xFFFFFF,0xCED6FF,0x173FB5,0x24468F,0x182132,0x182132,false),0),
    });
    public static uint Blend(uint from,uint to,float amount)
    {
        float t=Math.Clamp(amount,0,1);
        uint C(int shift)=>(uint)Math.Round(((from>>shift)&255)*(1-t)+((to>>shift)&255)*t);
        return C(16)<<16|C(8)<<8|C(0);
    }
    public static uint Composite(uint paint,uint backdrop,float opacity)=>Blend(backdrop,paint,opacity);
    public static string Migrate(string? family,int legacy,bool fresh=false)
    {
        if(Families.Any(x=>x.Id==family))return family!;
        if(fresh)return "Neutral";
        return legacy switch{0=>"Quantum Violet",1=>"Abyssal Sapphire",2=>"Aurora",_=>"Neutral"};
    }
    public static int Density(int value)=>Math.Clamp(value,0,100);
    public static GlassLook Resolve(string? family,bool light,int density)
    {
        var f=Families.FirstOrDefault(x=>x.Id==family)??Families.First(x=>x.Id=="Neutral");
        var s=light?f.Day:f.Night;density=Density(density);
        var hover=s.Metallic?Blend(s.Panel,s.Accent,light?.10f:.12f):s.Hover;
        var selected=Blend(s.Panel,s.Accent,light?.17f:.15f);
        var grid=Blend(s.Background,s.Edge,.35f);
        uint[] opaque=[s.Background,s.Panel,hover,selected];
        var ideal=light?0u:0xffffffu;
        uint Ink(uint candidate)
        {
            for(int i=0;i<=100;i++)
            {
                var ink=Blend(candidate,ideal,i/100f);
                if(opaque.All(bg=>ThemePalette.Contrast(ink,bg)>=5.5))return ink;
            }
            return ideal;
        }
        var text=Ink(s.Text);var muted=Ink(s.Metallic?s.Muted:Blend(s.Text,s.Background,.17f));
        var accent=Ink(s.Accent);var secondary=Ink(Blend(s.Accent,s.Edge,.45f));var warning=Ink(light?0x734010u:0xffd89cu);
        var wash=light?Blend(s.Background,0xffffff,.7f):Blend(s.Background,s.Edge,.65f);
        float body=(light?.77f:.71f)+density/100f*(light?.23f:.29f);
        // Worst-scene endpoints + highlight wash; raise opacity until every text color remains readable.
        uint[] inks=[text,muted,accent,secondary,warning];
        bool Readable(uint bg)=>inks.All(ink=>ThemePalette.Contrast(ink,bg)>=4.55);
        bool BodyReadable(float alpha)=>new[]{0u,0xffffffu}.All(scene=>
        {
            uint color=Composite(s.Background,scene,alpha);
            uint shaded=Composite(wash,color,WashOpacity);
            return Readable(color)&&Readable(shaded)&&Readable(Composite(s.Panel,color,.42f))&&Readable(Composite(s.Panel,shaded,.42f));
        });
        for(int i=0;i<100&&!BodyReadable(body);i++)body=Math.Min(1,body+.01f);
        float control=Math.Min(1,Math.Max(.94f,body+.075f));
        bool ControlReadable(float alpha)=>new[]{0u,0xffffffu}.All(scene=>opaque.All(bg=>Readable(Composite(bg,scene,alpha))));
        for(int i=0;i<100&&!ControlReadable(control);i++)control=Math.Min(1,control+.01f);
        // Day/Night preserve the exact source base and panel swatches. Ink is contrast-corrected.
        var palette=new ThemePalette(f.Name+(light?"・晝出":"・夜幕"),s.Background,s.Panel,s.Panel,hover,selected,s.Edge,accent,secondary,text,muted,warning,grid);
        return new(f,light,density,palette,s.Accent,wash,body,control);
    }
}
