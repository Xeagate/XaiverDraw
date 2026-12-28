namespace XaiverDraw.Core;

/// <summary>Single-column centered overview. Actual browser/game state is never modified by layout.</summary>
public readonly record struct HomeOverviewLayout(float Width,float Left,float Height,float Padding,float IconSize,
    float TextX,float TextWidth,float ChevronX,bool ShowGlyphs,float TitleFont,float DetailFont,float TitleLine,float DetailLine,float TextTop)
{
    static float Em(float font)=>float.IsFinite(font)&&font>0?Math.Clamp(font,10,64):16;
    static float Available(float width)=>Math.Max(0,float.IsFinite(width)?width:0);
    public static float Center(float available,float item)=>Math.Max(0,(Available(available)-Math.Max(0,item))/2);
    public static float Logo(float width,float font)=>Math.Min(Available(width),Math.Clamp(Em(font)*10,144,180));
    public static HomeOverviewLayout Measure(float available,float font,int titles=1,int details=1,float nativeLine=0)
    {
        float em=Em(font),width=Math.Min(Available(available),32*em);
        float pad=Math.Min(em*.55f,width/5),icon=2*em,gap=.6f*em,arrow=.8f*em;
        bool show=width>=11*em;
        float textX=pad+(show?icon+gap:0),textWidth=Math.Max(1,width-textX-pad-(show?arrow+gap:0));
        float titleFont=em*1.08f,detailFont=em;
        float titleLine=Math.Max(titleFont*1.14f,nativeLine*titleFont/em);
        float detailLine=Math.Max(detailFont*1.12f,nativeLine);
        float textHeight=Math.Max(1,titles)*titleLine+Math.Max(1,details)*detailLine;
        float h=2*em*.30f+Math.Max(show?icon:0,textHeight);
        return new(width,Center(available,width),h,pad,show?icon:0,textX,textWidth,
            show?width-pad-arrow/2:0,show,titleFont,detailFont,titleLine,detailLine,(h-textHeight)/2);
    }
}
