using System.Numerics;
using Dalamud.Bindings.ImGui;
using XaiverDraw.Core;

namespace XaiverDraw;
/// <summary>Local ImGui push/pop only, never changes the host style or font.</summary>
internal sealed class DrawThemeScope : IDisposable
{
    int colors,vars;
    bool disposed;
    public DrawThemeScope(ThemePalette p)
    {
        void C(ImGuiCol col,uint rgb,float alpha=1){ImGui.PushStyleColor(col,p.Color(rgb,alpha));colors++;}
        void V(ImGuiStyleVar var,float amount){ImGui.PushStyleVar(var,amount);vars++;}
        void VV(ImGuiStyleVar var,float x,float y){ImGui.PushStyleVar(var,new Vector2(x,y));vars++;}
        C(ImGuiCol.Text,p.Text); C(ImGuiCol.TextDisabled,p.Muted);
        C(ImGuiCol.WindowBg,p.Window); C(ImGuiCol.ChildBg,p.Surface); C(ImGuiCol.PopupBg,p.Surface);
        C(ImGuiCol.Border,p.Border);C(ImGuiCol.BorderShadow,p.Window,0);
        C(ImGuiCol.TitleBg,p.Surface);C(ImGuiCol.TitleBgActive,p.Raised);C(ImGuiCol.TitleBgCollapsed,p.Surface);
        C(ImGuiCol.FrameBg,p.Raised);C(ImGuiCol.FrameBgHovered,p.Hover);C(ImGuiCol.FrameBgActive,p.Selected);
        C(ImGuiCol.Button,p.Raised);C(ImGuiCol.ButtonHovered,p.Hover);C(ImGuiCol.ButtonActive,p.Selected);
        C(ImGuiCol.Header,p.Raised);C(ImGuiCol.HeaderHovered,p.Hover);C(ImGuiCol.HeaderActive,p.Selected);
        C(ImGuiCol.CheckMark,p.Accent);C(ImGuiCol.SliderGrab,p.Accent);C(ImGuiCol.SliderGrabActive,p.Secondary);
        C(ImGuiCol.Separator,p.Border);C(ImGuiCol.SeparatorHovered,p.Accent);C(ImGuiCol.SeparatorActive,p.Secondary);
        C(ImGuiCol.ScrollbarBg,p.Window);C(ImGuiCol.ScrollbarGrab,p.Border);C(ImGuiCol.ScrollbarGrabHovered,p.Secondary);C(ImGuiCol.ScrollbarGrabActive,p.Accent);
        C(ImGuiCol.Tab,p.Surface);C(ImGuiCol.TabHovered,p.Hover);C(ImGuiCol.TabActive,p.Selected);C(ImGuiCol.TabUnfocused,p.Surface);C(ImGuiCol.TabUnfocusedActive,p.Raised);
        C(ImGuiCol.TableHeaderBg,p.Raised);C(ImGuiCol.TableBorderStrong,p.Border);C(ImGuiCol.TableBorderLight,p.Grid);
        C(ImGuiCol.TableRowBg,p.Surface);C(ImGuiCol.TableRowBgAlt,p.Window);C(ImGuiCol.TextSelectedBg,p.Selected);
        C(ImGuiCol.ResizeGrip,p.Border);C(ImGuiCol.ResizeGripHovered,p.Secondary);C(ImGuiCol.ResizeGripActive,p.Accent);
        V(ImGuiStyleVar.Alpha,1);V(ImGuiStyleVar.DisabledAlpha,.95f);
        V(ImGuiStyleVar.WindowRounding,10);V(ImGuiStyleVar.ChildRounding,8);V(ImGuiStyleVar.FrameRounding,6);
        V(ImGuiStyleVar.PopupRounding,8);V(ImGuiStyleVar.GrabRounding,5);V(ImGuiStyleVar.ScrollbarRounding,7);V(ImGuiStyleVar.TabRounding,6);
        V(ImGuiStyleVar.WindowBorderSize,1);V(ImGuiStyleVar.ChildBorderSize,1);V(ImGuiStyleVar.PopupBorderSize,1);V(ImGuiStyleVar.FrameBorderSize,1);
        VV(ImGuiStyleVar.WindowPadding,12,10);VV(ImGuiStyleVar.FramePadding,8,5);VV(ImGuiStyleVar.ItemSpacing,7,7);VV(ImGuiStyleVar.ItemInnerSpacing,6,4);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        ImGui.PopStyleVar(vars);ImGui.PopStyleColor(colors);
    }
}
