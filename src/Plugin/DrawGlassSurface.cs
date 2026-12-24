using System.Numerics;
using Dalamud.Bindings.ImGui;
using XaiverDraw.Core;

namespace XaiverDraw;
/// <summary>Xaiver Rotation's quiet layered glass rim/wash, adapted to Draw's one local window. No scene sampling or shader.</summary>
internal static class DrawGlassSurface
{
    static byte Alpha(float f)=>(byte)Math.Clamp((int)MathF.Round(f*255),0,255);
    public static void Draw(GlassLook look)
    {
        var p=look.Palette;var start=ImGui.GetWindowPos();var size=ImGui.GetWindowSize();var end=start+size;
        if(!float.IsFinite(size.X)||!float.IsFinite(size.Y)||size.X<12||size.Y<12)return;
        var viewport=ImGui.GetMainViewport();
        var clipMin=Vector2.Max(start,viewport.Pos);var clipMax=Vector2.Min(end,viewport.Pos+viewport.Size);
        if(clipMax.X<=clipMin.X||clipMax.Y<=clipMin.Y)return;
        var draw=ImGui.GetWindowDrawList();
        var radius=Math.Min(24,Math.Min(size.X,size.Y)/2);
        // Cursor screen Y includes vertical scroll; recover body top and avoid covering native title or close button.
        float bodyTop=Math.Clamp(ImGui.GetCursorScreenPos().Y+ImGui.GetScrollY()-ImGui.GetStyle().WindowPadding.Y,start.Y,end.Y);
        draw.PushClipRect(clipMin,clipMax,false);
        try
        {
            draw.PushClipRect(new Vector2(start.X,bodyTop),end,true);
            try
            {
                draw.AddRectFilled(start,end,p.Packed(p.Window,Alpha(look.BodyOpacity)),radius);
                var a=start+new Vector2(radius);var b=end-new Vector2(radius);
                if(b.X>a.X+1&&b.Y>a.Y+1)
                {
                    var m=a+(b-a)*new Vector2(.64f,.37f);
                    var clear=p.Packed(look.Wash,0);var haze=p.Packed(look.Wash,Alpha(GlassCatalog.WashOpacity));
                    draw.AddRectFilledMultiColor(a,m,clear,clear,haze,clear);
                    draw.AddRectFilledMultiColor(new(m.X,a.Y),new(b.X,m.Y),clear,clear,clear,haze);
                    draw.AddRectFilledMultiColor(new(a.X,m.Y),new(m.X,b.Y),clear,haze,clear,clear);
                    draw.AddRectFilledMultiColor(m,b,haze,clear,clear,clear);
                }
            }
            finally{draw.PopClipRect();}
            void Rim(float inset,float opacity,float thickness)
            {
                if(size.X<=inset*2||size.Y<=inset*2)return;
                draw.AddRect(start+new Vector2(inset),end-new Vector2(inset),p.Packed(p.Border,Alpha(opacity)),Math.Max(0,radius-inset),ImDrawFlags.RoundCornersAll,thickness);
            }
            Rim(1,.83f,1.5f);Rim(4,.34f,1);
            // Thin reflected highlights along the rounded rim, inspired by the Rotation liquid glass treatment.
            float x1=start.X+radius+3,x2=end.X-radius-3,y=bodyTop+2;
            if(x2>x1+15&&y+8<end.Y)
            {
                float length=x2-x1,span=Math.Min(look.Family.Trim==1?41:30,length*.4f);
                if(look.Family.Trim==1||look.Family.Trim==3) {draw.AddLine(new(x1,y),new(x1+span,y),p.Packed(look.RawAccent,150),1.5f);draw.AddLine(new(x1,y+3),new(x1+span*.6f,y+3),p.Packed(look.RawAccent,90),1);}
                else if(look.Family.Trim==2||look.Family.Trim==4) {draw.AddLine(new(x2-span,y),new(x2,y),p.Packed(look.RawAccent,150),1.5f);draw.AddLine(new(x2-span*.4f,y+3),new(x2,y+3),p.Packed(look.RawAccent,90),1);}
                else for(int i=0;i<4;i++)draw.AddLine(new(x1,y+i),new(x2,y+i),p.Packed(i==0?p.Border:look.RawAccent,(byte)(84-i*17)),1);
                // Quiet capsule reflection on the edge, never an overlay over text or real refraction.
                draw.AddRectFilled(new(x2-18,y),new(x2,y+2),p.Packed(look.Light?0xffffff:look.RawAccent,110),1);
            }
        }
        finally{draw.PopClipRect();}
    }
}
