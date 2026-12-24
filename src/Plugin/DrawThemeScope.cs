using System.Numerics;
using Dalamud.Bindings.ImGui;
using XaiverDraw.Core;

namespace XaiverDraw;
/// <summary>Local ImGui push/pop only, never changes the host style or font.</summary>
internal sealed class DrawThemeScope : IDisposable
{
    int colors,vars;
    bool disposed;
    public DrawThemeScope(GlassLook glass)
    {
        var p=glass.Palette;float control=glass.ControlOpacity;
        void C(ImGuiCol col,uint rgb,float alpha=1){ImGui.PushStyleColor(col,p.Color(rgb,alpha));colors++;}
        void V(ImGuiStyleVar var,float amount){ImGui.PushStyleVar(var,amount);vars++;}
        void VV(ImGuiStyleVar var,float x,float y){ImGui.PushStyleVar(var,new Vector2(x,y));vars++;}
        C(ImGuiCol.Text,p.Text); C(ImGuiCol.TextDisabled,p.Muted);
        C(ImGuiCol.WindowBg,p.Window,0); C(ImGuiCol.ChildBg,p.Surface,.42f); C(ImGuiCol.PopupBg,p.Surface,1);
        C(ImGuiCol.Border,p.Border);C(ImGuiCol.BorderShadow,p.Window,0);
        C(ImGuiCol.TitleBg,p.Surface);C(ImGuiCol.TitleBgActive,p.Raised);C(ImGuiCol.TitleBgCollapsed,p.Surface);
        C(ImGuiCol.FrameBg,p.Raised,control);C(ImGuiCol.FrameBgHovered,p.Hover,control);C(ImGuiCol.FrameBgActive,p.Selected,control);
        C(ImGuiCol.Button,p.Raised,control);C(ImGuiCol.ButtonHovered,p.Hover,control);C(ImGuiCol.ButtonActive,p.Selected,control);
        C(ImGuiCol.Header,p.Raised,control);C(ImGuiCol.HeaderHovered,p.Hover,control);C(ImGuiCol.HeaderActive,p.Selected,control);
        C(ImGuiCol.CheckMark,p.Accent);C(ImGuiCol.SliderGrab,p.Accent);C(ImGuiCol.SliderGrabActive,p.Secondary);
        C(ImGuiCol.Separator,p.Border);C(ImGuiCol.SeparatorHovered,p.Accent);C(ImGuiCol.SeparatorActive,p.Secondary);
        C(ImGuiCol.ScrollbarBg,p.Window);C(ImGuiCol.ScrollbarGrab,p.Border);C(ImGuiCol.ScrollbarGrabHovered,p.Secondary);C(ImGuiCol.ScrollbarGrabActive,p.Accent);
        C(ImGuiCol.Tab,p.Surface,control);C(ImGuiCol.TabHovered,p.Hover,control);C(ImGuiCol.TabActive,p.Selected,control);C(ImGuiCol.TabUnfocused,p.Surface);C(ImGuiCol.TabUnfocusedActive,p.Raised);
        C(ImGuiCol.TableHeaderBg,p.Raised);C(ImGuiCol.TableBorderStrong,p.Border);C(ImGuiCol.TableBorderLight,p.Grid);
        C(ImGuiCol.TableRowBg,p.Surface);C(ImGuiCol.TableRowBgAlt,p.Window);C(ImGuiCol.TextSelectedBg,p.Selected);
        C(ImGuiCol.ResizeGrip,p.Border);C(ImGuiCol.ResizeGripHovered,p.Secondary);C(ImGuiCol.ResizeGripActive,p.Accent);
        V(ImGuiStyleVar.Alpha,1);V(ImGuiStyleVar.DisabledAlpha,.95f);
        V(ImGuiStyleVar.WindowRounding,24);V(ImGuiStyleVar.ChildRounding,14);V(ImGuiStyleVar.FrameRounding,9);
        V(ImGuiStyleVar.PopupRounding,12);V(ImGuiStyleVar.GrabRounding,8);V(ImGuiStyleVar.ScrollbarRounding,9);V(ImGuiStyleVar.TabRounding,8);
        V(ImGuiStyleVar.WindowBorderSize,1);V(ImGuiStyleVar.ChildBorderSize,1);V(ImGuiStyleVar.PopupBorderSize,1);V(ImGuiStyleVar.FrameBorderSize,1);
        VV(ImGuiStyleVar.WindowPadding,12,10);VV(ImGuiStyleVar.FramePadding,8,5);VV(ImGuiStyleVar.ItemSpacing,7,7);VV(ImGuiStyleVar.ItemInnerSpacing,6,4);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        ImGui.PopStyleVar(vars);ImGui.PopStyleColor(colors);
    }
}
